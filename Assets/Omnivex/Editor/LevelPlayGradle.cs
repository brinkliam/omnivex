using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEngine;

namespace OMX.EditorTools
{
    /// <summary>
    /// LevelPlay lists its Android libraries (the ironSource mediation SDK and the ad-ID service) in
    /// Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml and expects Google's External Dependency Manager to add them
    /// to Gradle. This project doesn't use EDM, so this hook adds the same libraries to unityLibrary/build.gradle on every
    /// Android build, the way Unity IAP declares its billing library. The versions always come from LevelPlay's own XML.
    /// </summary>
    sealed class LevelPlayGradle : IPostGenerateGradleAndroidProject
    {
        const string Xml = "Assets/LevelPlay/Editor/IronSourceSDKDependencies.xml";
        const string Start = "// Dependencies for LevelPlay (added by OMX.EditorTools.LevelPlayGradle).";
        const string End = "// End of dependencies for LevelPlay.";

        public int callbackOrder => 2;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            if (!File.Exists(Xml)) return;
            var specs = XDocument.Load(Xml).Descendants("androidPackage")
                .Select(e => (string)e.Attribute("spec")).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
            if (specs.Count == 0) return;

            var gradle = Path.Combine(path, "build.gradle");
            if (!File.Exists(gradle)) { Debug.LogWarning("[OMX] LevelPlay: no build.gradle at " + gradle); return; }
            var text = File.ReadAllText(gradle);
            int a = text.IndexOf(Start, StringComparison.Ordinal);
            if (a >= 0)
            {
                int b = text.IndexOf(End, a, StringComparison.Ordinal);
                if (b >= 0) text = text.Remove(a, b + End.Length - a);
            }
            var sb = new StringBuilder();
            sb.AppendLine().AppendLine(Start).AppendLine("dependencies {");
            foreach (var s in specs) sb.AppendLine("    implementation '" + s + "'");
            sb.AppendLine("}").AppendLine(End);
            File.WriteAllText(gradle, text.TrimEnd() + Environment.NewLine + sb);
            Debug.Log("[OMX] LevelPlay Gradle dependencies: " + string.Join(", ", specs));
        }
    }
}
