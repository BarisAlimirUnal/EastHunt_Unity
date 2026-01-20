using Unity.Netcode;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Core; 
using UnityEngine;
using TMPro;

public class JoinManager : MonoBehaviour
{
    [Header("UI References")]
    public TMP_InputField joinCodeInput;
    public TMP_Text statusText; 

    private async void Start()
    {
        if (statusText != null) statusText.text = "";
        
        // Ensure Unity Services are initialized (Crucial for Relay)
        try 
        {
            if (UnityServices.State == ServicesInitializationState.Uninitialized)
            {
                await UnityServices.InitializeAsync();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Services Init Error: {e.Message}");
        }
    }

    public async void OnJoinClicked()
    {
        // 1. SAFETY: Ensure Network is clean before trying
        if (NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SetStatus("Connecting...");

        // 2. SAFETY: Move ALL logic inside the try block
        try
        {
            // Check Reference
            if (joinCodeInput == null)
            {
                throw new System.Exception("Join Code Input Field is not assigned in Inspector!");
            }

            string joinCode = joinCodeInput.text;

            if (string.IsNullOrEmpty(joinCode))
            {
                SetStatus("Error: Please enter a code.");
                return;
            }

            SetStatus("Verifying Code...");

            // 3. Get Allocation (This is where Wrong Code throws an error)
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            SetStatus("Code Accepted. Configuring...");

            // 4. Configure Transport
            var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));

            // 5. Set Payload
            string myName = PlayerPrefs.GetString("PlayerName", "Client");
            
            // Just call the static method directly. 
            // If the script exists in your project, this will work.
            ConnectionGatekeeper.UpdateConnectionPayload(myName);

            // 6. Start Client
            SetStatus("Joining Game...");
            
            // Subscribe cleanup (prevent memory leaks by removing old listeners first)
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnect;
            
            bool started = NetworkManager.Singleton.StartClient();
            
            if (!started)
            {
                SetStatus("Error: Failed to start Client (Internal Netcode Error).");
            }
        }
        catch (RelayServiceException e)
        {
            // This catches the WRONG CODE specifically
            SetStatus("Invalid Join Code."); 
            // We use LogWarning instead of LogError so the Editor doesn't Pause
            Debug.LogWarning($"Relay Join Failed: {e.Message}");
        }
        catch (System.Exception e)
        {
            // Catches missing references or other crashes
            SetStatus("Connection Error.");
            Debug.LogError($"Crash Prevented: {e.Message}");
        }
    }

    private void OnClientDisconnect(ulong clientId)
    {
        SetStatus("Disconnected by Host.");
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnect;
    }

    private void SetStatus(string msg)
    {
        if (statusText != null) statusText.text = msg;
        Debug.Log($"[Join Manager] {msg}");
    }
}