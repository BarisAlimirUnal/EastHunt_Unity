using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseManager : MonoBehaviour
{
    [Header("UI References")]
    public GameObject pauseMenuPanel;

    [Header("Settings")]
    public string menuSceneName = "NetBootstrap";

    private bool isPaused = false;

    // --- NEW: LISTEN FOR DISCONNECT ---
    private void Start()
    {
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);

        // Subscribe to the Disconnect Event
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnNetworkDisconnect;
        }
    }

    private void OnDestroy()
    {
        // Always clean up listeners when scene changes to prevent errors
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnNetworkDisconnect;
        }
    }

    // This runs automatically when the Host quits (or internet fails)
    private void OnNetworkDisconnect(ulong clientId)
    {
        // If the Server shut down, we (the Client) get this event with our own ID.
        // Or if we are the Host and we shut down, it fires too.
        
        Debug.Log("Disconnected from server. Returning to menu...");
        
        // Ensure the network is fully shut down locally
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }

        // Force load the Menu Scene
        SceneManager.LoadScene(menuSceneName);
    }
    // ----------------------------------

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused) ResumeGame();
            else PauseGame();
        }
    }

    public void PauseGame()
    {
        isPaused = true;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(true);
    }

    public void ResumeGame()
    {
        isPaused = false;
        if (pauseMenuPanel != null) pauseMenuPanel.SetActive(false);
    }

    public void QuitToMenu()
    {
        // Manual Quit Button logic
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            Destroy(NetworkManager.Singleton.gameObject);
        }
        SceneManager.LoadScene(menuSceneName);
    }
}