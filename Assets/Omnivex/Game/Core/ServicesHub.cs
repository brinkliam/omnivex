using System;
using System.IO;
using OMX.Core;
using UnityEngine;

namespace OMX.Game
{
    /// <summary>Disk-backed store on devices; PlayerPrefs on WebGL (where the filesystem isn't durable without syncfs).</summary>
    public sealed class DeviceFileStore : IFileStore
    {
        static bool UsePrefs => Application.platform == RuntimePlatform.WebGLPlayer;
        static string P(string path) => Path.Combine(Application.persistentDataPath, path);
        public bool Exists(string path) => UsePrefs ? PlayerPrefs.HasKey(path) : File.Exists(P(path));
        public string Read(string path) => UsePrefs ? PlayerPrefs.GetString(path) : File.ReadAllText(P(path));
        public void Write(string path, string text)
        {
            if (UsePrefs) { PlayerPrefs.SetString(path, text); PlayerPrefs.Save(); return; }
            var tmp = P(path) + ".tmp";
            File.WriteAllText(tmp, text);
            if (File.Exists(P(path))) File.Delete(P(path));
            File.Move(tmp, P(path));   // write-then-rename: a crash mid-write never truncates the real save
        }
        public void Delete(string path) { if (UsePrefs) PlayerPrefs.DeleteKey(path); else if (File.Exists(P(path))) File.Delete(P(path)); }
    }

    /// <summary>Appends analytics as JSON lines locally until a real backend (consent-gated) is connected. Starts over when the file gets big.</summary>
    public sealed class LocalFileSink : IAnalyticsSink
    {
        readonly string _path;
        readonly System.Text.StringBuilder _buf = new System.Text.StringBuilder();
        public LocalFileSink(string path) { _path = path; }
        public void Write(AnalyticsEvent e) { _buf.AppendLine(e.ToJson()); if (_buf.Length > 4096) Flush(); }
        public void Flush()
        {
            if (_buf.Length == 0 || Application.platform == RuntimePlatform.WebGLPlayer) { _buf.Clear(); return; }
            try { var f = new FileInfo(_path); if (f.Exists && f.Length > Most) f.Delete(); File.AppendAllText(_path, _buf.ToString()); } catch (Exception ex) { Debug.LogWarning("[OMX] analytics flush failed: " + ex.Message); }
            _buf.Clear();
        }
        const long Most = 512 * 1024;
        public void Forget()
        {
            _buf.Clear(); if (Application.platform == RuntimePlatform.WebGLPlayer) return;
            try { if (File.Exists(_path)) File.Delete(_path); } catch (Exception ex) { Debug.LogWarning("[OMX] analytics file not removed: " + ex.Message); }
        }
    }

    /// <summary>Owns save data, analytics, ads, purchases and remote config. Gameplay talks only to this.</summary>
    public sealed class ServicesHub
    {
        public SaveData Save { get; private set; }
        public LoadOutcome LoadOutcome { get; private set; }
        public readonly SaveStore Store;
        public readonly AnalyticsService Analytics;
        public readonly AdManager Ads;
        public readonly MockAdProvider MockAds;
        public readonly EntitlementStore Entitlements;
        public readonly IPurchaseProvider Purchases;
        public readonly IClock Clock = new SystemClock();
        public readonly ConsentGate Consent;
        public readonly MonetizationConfig Monetization;
        /// <summary>What this player's age allows: ads, statistics, the shop. Unknown until the age question has been answered.</summary>
        public Audience Audience { get; private set; }
        /// <summary>What the store says about the player's age. Google Play's signal plugs in here before launch; it can only switch things off.</summary>
        public AgeBand StoreAge = AgeBand.Unknown;
        bool _storeOpen;

        /// <summary>Set by the OMX.Monetization assembly when the LevelPlay / Unity IAP packages are installed.</summary>
        public static Func<MonetizationConfig, IAdProvider> RealAdsFactory;
        public static Func<MonetizationConfig, IPurchaseProvider> RealStoreFactory;

        public ServicesHub(IGameplayGate gate)
        {
            Store = new SaveStore(new DeviceFileStore(), "omnivex_save.json", d => JsonUtility.ToJson(d), j => JsonUtility.FromJson<SaveData>(j));
            Save = Store.Load(out var outcome);
            LoadOutcome = outcome;
            if (outcome != LoadOutcome.Loaded && outcome != LoadOutcome.Fresh) Debug.LogWarning("[OMX] Save load: " + outcome);

            Audience = Audience.For(Ages.Get(Save.settings, Clock.UtcNow), StoreAge);
            Analytics = new AnalyticsService(Clock, Audience.AsksConsent && Save.settings.analyticsConsent, Guid.NewGuid().ToString("N").Substring(0, 12));
            Analytics.Platform = Application.platform.ToString();
            Analytics.AddSink(new LocalFileSink(Path.Combine(Application.persistentDataPath, "omnivex_analytics.jsonl")));

            var cfg = AdConfig.Default();
            var remote = Resources.Load<TextAsset>("RemoteConfigDefaults");
            if (remote != null) { try { JsonUtility.FromJsonOverwrite(remote.text, cfg); } catch (Exception ex) { Debug.LogWarning("[OMX] remote config ignored: " + ex.Message); } }

            Monetization = MonetizationConfig.Load();
            bool android = Application.platform == RuntimePlatform.Android;

            // Billing: Google Play Billing (Unity IAP) on Android once enabled in OmnivexMonetization.json; the test store elsewhere.
            if (android && Monetization.realBillingOnAndroid && RealStoreFactory != null)
            {
                Purchases = RealStoreFactory(Monetization);
                Entitlements = new EntitlementStore(false, Analytics);   // real store: test receipts are never honoured
            }
            else
            {
                var store = new TestPurchaseProvider();
                foreach (var id in Save.testReceipts) if (!id.StartsWith("tx:")) store.Seed(new PurchaseReceipt { productId = id, transactionId = "TEST-restored-" + id, validated = true, isTest = true });
                Purchases = store;
                Entitlements = new EntitlementStore(cfg.testMode, Analytics);
            }
            Purchases.Unsolicited += r => { if (r != null && Grant(r.productId, PurchaseResult.Success, r)) Analytics.Track("iap_redelivered", ("product", r.productId)); };
            OpenStore();

            // Ads: LevelPlay on Android once an app key is configured; until then device builds use the same simulated
            // "TEST AD" presenter as the editor and web, so every ad button can be tested (the bundle build warns loudly).
            MockAds = new MockAdProvider();
            IAdProvider adProvider = MockAds;
            if (android && Monetization.HasLevelPlay && RealAdsFactory != null) adProvider = RealAdsFactory(Monetization);
            Ads = new AdManager(cfg, adProvider, Clock, Entitlements, Analytics, gate) { Hooked = () => FirstAds.Open(Save) };
            Debug.Log($"[OMX] Ads: {adProvider.Name}  ·  Store: {Purchases.Name}");

            // Age, then consent, then ads: no ad SDK and no statistics before both are known. Until then the ad manager reports
            // "ads not initialised", so no ads of any kind are shown.
            Consent = new ConsentGate(new StubConsentPlatform());
            Consent.OnResolved += d =>
            {
                Analytics.SetConsent(d.Analytics);
                Ads.Initialize(d);
                Debug.Log($"[OMX] Consent resolved via {Consent.PlatformName}: ads={d.AdsAllowed} ({d.Audience.Treatment}, rated {d.Audience.MaxRating}, {d.Audience.RewardAds} reward ads) statistics={d.Analytics} personalizedAds={d.PersonalizedAds}");
            };
            Settle();
            Analytics.Track("session_start", ("load", outcome.ToString()), ("runs", Save.runs.ToString()));
        }

        public void Persist() { try { Store.Save(Save); } catch (Exception ex) { Debug.LogError("[OMX] save failed: " + ex.Message); } }

        /// <summary>Goes on with what is known: nothing without an age; the saved choices where a choice is asked for; the private option for the young.</summary>
        void Settle()
        {
            if (Audience.Band == AgeBand.Unknown || (Audience.AsksConsent && !Save.settings.consentAsked)) return;
            Consent.Resolve(Audience, Save.settings.analyticsConsent, Save.settings.personalizedAds);
        }

        /// <summary>The answer to the age question. Only the group is kept.</summary>
        public void SetAge(AgeBand band)
        {
            Ages.Set(Save.settings, band, Clock.UtcNow);
            Audience = Audience.For(band, StoreAge);
            if (!Audience.AsksConsent) Analytics.SetConsent(false);
            Persist(); OpenStore(); Settle();
        }

        /// <summary>The store starts once the player is known to be old enough for it.</summary>
        void OpenStore()
        {
            if (_storeOpen || !Audience.Shop) return;
            _storeOpen = true;
            Purchases.Initialize(ok =>
            {
                if (!ok) Debug.LogWarning("[OMX] Store unavailable: " + Purchases.Name);
                Purchases.Restore(list => { foreach (var r in list) if (!Products.IsConsumable(r.productId)) Entitlements.Accept(r); ApplyGrants(); });
            });
        }

        /// <summary>The one-time choice: statistics and ad personalization together. Resolves the consent gate.</summary>
        public void SetConsent(bool yes) => SetConsent(yes, yes);

        public void SetConsent(bool analytics, bool personalizedAds)
        {
            Save.settings.consentAsked = true;
            Save.settings.analyticsConsent = analytics;
            Save.settings.personalizedAds = personalizedAds;
            Persist();
            Settle();
        }

        /// <summary>Settings toggles change one half of the choice and re-resolve.</summary>
        public void SetAnalyticsConsent(bool on) => SetConsent(on, Save.settings.personalizedAds);
        public void SetPersonalizedAds(bool on) => SetConsent(Save.settings.analyticsConsent, on);

        public void Buy(string productId, Action<bool> done)
        {
            Analytics.Track("iap_tap", ("product", productId));
            Purchases.Purchase(productId, (result, receipt) =>
            {
                bool ok = Grant(productId, result, receipt);
                Analytics.Track("iap_result", ("product", productId), ("result", result.ToString()));
                done?.Invoke(ok);
            });
        }

        /// <summary>Turns a store result into game rewards. Safe to call twice for the same transaction.</summary>
        bool Grant(string productId, PurchaseResult result, PurchaseReceipt receipt)
        {
            bool ok;
            if (Products.IsConsumable(productId))
            {
                // consumables never become entitlements: each validated receipt pays out once
                ok = result == PurchaseResult.Success && receipt != null && receipt.validated && (!receipt.isTest || Entitlements.TestMode)
                     && !Save.testReceipts.Contains("tx:" + receipt.transactionId);
                if (ok)
                {
                    Save.essence += Products.EssenceFor(productId);
                    Save.testReceipts.Add("tx:" + receipt.transactionId);   // remembers consumed transactions (real ones too)
                    Persist();
                }
            }
            else
            {
                ok = (result == PurchaseResult.Success || result == PurchaseResult.AlreadyOwned) && Entitlements.Accept(receipt) | Entitlements.Has(productId);
                if (ok && receipt != null && receipt.isTest && !Save.testReceipts.Contains(productId)) { Save.testReceipts.Add(productId); Persist(); }
                if (ok) ApplyGrants();
            }
            return ok;
        }

        public void RestorePurchases(Action done)
        {
            Purchases.Restore(list =>
            {
                foreach (var r in list) if (!Products.IsConsumable(r.productId)) Entitlements.Accept(r);
                ApplyGrants();
                done?.Invoke();
            });
        }

        /// <summary>One-time contents of bundles, applied idempotently whenever entitlements change.</summary>
        public void ApplyGrants()
        {
            bool changed = false;
            if (Entitlements.Has(Products.StarterPack) && !Save.starterGranted)
            {
                Save.starterGranted = true;
                Save.essence += Products.EssenceFor(Products.StarterPack);
                if (!Save.skins.Contains("hatchling")) Save.skins.Add("hatchling");
                changed = true;
            }
            if (Entitlements.Has(Products.SupporterPack) && !Save.supporter)
            {
                Save.supporter = true;
                if (!Save.skins.Contains("regal")) Save.skins.Add("regal");
                changed = true;
            }
            if (changed) Persist();
        }
    }
}
