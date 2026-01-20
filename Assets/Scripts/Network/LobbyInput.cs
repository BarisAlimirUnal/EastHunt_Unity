using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;
using Unity.Services.Lobbies; // Required to delete the lobby

public class LobbyInput : MonoBehaviour
{
    

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            QuitLobbyAndReturn();
        }
    }

    private async void QuitLobbyAndReturn()
    {
        Debug.Log("Cleaning up Lobby and returning to menu...");

        // 1. Delete the Cloud Lobby (So you aren't stuck "in" a game on the server)
        // We check GameData.CurrentLobbyId (assuming you saved it when creating the lobby)
        if (NetworkManager.Singleton.IsServer && !string.IsNullOrEmpty(GameData.CurrentLobbyId))
        {
            try
            {
                await LobbyService.Instance.DeleteLobbyAsync(GameData.CurrentLobbyId);
                GameData.CurrentLobbyId = ""; // Clear the ID
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"Lobby Cleanup Error: {e.Message}");
            }
        }

        // 2. Shutdown Netcode
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
            
            // --- CRITICAL FIX ---
            // We must DESTROY the NetworkManager so it doesn't carry over to the menu
            Destroy(NetworkManager.Singleton.gameObject); 
        }

        // 3. Go back to Menu
        SceneManager.LoadScene("MainMenu");
    }
}