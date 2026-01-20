using Unity.Netcode;
using UnityEngine;

public class GameStateManager : NetworkBehaviour
{
    public static GameStateManager Instance;

    
    public NetworkList<PlayerNetworkState> LeaderboardData;

    private void Awake()
    {
        Instance = this;
        LeaderboardData = new NetworkList<PlayerNetworkState>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            
            
            if (!IsPlayerRegistered(NetworkManager.Singleton.LocalClientId))
            {
                RegisterPlayer(NetworkManager.Singleton.LocalClientId);
            }


            foreach (ulong id in NetworkManager.Singleton.ConnectedClientsIds)
            {
                if (!IsPlayerRegistered(id))
                {
                    RegisterPlayer(id);
                }
            }
            // -------------------
        }
    }

    // Helper to prevent duplicates
    private bool IsPlayerRegistered(ulong clientId)
    {
        foreach (var player in LeaderboardData)
        {
            if (player.ClientId == clientId) return true;
        }
        return false;
    }

    private void OnClientConnected(ulong clientId)
    {
        RegisterPlayer(clientId);
    }

    private void OnClientDisconnected(ulong clientId)
    {
       
        for (int i = 0; i < LeaderboardData.Count; i++)
        {
            if (LeaderboardData[i].ClientId == clientId)
            {
                LeaderboardData.RemoveAt(i);
                break;
            }
        }
    }

    private void RegisterPlayer(ulong id)
    {
        // 1. SAFETY CHECK: Is this player already in the list?
        for (int i = 0; i < LeaderboardData.Count; i++)
        {
            if (LeaderboardData[i].ClientId == id)
            {
                // They are already here! Do NOT overwrite them.
                Debug.Log($"[Leaderboard] Player {id} is already registered. Skipping overwrite.");
                return;
            }
        }

        // 2. Add New Player (Only if they weren't found)
        Debug.Log($"[Leaderboard] Registering NEW Player {id}");
        
        PlayerNetworkState newUser = new PlayerNetworkState
        {
            ClientId = id,
            PlayerName = $"Player {id}", // Default name (will be updated by the Sync loop later)
            Score = 0,
            Team = (id == NetworkManager.Singleton.LocalClientId) ? PlayerTeam.Hunter : PlayerTeam.Spy
        };

        LeaderboardData.Add(newUser);
    }

    // --- SCORING FUNCTIONS ---

    public void UpdateName(ulong clientId, string name)
    {
        if (!IsServer) return;

        for (int i = 0; i < LeaderboardData.Count; i++)
        {
            if (LeaderboardData[i].ClientId == clientId)
            {
                var data = LeaderboardData[i];
                data.PlayerName = name; // Update the FixedString
                LeaderboardData[i] = data; // Re-assign to trigger sync
                Debug.Log($"[Leaderboard] Renamed Player {clientId} to {name}");
                return;
            }
        }
    }

    public void AddScore(ulong clientId, int points)
    {
        if (!IsServer) return;

        for (int i = 0; i < LeaderboardData.Count; i++)
        {
            if (LeaderboardData[i].ClientId == clientId)
            {
                
                var data = LeaderboardData[i];
                data.Score += points;
                LeaderboardData[i] = data; 
                Debug.Log($"Added {points} to Player {clientId}. New Score: {data.Score}");
                return;
            }
        }
    }

    public void UpdateTeam(ulong clientId, PlayerTeam newTeam)
    {
        if (!IsServer) return;

        for (int i = 0; i < LeaderboardData.Count; i++)
        {
            if (LeaderboardData[i].ClientId == clientId)
            {
                var data = LeaderboardData[i];
                data.Team = newTeam;
                LeaderboardData[i] = data;
                return;
            }
        }
    }
    
    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
             NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
             NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }

    public override void OnDestroy()
    {
        // Always clean up Native Collections (NetworkList)
        if (LeaderboardData != null)
        {
            LeaderboardData.Dispose();
        }

        base.OnDestroy();
    }
}