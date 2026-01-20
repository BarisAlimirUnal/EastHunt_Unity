using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;

public class NameInputManager : MonoBehaviour
{
    public TMP_InputField nameInput;
    public UnityEngine.UI.Button confirmButton;

    void Start()
    {
        confirmButton.onClick.AddListener(OnConfirm);
    }

    void OnConfirm()
    {
        string pName = nameInput.text;
        if (pName.Length > 0 && pName.Length <= 12) 
        {
            // Save persistent name
            PlayerPrefs.SetString("PlayerName", pName);
            SceneManager.LoadScene("MainMenu");
        }
    }
}