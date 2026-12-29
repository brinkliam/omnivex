using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace OMX.EditorTools
{
    /// <summary>
    /// Wires the app icon into Player Settings: default icon and the two Android adaptive layers. The pictures themselves come from
    /// tools/art/appicon.py (the game's own creature biting into a planet), which also writes the Play Store and browser icons.
    /// </summary>
    public static class IconMaker
    {
        const string Dir = "Assets/Omnivex/Branding";

        [MenuItem("Omnivex/Apply Icons")]
        public static void Generate()
        {
            Texture2D Take(string name)
            {
                string p = Dir + "/" + name; var imp = (TextureImporter)AssetImporter.GetAtPath(p);
                if (imp.mipmapEnabled || imp.textureCompression != TextureImporterCompression.Uncompressed || !imp.alphaIsTransparency || imp.npotScale != TextureImporterNPOTScale.None)
                {
                    imp.textureType = TextureImporterType.Default; imp.mipmapEnabled = false; imp.alphaIsTransparency = true;
                    imp.npotScale = TextureImporterNPOTScale.None; imp.textureCompression = TextureImporterCompression.Uncompressed; imp.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            }
            Texture2D full = Take("icon_full.png"), back = Take("icon_adaptive_bg.png"), front = Take("icon_adaptive_fg.png");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            var android = UnityEditor.Build.NamedBuildTarget.Android; var kind = AndroidPlatformIconKind.Adaptive; var icons = PlayerSettings.GetPlatformIcons(android, kind);
            foreach (var icon in icons) icon.SetTextures(back, front);
            PlayerSettings.SetPlatformIcons(android, kind, icons); AssetDatabase.SaveAssets(); Debug.Log("[OMX] Icons applied.");
        }

        /// <summary>CLI entry point: apply and quit.</summary>
        public static void GenerateBatch() { Generate(); if (Application.isBatchMode) EditorApplication.Exit(0); }
    }
}
