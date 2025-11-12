using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettingsPanel : MonoBehaviour
{
    [Header("UI")]
    public TMP_Dropdown resolutionDropdown;
    public Slider volumeSlider;
    public Slider brightnessSlider;
    public Button applyButton;
    public Button closeButton;

    [Header("Audio")]
    public AudioSource bgmSource;     // 直接控制音源音量

    [Header("Brightness")]
    public Image dimOverlay;

    private Resolution[] availableRes;
    private int currentResIndex;

    // PlayerPrefs keys
    const string KEY_RESOLUTION = "SET_RES_INDEX";
    const string KEY_VOLUME = "SET_MASTER_VOL";
    const string KEY_BRIGHTNESS = "SET_BRIGHTNESS";

    void Awake()
    {
        // 綁定
        applyButton.onClick.AddListener(ApplyAndSave);
        closeButton.onClick.AddListener(() => gameObject.SetActive(false));

        // 解析度下拉
        BuildResolutionList();

        // 載入偏好或設預設
        float vol = PlayerPrefs.GetFloat(KEY_VOLUME, 0.8f);
        volumeSlider.SetValueWithoutNotify(vol);
        SetVolume(vol);

        float bright = PlayerPrefs.GetFloat(KEY_BRIGHTNESS, 1.0f);
        brightnessSlider.SetValueWithoutNotify(bright);
        SetBrightness(bright);


        // 事件
        volumeSlider.onValueChanged.AddListener(SetVolume);
        brightnessSlider.onValueChanged.AddListener(SetBrightness);

        // 套用之前的解析度選擇（如果有）
        int savedRes = PlayerPrefs.GetInt(KEY_RESOLUTION, currentResIndex);
        savedRes = Mathf.Clamp(savedRes, 0, Mathf.Max(0, resolutionDropdown.options.Count - 1));
        resolutionDropdown.SetValueWithoutNotify(savedRes);
    }

    private void BuildResolutionList()
    {

        availableRes = Screen.resolutions
            .Where(r => r.refreshRateRatio.numerator / (double)r.refreshRateRatio.denominator >= 59.0)
            .GroupBy(r => (r.width, r.height))
            .Select(g => g.Last()) // 任取一個該尺寸的解析度
            .ToArray();

        resolutionDropdown.ClearOptions();

        int currentW = Screen.currentResolution.width;
        int currentH = Screen.currentResolution.height;

        var options = availableRes.Select((r, idx) =>
        {
            if (r.width == currentW && r.height == currentH) currentResIndex = idx;
            return $"{r.width} x {r.height}";
        }).ToList();

        resolutionDropdown.AddOptions(options);
        resolutionDropdown.value = currentResIndex;
        resolutionDropdown.RefreshShownValue();
    }

    private void SetVolume(float v)
    {
        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(v);
    }

    private void SetBrightness(float value01)
    {
        if (dimOverlay != null)
        {
            var c = dimOverlay.color;
            c.a = 1f - Mathf.Clamp01(value01); // 亮度→暗度
            dimOverlay.color = c;
        }
    }

    private void ApplyAndSave()
    {
        print("Apply settings");
        // 解析度
        int idx = resolutionDropdown.value;
        if (idx >= 0 && idx < availableRes.Length)
        {
            var r = availableRes[idx];

            Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow, r.refreshRateRatio);
            GameSettings.ResolutionIndex = idx;
        }

        // 音量 & 亮度
        GameSettings.MasterVolume = Mathf.Clamp01(volumeSlider.value);
        GameSettings.Brightness = Mathf.Clamp01(brightnessSlider.value);

        gameObject.SetActive(false);
    }
}
