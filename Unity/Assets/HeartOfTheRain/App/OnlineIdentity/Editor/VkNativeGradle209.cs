#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor.Android;
using UnityEditor.Build;

namespace HeartOfTheRain.App.OnlineIdentity.Editor {
    // Generated-project edit only. The VK key is read by Gradle from the build
    // process environment and is never written to Unity source or build logs.
    public sealed class VkNativeGradle209 : IPostGenerateGradleAndroidProject {
        public int callbackOrder => 180;
        const string Repo = "maven { url 'https://nexus-external.vkteam.ru/repository/maven/' }";
        const string Dependency = "    implementation('com.vk.id:vkid:2.7.3') { version { strictly '2.7.3' } }\n"
            + "    implementation 'androidx.activity:activity:1.9.2'\n";

        public void OnPostGenerateGradleAndroidProject(string unityLibrary) { Apply(unityLibrary); }

        public static void Apply(string unityLibrary) {
            string root = Path.GetFullPath(Path.Combine(unityLibrary, ".."));
            string settings = Path.Combine(root, "settings.gradle");
            string module = Path.Combine(unityLibrary, "HeartOfTheRainIdentity82.androidlib", "build.gradle");
            string launcher = Path.Combine(root, "launcher", "build.gradle");
            if (!File.Exists(settings) || !File.Exists(module) || !File.Exists(launcher))
                throw new BuildFailedException("VK ID Android Gradle modules are missing.");
            string s = File.ReadAllText(settings);
            if (!s.Contains(Repo)) {
                int index = s.IndexOf("dependencyResolutionManagement", StringComparison.Ordinal);
                if (index < 0) throw new BuildFailedException("VK ID requires Gradle dependencyResolutionManagement.");
                int central = s.IndexOf("mavenCentral()", index, StringComparison.Ordinal);
                if (central < 0) throw new BuildFailedException("VK ID Maven insertion point is missing.");
                s = s.Insert(central + "mavenCentral()".Length, "\n        " + Repo);
                File.WriteAllText(settings, s, new UTF8Encoding(false));
            }
            string m = File.ReadAllText(module);
            if (!m.Contains("com.vk.id:vkid:2.7.3")) {
                int marker = m.IndexOf("dependencies {", StringComparison.Ordinal);
                if (marker < 0) throw new BuildFailedException("VK ID library dependencies block is missing.");
                m = m.Insert(marker + "dependencies {".Length, "\n" + Dependency);
                File.WriteAllText(module, m, new UTF8Encoding(false));
            }
            string l = File.ReadAllText(launcher);
            if (!l.Contains("HOTR_VK_ID_ANDROID_CLIENT_SECRET")) {
                l += "\n// VK ID native SDK uses its own vk<client-id>://vk.ru/blank.html redirect.\n"
                    + "def hotrVkEnabled = System.getenv('HOTR_VK_ID_ANDROID_ENABLED') == '1'\n"
                    + "def hotrVkSecret = System.getenv('HOTR_VK_ID_ANDROID_CLIENT_SECRET')\n"
                    + "if (hotrVkEnabled && (hotrVkSecret == null || hotrVkSecret.trim().isEmpty())) "
                    + "throw new GradleException('VK ID native key is required in build environment')\n"
                    + "android.defaultConfig.manifestPlaceholders.putAll(["
                    + "VKIDClientID:'54867814', VKIDClientSecret:(hotrVkEnabled ? hotrVkSecret : 'UNCONFIGURED'), "
                    + "VKIDRedirectHost:'vk.ru', VKIDRedirectScheme:'vk54867814'])\n";
                File.WriteAllText(launcher, l, new UTF8Encoding(false));
            }
        }
    }
}
#endif
