// SettingsBootstrap.cs
using UnityEngine;
using UnityEngine.UI;

public class SettingsBootstrap : MonoBehaviour
{
    [Header("Targets in this scene")]
    public AudioSource[] volumeTargets; // 場景裡要受控的 AudioSource（BGM、SFX bus等）
    public Image dimOverlay; // 調整亮度用的遮罩
    void Start()
    {
        // 解析度（如果有存）
        int idx = GameSettings.ResolutionIndex;
        if (idx >= 0 && idx < Screen.resolutions.Length)
        {
            var r = Screen.resolutions[idx];
#if UNITY_2022_2_OR_NEWER
            Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow, r.refreshRateRatio);
#else
            Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow, r.refreshRate);
#endif
        }

        // 音量
        float vol = GameSettings.MasterVolume;
        print(vol);
        foreach (var src in volumeTargets)
            if (src) src.volume = vol;
        if (dimOverlay)
        {
            var c = dimOverlay.color;
            c.a = 1f - Mathf.Clamp01(GameSettings.Brightness);
            dimOverlay.color = c;
        }
    }
}
