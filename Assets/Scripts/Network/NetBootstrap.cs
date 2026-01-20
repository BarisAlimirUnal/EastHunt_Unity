using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetBootstrap : MonoBehaviour
{
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        // Automatically load the Name Input scene next
        SceneManager.LoadScene("NameInput");
    }
}