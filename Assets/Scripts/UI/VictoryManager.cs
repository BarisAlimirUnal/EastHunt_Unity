using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class VictoryManager : NetworkBehaviour
{
    public static VictoryManager Instance;

    [Header("UI References")]
    public GameObject victoryPanel;
    public TMP_Text winnerText;
    public Button menuButton;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (menuButton != null) menuButton.onClick.AddListener(OnMenuClicked);
    }

    // --- CONDITION 1: SPIES WIN (Called by TaskManager) ---
    public void TriggerSpiesWin()
    {
        if (!IsServer) return;
        EndGameClientRpc("SPIES WIN!", Color.green);
    }

    // --- CONDITION 2: HUNTERS WIN (Called by PlayerController) ---
    public void CheckHuntersWin()
    {
        if (!IsServer) return;

        // Debug: Let's see what's happening
        Debug.Log("[VictoryManager] Checking for winner...");

        // 1. Find ALL PlayerControllers currently in the scene
        // (This is safer than ConnectedClientsList for Game Jams)
        PlayerController[] allPlayers = FindObjectsOfType<PlayerController>();

        int spyCount = 0;
        int hunterCount = 0;

        foreach (var player in allPlayers)
        {
            // Check their team
            if (player.currentTeam.Value == PlayerTeam.Spy)
            {
                spyCount++;
                Debug.Log($"Found Spy: {player.name} (NetID: {player.NetworkObjectId})");
            }
            else
            {
                hunterCount++;
            }
        }

        Debug.Log($"Status Report: {spyCount} Spies left, {hunterCount} Hunters.");

        // 2. If no spies are left, Hunters win!
        if (spyCount == 0)
        {
            Debug.Log("No Spies left! TRIGGERING VICTORY.");
            EndGameClientRpc("HUNTERS WIN!", Color.red);
        }
    }

    // --- SHOW UI ON ALL CLIENTS ---
    [ClientRpc]
    private void EndGameClientRpc(string message, Color color)
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            winnerText.text = message;
            winnerText.color = color;
        }
        
        // Optional: Stop player movement here if you want
        Time.timeScale = 0f; // Pauses the game logic locally
    }

    private void OnMenuClicked()
    {
        // Unpause time before leaving
        Time.timeScale = 1f;
        
        // Shutdown and leave
        if (NetworkManager.Singleton != null) NetworkManager.Singleton.Shutdown();
        SceneManager.LoadScene("MainMenu"); // Or your Main Menu name
    }
}