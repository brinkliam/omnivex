#if OMX_IAP
using System;
using System.Collections.Generic;
using OMX.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace OMX.Game.Monetization
{
    /// <summary>
    /// Google Play Billing through Unity IAP 5, behind the same IPurchaseProvider the test store implements.
    /// Purchases are confirmed (acknowledged/consumed with Google) only after the game has granted them, so a crash
    /// mid-purchase is redelivered as a pending order on the next launch instead of being lost.
    /// </summary>
    public sealed class PlayBillingProvider : IPurchaseProvider
    {
        readonly StoreController _store;
        readonly Dictionary<string, Action<PurchaseResult, PurchaseReceipt>> _waiting = new Dictionary<string, Action<PurchaseResult, PurchaseReceipt>>();
        readonly List<PurchaseReceipt> _owned = new List<PurchaseReceipt>();
        Action<List<PurchaseReceipt>> _restoreDone;
        bool _ready;

        /// <summary>Raised for purchases that arrive without anyone waiting (redelivered after a crash, or bought outside the game).</summary>
        public event Action<PurchaseReceipt> Unsolicited;

        public PlayBillingProvider(MonetizationConfig cfg) { _store = UnityIAPServices.StoreController(); }

        public string Name => "Google Play Billing";
        public bool IsTestStore => false;

        public async void Initialize(Action<bool> done)
        {
            bool finished = false;
            void Finish(bool ok) { if (finished) return; finished = true; done?.Invoke(ok); }
            _store.OnPurchasePending += OnPending;
            _store.OnPurchaseFailed += OnFailed;
            _store.OnPurchasesFetched += OnFetched;
            _store.OnProductsFetched += _ => { _ready = true; _store.FetchPurchases(); Finish(true); };
            _store.OnProductsFetchFailed += f => { Debug.LogWarning("[OMX] IAP products failed: " + f?.FailureReason); Finish(false); };
            _store.OnStoreDisconnected += d => Debug.LogWarning("[OMX] IAP store disconnected: " + d?.message);
            try { await _store.Connect(); }
            catch (Exception ex) { Debug.LogWarning("[OMX] IAP connect failed: " + ex.Message); Finish(false); return; }
            var defs = new List<ProductDefinition>();
            foreach (var id in Products.NonConsumables) defs.Add(new ProductDefinition(id, ProductType.NonConsumable));
            foreach (var id in Products.Consumables) defs.Add(new ProductDefinition(id, ProductType.Consumable));
            _store.FetchProducts(defs);
        }

        public string PriceLabel(string productId)
        {
            var p = _ready ? _store.GetProductById(productId) : null;
            var s = p?.metadata?.localizedPriceString;
            return string.IsNullOrEmpty(s) ? Products.Price(productId) : s;
        }

        public void Purchase(string productId, Action<PurchaseResult, PurchaseReceipt> done)
        {
            var p = _ready ? _store.GetProductById(productId) : null;
            if (p == null || !p.availableToPurchase) { done?.Invoke(PurchaseResult.Unavailable, null); return; }
            if (!Products.IsConsumable(productId) && _owned.Exists(r => r.productId == productId)) { done?.Invoke(PurchaseResult.AlreadyOwned, _owned.Find(r => r.productId == productId)); return; }
            _waiting[productId] = done;
            _store.PurchaseProduct(p);
        }

        public void Restore(Action<List<PurchaseReceipt>> done)
        {
            if (!_ready) { done?.Invoke(new List<PurchaseReceipt>(_owned)); return; }
            _restoreDone = done;
            _store.FetchPurchases();
        }

        static string IdOf(Order o)
        {
            var items = o?.CartOrdered?.Items();
            return items != null && items.Count > 0 ? items[0].Product.definition.id : null;
        }

        static PurchaseReceipt ReceiptOf(Order o) => new PurchaseReceipt
        {
            productId = IdOf(o),
            transactionId = o.Info?.TransactionID,
            validated = true,   // Google's own billing client delivered it; add server-side validation here if fraud ever matters
            isTest = false,
        };

        void OnPending(PendingOrder order)
        {
            var r = ReceiptOf(order);
            if (r.productId == null) return;
            if (!Products.IsConsumable(r.productId) && !_owned.Exists(x => x.productId == r.productId)) _owned.Add(r);
            if (_waiting.TryGetValue(r.productId, out var cb)) { _waiting.Remove(r.productId); cb?.Invoke(PurchaseResult.Success, r); }
            else Unsolicited?.Invoke(r);
            _store.ConfirmPurchase(order);   // only after granting
        }

        void OnFailed(FailedOrder order)
        {
            var id = IdOf(order);
            if (id == null || !_waiting.TryGetValue(id, out var cb)) return;
            _waiting.Remove(id);
            var res = order.FailureReason == PurchaseFailureReason.UserCancelled ? PurchaseResult.Cancelled
                    : order.FailureReason == PurchaseFailureReason.DuplicateTransaction ? PurchaseResult.AlreadyOwned
                    : PurchaseResult.Failed;
            cb?.Invoke(res, res == PurchaseResult.AlreadyOwned ? _owned.Find(x => x.productId == id) : null);
        }

        void OnFetched(Orders orders)
        {
            foreach (var o in orders.ConfirmedOrders)
            {
                var r = ReceiptOf(o);
                if (r.productId != null && !Products.IsConsumable(r.productId) && !_owned.Exists(x => x.productId == r.productId)) _owned.Add(r);
            }
            var cb = _restoreDone; _restoreDone = null;
            cb?.Invoke(new List<PurchaseReceipt>(_owned));
        }
    }
}
#endif
