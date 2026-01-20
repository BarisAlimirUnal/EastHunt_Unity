using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using TMPro; // Needed for TextMeshPro

public class TaskManager : NetworkBehaviour
{
    public static TaskManager Instance;

    [Header("Settings")]
    public float hunterNotificationDelay = 4.0f;

    [Header("UI References")]
    public Transform taskListContainer; // The vertical layout group
    public GameObject taskTextPrefab;   // A prefab with just a TMP_Text component
    public TMP_Text hunterAlertText;    // Large text in middle of screen for Hunter

    // Internal Dictionary to keep track of UI entries
    private Dictionary<string, TMP_Text> taskUiEntries = new Dictionary<string, TMP_Text>();
    private int totalTasks = 0;
    private int completedTasks = 0;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        // 1. Find all TaskPoints in the scene to build the UI list
        TaskPoint[] allTasks = FindObjectsOfType<TaskPoint>();
        totalTasks = allTasks.Length;

        foreach (var task in allTasks)
        {
            CreateTaskUI(task);
        }
        
        if (hunterAlertText != null) hunterAlertText.text = "";
    }

    private void CreateTaskUI(TaskPoint task)
    {
        // Instantiate text item in the list
        GameObject newTextObj = Instantiate(taskTextPrefab, taskListContainer);
        TMP_Text uiText = newTextObj.GetComponent<TMP_Text>();
        
        uiText.text = "- " + task.taskName;
        uiText.color = Color.white;

        // Store it so we can change it to green later
        taskUiEntries[task.taskName] = uiText;

        // Subscribe to this task's completion event (for immediate UI update)
        task.isCompleted.OnValueChanged += (oldVal, newVal) => {
            if (newVal) UpdateTaskUI(task.taskName);
        };
    }

    private void UpdateTaskUI(string taskName)
    {
        if (taskUiEntries.ContainsKey(taskName))
        {
            taskUiEntries[taskName].color = Color.green; // Turn Green
            taskUiEntries[taskName].text = "- " + taskName + " (DONE)";
        }
        
        completedTasks++;
        CheckWinCondition();
    }

    private void CheckWinCondition()
    {
        // Only the Server decides if the game is over
        if (!IsServer) return;

        if (completedTasks >= totalTasks)
        {
            // Call the Victory Manager
            if (VictoryManager.Instance != null)
            {
                VictoryManager.Instance.TriggerSpiesWin();
            }
        }
    }

    // --- HUNTER NOTIFICATION LOGIC ---

    // Called by TaskPoint.cs on the Server
    public void OnTaskFinishedServer(string taskName)
    {
        if (!IsServer) return;

        // Start the delayed notification
        StartCoroutine(NotifyHunterRoutine(taskName));
    }

    private IEnumerator NotifyHunterRoutine(string taskName)
    {
        // Wait for 4-5 seconds
        yield return new WaitForSeconds(hunterNotificationDelay);

        // Tell all clients (or just Hunter) to show the alert
        ShowHunterAlertClientRpc(taskName);
    }

    [ClientRpc]
    private void ShowHunterAlertClientRpc(string taskName)
    {
        // 1. Get the local player
        var localPlayer = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject()?.GetComponent<PlayerController>();

        // 2. Only show alert if I am a Hunter
        if (localPlayer != null && localPlayer.currentTeam.Value == PlayerTeam.Hunter)
        {
            StartCoroutine(ShowAlertText($"ALERT: {taskName} was sabotaged!"));
        }
    }

    private IEnumerator ShowAlertText(string message)
    {
        if (hunterAlertText != null)
        {
            hunterAlertText.text = message;
            hunterAlertText.color = Color.red;
            yield return new WaitForSeconds(3f);
            hunterAlertText.text = "";
        }
    }
}