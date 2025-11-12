using UnityEngine;
public enum CharacterType
{
    satori,
    remilia
}
public class PlayerSelectionManager : MonoBehaviour
{
    public static PlayerSelectionManager Instance { get; private set; }

    [Header("選到的角色編號或名稱")]
    public CharacterType selectedCharacterName;

    void Awake()
    {
        // 單例：若已存在，銷毀多餘物件
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SelectCharacter(CharacterType name)
    {
        selectedCharacterName = name;
        Debug.Log($"角色已選擇：{name}");
    }
}
