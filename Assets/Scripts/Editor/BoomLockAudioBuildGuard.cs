#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Android ve iOS derlemeleri öncesinde harici arka plan müziğinin (Spotify, Apple Music,
/// YouTube Music vb.) oyun açıldığında kesilmemesi için PlayerSettings.muteOtherAudioSources
/// ayarının kapalı (false) kalmasını garanti altına alır.
/// </summary>
public sealed class BoomLockAudioBuildGuard : IPreprocessBuildWithReport
{
    public int callbackOrder => -100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report == null)
        {
            return;
        }

        BuildTarget target = report.summary.platform;
        if (target != BuildTarget.Android && target != BuildTarget.iOS)
        {
            return;
        }

        if (PlayerSettings.muteOtherAudioSources)
        {
            PlayerSettings.muteOtherAudioSources = false;
            AssetDatabase.SaveAssets();
            Debug.Log("[BoomLockAudioBuildGuard] PlayerSettings.muteOtherAudioSources=false olarak zorlandı (arka plan müziği korunuyor).");
        }
    }
}
#endif
