using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Services.Core;
using Unity.Services.Authentication;

public class MainMenuManager : MonoBehaviour
{
    async void Start()
    {
        // Authenticate immediately (needed for Relay)
        await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public void OnHostClicked()
    {
        // Load the Lobby Staging scene where we will initialize the host
        SceneManager.LoadScene("LobbyStaging");
    }

    public void OnJoinClicked()
    {
        SceneManager.LoadScene("JoinScene");
    }

    public void OnQuitClicked()
    {
        Application.Quit();
    }
}