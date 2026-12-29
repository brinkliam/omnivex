using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;
using UnityEngine;

namespace OMX.EditorTools
{
    /// <summary>Haptics.cs talks to the phone's motor directly, which Unity doesn't notice: the permission has to be asked for here, or every buzz fails silently.</summary>
    sealed class AndroidPermissions : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 3;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            const string permission = "android.permission.VIBRATE"; XNamespace a = "http://schemas.android.com/apk/res/android";
            string file = Path.Combine(path, "src/main/AndroidManifest.xml"); var doc = XDocument.Load(file);
            if (doc.Root.Elements("uses-permission").Any(e => (string)e.Attribute(a + "name") == permission)) return;
            doc.Root.Add(new XElement("uses-permission", new XAttribute(a + "name", permission))); doc.Save(file);
            Debug.Log("[OMX] Added " + permission);
        }
    }
}
