using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class ReturnToMenu : MonoBehaviour
{
    [Header("Settings")]
    public string menuSceneName = "NetBootstrap"; 

    void Update()
    {
        // Check for Escape Key
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            DisconnectAndExit();
        }
    }

    public void DisconnectAndExit()
    {
        Debug.Log("Shutting down network and returning to menu...");

        
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            
            Destroy(NetworkManager.Singleton.gameObject);
        }

        // 2. Load the Menu Scene
        SceneManager.LoadScene(menuSceneName);
    }
}