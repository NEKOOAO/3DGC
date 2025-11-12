// GameSettings.cs
using UnityEngine;

public static class GameSettings
{
    const string KEY_RES = "SET_RES_INDEX";
    const string KEY_VOL = "SET_VOL";
    const string KEY_BRIGHT = "SET_BRIGHT";

    public static CharacterType SelectedCharacter
    {
        get => (CharacterType)PlayerPrefs.GetInt("CHAR_TYPE", 0);
        set { PlayerPrefs.SetInt("CHAR_TYPE", (int)value); PlayerPrefs.Save(); }
    }

    public static int ResolutionIndex
    {
        get => PlayerPrefs.GetInt(KEY_RES, -1);       // -1 代表尚未設定
        set { PlayerPrefs.SetInt(KEY_RES, value); PlayerPrefs.Save(); }
    }

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat(KEY_VOL, 0.8f);
        set { PlayerPrefs.SetFloat(KEY_VOL, value); PlayerPrefs.Save(); }
    }

    public static float Brightness
    {
        get => PlayerPrefs.GetFloat(KEY_BRIGHT, 1.0f);
        set { PlayerPrefs.SetFloat(KEY_BRIGHT, value); PlayerPrefs.Save(); }
    }
}
