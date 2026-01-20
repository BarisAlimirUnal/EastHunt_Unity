using Unity.Netcode;
using UnityEngine;
using Unity.Services.Authentication;
using System.Text;
using System.Collections.Generic; 

public class ConnectionGatekeeper : MonoBehaviour
{
    private NetworkManager _networkManager;

    public static Dictionary<ulong, string> ClientNames = new Dictionary<ulong, string>();

    private void Awake()
    {
        _networkManager = GetComponent<NetworkManager>();
        
        _networkManager.ConnectionApprovalCallback = ApprovalCheck;
        _networkManager.OnServerStarted += OnServerReady;
        _networkManager.OnClientDisconnectCallback += OnClientDisconnect;
    }

    private void OnServerReady()
    {
        if (_networkManager.IsServer)
        {
            ClientNames[_networkManager.LocalClientId] = PlayerPrefs.GetString("PlayerName", "Host");
        }
    }

    private void ApprovalCheck(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
    {
        response.Approved = true;
        response.CreatePlayerObject = true;
        response.PlayerPrefabHash = null;

        string payload = System.Text.Encoding.UTF8.GetString(request.Payload);
        
        try 
        {
            UserData data = JsonUtility.FromJson<UserData>(payload);
            
        
            if (ClientNames.ContainsKey(request.ClientNetworkId))
            {
                ClientNames[request.ClientNetworkId] = data.userName;
            }
            else
            {
                ClientNames.Add(request.ClientNetworkId, data.userName);
            }

            Debug.Log($"[Gatekeeper] Authorized: {data.userName} (ID: {request.ClientNetworkId})");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[Gatekeeper] Bad Payload: {payload}");
            response.Approved = false;
        }
    }

    private void OnClientDisconnect(ulong clientId)
    {
        if (_networkManager.IsServer)
        {
            if (ClientNames.ContainsKey(clientId))
            {
                ClientNames.Remove(clientId);
                Debug.Log($"[Gatekeeper] Removed data for Client {clientId}");
            }
        }
    }

   
    public static void UpdateConnectionPayload(string playerName)
    {
        string authId = AuthenticationService.Instance.PlayerId;
        var userData = new UserData { userName = playerName, userAuthId = authId };
        string jsonPayload = JsonUtility.ToJson(userData);
        NetworkManager.Singleton.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(jsonPayload);
    }
}