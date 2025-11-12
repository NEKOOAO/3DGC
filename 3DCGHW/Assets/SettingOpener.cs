using UnityEngine;
using UnityEngine.UI;

public class SettingsOpener : MonoBehaviour
{
    public GameObject settingsPopup;

    void Start()
    {
        GetComponent<Button>().onClick.AddListener(() =>
        {
            if (settingsPopup != null)
                settingsPopup.SetActive(true);
        });
    }
}
