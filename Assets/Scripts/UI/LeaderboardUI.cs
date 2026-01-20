using Unity.Netcode;
using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq; // Needed for Sorting

public class LeaderboardUI : MonoBehaviour
{
    [Header("UI References")]
    public GameObject panel; 
    public Transform container;     
    public GameObject rowPrefab;    
    private List<GameObject> spawnedRows = new List<GameObject>();

    void Start()
    {
        // Subscribe to changes if the manager exists
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.LeaderboardData.OnListChanged += OnLeaderboardChanged;
        }
        
        // Hide by default
        if (panel != null) panel.SetActive(false);
    }

    private void OnDestroy()
    {
        if (GameStateManager.Instance != null)
        {
            try 
            {
                GameStateManager.Instance.LeaderboardData.OnListChanged -= OnLeaderboardChanged;
            }
            catch (System.ObjectDisposedException) 
            {
                // The list is already dead. We don't need to do anything.
            }
            catch (System.Exception)
            {
                // Catch any other weird cleanup errors
            }
        }
    }
    // -------------------------

    void Update()
    {
        // Toggle Panel with TAB
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            RefreshUI(); // Update data right before showing
            if (panel != null) panel.SetActive(true);
        }
        if (Input.GetKeyUp(KeyCode.Tab))
        {
            if (panel != null) panel.SetActive(false);
        }
    }

    private void OnLeaderboardChanged(NetworkListEvent<PlayerNetworkState> changeEvent)
    {
        // Only refresh if the panel is actually visible to save performance
        if (panel.activeSelf) RefreshUI();
    }

    private void RefreshUI()
    {
        if (GameStateManager.Instance == null) return;
        if (NetworkManager.Singleton == null) return;
        if (!NetworkManager.Singleton.IsListening) return;

        try
        {
            var sortedList = new List<PlayerNetworkState>();
            
            foreach (var p in GameStateManager.Instance.LeaderboardData)
            {
                sortedList.Add(p);
            }
            
            // Sort: High score at top
            sortedList.Sort((a, b) => b.Score.CompareTo(a.Score));

            while (spawnedRows.Count < sortedList.Count)
            {
                spawnedRows.Add(Instantiate(rowPrefab, container));
            }
            while (spawnedRows.Count > sortedList.Count)
            {
                Destroy(spawnedRows[spawnedRows.Count - 1]);
                spawnedRows.RemoveAt(spawnedRows.Count - 1);
            }
            
            for (int i = 0; i < sortedList.Count; i++)
            {
                var playerData = sortedList[i];
                GameObject row = spawnedRows[i];
                TMP_Text textComp = row.GetComponent<TMP_Text>();

                // VISUAL SORT: Reorder in Hierarchy
                row.transform.SetSiblingIndex(i);

                // TEXT
                string teamColor = (playerData.Team == PlayerTeam.Hunter) ? "red" : "green";
                textComp.text = $"<color={teamColor}>#{i + 1} {playerData.PlayerName}</color> : {playerData.Score} pts";

                // HIGHLIGHT LOCAL PLAYER
                if (playerData.ClientId == NetworkManager.Singleton.LocalClientId)
                {
                    textComp.color = Color.yellow; 
                    textComp.fontStyle = FontStyles.Bold;
                    textComp.text = "> " + textComp.text;
                }
                else
                {
                    textComp.color = Color.white;
                    textComp.fontStyle = FontStyles.Normal;
                }
            }
        }
        catch (System.ObjectDisposedException)
        {
            // If the list was deallocated mid-frame, just stop updating.
            return;
        }
    }
}