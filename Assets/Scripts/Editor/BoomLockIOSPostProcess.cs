#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

/// <summary>
/// iOS Xcode projesi dışa aktarma yardımcısı. Export sonrası Info.plist ayarlarını
/// ve UnityFramework için gerekli ses/UI framework bağlantılarını ekler.
/// </summary>
public static class BoomLockIOSPostProcess
{
    public const string DefaultExportPath = "Builds/iOS";

#if UNITY_IOS
    private static readonly string[] RequiredUnityFrameworks =
    {
        "AVFoundation.framework",
        "AudioToolbox.framework",
        "UIKit.framework"
    };
#endif

    public static void ExportXcodeProject()
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            throw new InvalidOperationException("EditorBuildSettings içinde aktif sahne bulunamadı.");
        }

        string exportPath = Path.GetFullPath(DefaultExportPath);
        if (Directory.Exists(exportPath))
        {
            Directory.Delete(exportPath, true);
        }
        Directory.CreateDirectory(exportPath);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = exportPath,
            target = BuildTarget.iOS,
            options = BuildOptions.None
        };

        // Spotify / Apple Music gibi arka plan müziklerinin BoomLock ile birlikte çalmaya devam etmesini sağla.
        // Unity 6'da PlayerSettings.iOS.muteOtherAudioSources yerine ortak PlayerSettings.muteOtherAudioSources kullanılır.
        PlayerSettings.muteOtherAudioSources = false;

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors > 0)
        {
            throw new InvalidOperationException(
                $"iOS Xcode dışa aktarımı başarısız oldu: {report.summary.result}, hata: {report.summary.totalErrors}");
        }

        // UNITY_IOS aktif değilse PostProcessBuild çalışmayabileceği için Info.plist'i burada da güvene al
        EnsureInfoPlistKeys(exportPath);
#if UNITY_IOS
        EnsureFrameworks(exportPath);
#endif
        Debug.Log($"[BoomLockIOSPostProcess] iOS Xcode projesi hazır: {exportPath}");
    }

    [PostProcessBuild(100)]
    public static void OnPostProcessBuild(BuildTarget buildTarget, string pathToBuiltProject)
    {
        if (buildTarget != BuildTarget.iOS)
        {
            return;
        }

        EnsureInfoPlistKeys(pathToBuiltProject);
#if UNITY_IOS
        EnsureFrameworks(pathToBuiltProject);
#endif
    }

#if UNITY_IOS
    // UnityFramework hedefine ses oturumu ve titreşim eklentilerinin ihtiyaç duyduğu sistem framework'lerini bağlar.
    private static void EnsureFrameworks(string pathToBuiltProject)
    {
        string pbxPath = PBXProject.GetPBXProjectPath(pathToBuiltProject);
        if (!File.Exists(pbxPath))
        {
            Debug.LogWarning($"[BoomLockIOSPostProcess] PBXProject dosyası bulunamadı: {pbxPath}");
            return;
        }

        PBXProject proj = new PBXProject();
        proj.ReadFromFile(pbxPath);

        string frameworkTargetGuid = proj.GetUnityFrameworkTargetGuid();
        if (string.IsNullOrEmpty(frameworkTargetGuid))
        {
            Debug.LogWarning("[BoomLockIOSPostProcess] UnityFramework hedef GUID değeri bulunamadı.");
            return;
        }

        bool changed = false;
        foreach (string framework in RequiredUnityFrameworks)
        {
            if (!proj.ContainsFramework(frameworkTargetGuid, framework))
            {
                proj.AddFrameworkToProject(frameworkTargetGuid, framework, false);
                changed = true;
            }
        }

        if (changed)
        {
            proj.WriteToFile(pbxPath);
        }
    }
#endif

    private static void EnsureInfoPlistKeys(string pathToBuiltProject)
    {
        string plistPath = Path.Combine(pathToBuiltProject, "Info.plist");
        if (!File.Exists(plistPath))
        {
            return;
        }

#if UNITY_IOS
        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);
        PlistElementDict root = plist.root;
        root.SetBoolean("CADisableMinimumFrameDurationOnPhone", true);
        root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        plist.WriteToFile(plistPath);
#else
        // UNITY_IOS tanımlı değilse (ör. Windows Editor'da) aynı anahtarları doğrudan XML'e ekle
        string xml = File.ReadAllText(plistPath);
        string addition = "";
        if (!xml.Contains("CADisableMinimumFrameDurationOnPhone"))
        {
            addition += "    <key>CADisableMinimumFrameDurationOnPhone</key>\n    <true/>\n";
        }
        if (!xml.Contains("ITSAppUsesNonExemptEncryption"))
        {
            addition += "    <key>ITSAppUsesNonExemptEncryption</key>\n    <false/>\n";
        }
        if (!string.IsNullOrEmpty(addition))
        {
            int insertIndex = xml.LastIndexOf("</dict>", StringComparison.Ordinal);
            if (insertIndex >= 0)
            {
                xml = xml.Insert(insertIndex, addition);
                File.WriteAllText(plistPath, xml);
            }
        }
#endif
    }
}
#endif
