using Unity.Netcode;
using UnityEngine;
using Unity.Services.Core; 

public class NetworkBootstrapper : MonoBehaviour
{
    [Header("References")]
    public GameObject networkManagerPrefab; // Drag your Prefab here

    private async void Awake()
    {
        // 1. Singleton Check
        // If the NetworkManager already exists (passed from another scene), do nothing.
        if (NetworkManager.Singleton != null)
        {
            return; 
        }

        Debug.LogWarning("NetworkManager missing! Spawning a new one...");

        // 2. Spawn the NetworkManager
        Instantiate(networkManagerPrefab);
        
        // 3. Ensure Unity Services are Initialized (Safety Check)
        // Since we skipped the original Bootstrap scene, we might need to init services again.
        if (UnityServices.State == ServicesInitializationState.Uninitialized)
        {
            await UnityServices.InitializeAsync();
        }
    }
}