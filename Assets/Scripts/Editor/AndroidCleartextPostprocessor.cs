#if UNITY_EDITOR && UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

/// <summary>
/// Post-processes the generated Android Gradle project to safely inject
/// <c>android:usesCleartextTraffic="true"</c> into the application manifest.
/// This permits non-HTTPS connections to local microservices (FastAPI, MediaMTX, Socket.IO)
/// without overriding or corrupting Unity's internal player activity or Meta Quest OpenXR manifests.
/// </summary>
public class AndroidCleartextPostprocessor : IPostGenerateGradleAndroidProject
{
    /// <summary>
    /// Execution order for post-processing. Runs late to ensure all packages have completed manifest generation.
    /// </summary>
    public int callbackOrder => 999;

    /// <summary>
    /// Invoked after Unity generates the Android Gradle project files.
    /// </summary>
    /// <param name="path">Absolute path to the generated Android Gradle module.</param>
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
        if (!File.Exists(manifestPath)) return;

        XmlDocument doc = new XmlDocument();
        doc.Load(manifestPath);

        XmlNode appNode = doc.SelectSingleNode("/manifest/application");
        if (appNode != null)
        {
            const string ns = "http://schemas.android.com/apk/res/android";
            
            // Check if attribute already exists
            XmlAttribute existingAttr = appNode.Attributes["android:usesCleartextTraffic"];
            if (existingAttr == null)
            {
                XmlAttribute cleartextAttr = doc.CreateAttribute("android", "usesCleartextTraffic", ns);
                cleartextAttr.Value = "true";
                appNode.Attributes.Append(cleartextAttr);
            }
            else
            {
                existingAttr.Value = "true";
            }

            doc.Save(manifestPath);
            UnityEngine.Debug.Log("[AndroidCleartextPostprocessor] Successfully injected android:usesCleartextTraffic='true' into AndroidManifest.xml");
        }
    }
}
#endif
