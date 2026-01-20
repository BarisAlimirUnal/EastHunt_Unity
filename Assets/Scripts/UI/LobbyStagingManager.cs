using Unity.Netcode;
using UnityEngine;
using TMPro;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using Unity.Networking.Transport.Relay;
using Unity.Netcode.Transports.UTP;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class LobbyStagingManager : NetworkBehaviour
{
    [Header("UI References")]
    public TMP_Text joinCodeText;
    public Transform playerListContainer;
    public GameObject playerListItemPrefab; 
    public GameObject startGameButton;
    public GameObject startHostButton; 

    private NetworkList<LobbyPlayerData> lobbyPlayers; 

    private void Awake()
    {
        lobbyPlayers = new NetworkList<LobbyPlayerData>();
    }

    private void Start()
    {
        startGameButton.SetActive(false);
    
        if (NetworkManager.Singleton.IsClient || NetworkManager.Singleton.IsServer)
        {
            startHostButton.SetActive(false); 
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            
            if (IsHost && lobbyPlayers.Count == 0)
            {
                OnClientConnected(OwnerClientId);
            }
        }

        lobbyPlayers.OnListChanged += HandleLobbyPlayersChanged;
    }


        public async void OnStartHostClicked()
        {
            startHostButton.SetActive(false);
            joinCodeText.text = "Creating Relay...";

            try 
            {
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(4); 
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                
                joinCodeText.text = "Join Code: " + joinCode;

                var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
                transport.SetRelayServerData(new RelayServerData(allocation, "dtls")); 
                string myName = PlayerPrefs.GetString("PlayerName", "Host");
                ConnectionGatekeeper.UpdateConnectionPayload(myName);

                NetworkManager.Singleton.StartHost();
            }
            catch (System.Exception e)
            {
                Debug.LogError(e);
                joinCodeText.text = "Error creating Relay";
                startHostButton.SetActive(true);
            }
        }

    

    private void OnClientConnected(ulong clientId)
    {
        // 1. Prevent Duplicates
        foreach (var player in lobbyPlayers)
        {
            if (player.ClientId == clientId) return; 
        }

        // 2. Fetch Name from Gatekeeper (Quest 16)
        string pName = "Unknown";
        
        if (ConnectionGatekeeper.ClientNames.TryGetValue(clientId, out string storedName))
        {
            pName = storedName;
        }
        else if (clientId == OwnerClientId)
        {
            // Fallback for Host if Gatekeeper didn't catch it yet
            pName = PlayerPrefs.GetString("PlayerName", "Host");
        }

        lobbyPlayers.Add(new LobbyPlayerData 
        { 
            ClientId = clientId, 
            PlayerName = pName,
            IsReady = false 
        });
    }

    [ServerRpc(RequireOwnership = false)]
    public void ToggleReadyServerRpc(ServerRpcParams rpcParams = default)
    {
        for (int i = 0; i < lobbyPlayers.Count; i++)
        {
            if (lobbyPlayers[i].ClientId == rpcParams.Receive.SenderClientId)
            {
                var player = lobbyPlayers[i];
                player.IsReady = !player.IsReady;
                
                lobbyPlayers[i] = player;
            }
        }
        CheckAllReady();
    }
    
    // Need a separate RPC to send name immediately upon join
    [ServerRpc(RequireOwnership = false)]
    public void SetNameServerRpc(string name, ServerRpcParams rpcParams = default)
    {
         for (int i = 0; i < lobbyPlayers.Count; i++)
        {
            if (lobbyPlayers[i].ClientId == rpcParams.Receive.SenderClientId)
            {
                var player = lobbyPlayers[i];
                player.PlayerName = name;
                lobbyPlayers[i] = player;
            }
        }
    }

    private void CheckAllReady()
    {
        bool allReady = true;
        foreach (var player in lobbyPlayers)
        {
            if (!player.IsReady) allReady = false;
        }
        
        // Only host sees Start Game button
        if (IsHost) startGameButton.SetActive(allReady);
    }

    // --- UI UPDATES ---
    private void HandleLobbyPlayersChanged(NetworkListEvent<LobbyPlayerData> changeEvent)
    {
        // Clear and rebuild list (Simple approach)
        foreach (Transform child in playerListContainer) Destroy(child.gameObject);

        foreach (var player in lobbyPlayers)
        {
            var item = Instantiate(playerListItemPrefab, playerListContainer);
            item.GetComponent<TMP_Text>().text = $"{player.PlayerName} - {(player.IsReady ? "READY" : "WAITING")}";
        }
    }
    
    // Called by the UI "Ready" button
    public void OnReadyButtonPressed()
    {
        if (IsSpawned)
        {
            ToggleReadyServerRpc();
            // Send name just in case it wasn't set (simplified)
            SetNameServerRpc(PlayerPrefs.GetString("PlayerName"));
        }
    }

    public void OnStartGameClicked()
    {
        if (IsHost)
        {
            NetworkManager.Singleton.SceneManager.LoadScene("GameScene", LoadSceneMode.Single);
        }
    }
}