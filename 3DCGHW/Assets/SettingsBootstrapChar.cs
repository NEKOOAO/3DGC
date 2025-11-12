using System.Collections;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;

public class SettingsBootstrapChar : MonoBehaviour
{
   [SerializeField] GameObject remilia;
    [SerializeField] GameObject satori;
    [SerializeField] Animator rei_ani,satori_ani;
    [SerializeField] PlayerMovement moveController;


    // Start is called before the first frame update
    void Start()
    {
        if (GameSettings.SelectedCharacter == CharacterType.remilia)
        {
            moveController.animator = rei_ani;
            remilia.SetActive(true);
            satori.SetActive(false);
        }
        else if (GameSettings.SelectedCharacter == CharacterType.satori)
        {
            moveController.animator = satori_ani;
            satori.SetActive(true);
            remilia.SetActive(false);
        }
    }


}
