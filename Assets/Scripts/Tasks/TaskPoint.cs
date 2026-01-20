using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI; // Required for Image

public class TaskPoint : NetworkBehaviour
{
    [Header("Task Settings")]
    public string taskName = "Wiring";
    public float taskDuration = 3.0f;
    public float interactionRadius = 2.0f;

    [Header("UI References")]
    public GameObject progressBarUI; // The Slider or Panel
    public Image progressFill;       // The Image that fills up

    // Network State
    public NetworkVariable<bool> isCompleted = new NetworkVariable<bool>(false);

    // Local State
    
    private float currentProgress = 0f;

    public override void OnNetworkSpawn()
    {
        // Update visual state if joining late
        UpdateVisuals(isCompleted.Value);
        
        // Listen for completion updates
        isCompleted.OnValueChanged += OnTaskStateChanged;
    }

    private void OnTaskStateChanged(bool oldVal, bool newVal)
    {
        UpdateVisuals(newVal);
    }

    private void UpdateVisuals(bool completed)
    {
        if (completed)
        {
            // Hide the glowing circle or marker
            GetComponent<SpriteRenderer>().color = Color.gray; 
            if (progressBarUI != null) progressBarUI.SetActive(false);
        }
    }

    private void Update()
    {
        // 1. If done, stop.
        if (isCompleted.Value) return;

        // 2. Safety Check (Prevent NullRef on shutdown)
        if (NetworkManager.Singleton == null || NetworkManager.Singleton.SpawnManager == null) return;

        var localPlayerObj = NetworkManager.Singleton.SpawnManager.GetLocalPlayerObject();
        if (localPlayerObj == null) return;

        var localPlayer = localPlayerObj.GetComponent<PlayerController>();
        if (localPlayer == null) return;

        // 3. HUNTER CHECK: Hunters cannot do tasks
        if (localPlayer.currentTeam.Value == PlayerTeam.Hunter)
        {
            if (progressBarUI != null) progressBarUI.SetActive(false);
            return;
        }

        // 4. DISTANCE CHECK
        float dist = Vector2.Distance(transform.position, localPlayer.transform.position);

        if (dist <= interactionRadius)
        {
            // PLAYER IS CLOSE
            if (Input.GetKey(KeyCode.E))
            {
                // Show UI
                if (progressBarUI != null) progressBarUI.SetActive(true);

                // Add Progress
                currentProgress += Time.deltaTime;
                
                // Update Fill Amount
                if (progressFill != null)
                {
                    progressFill.fillAmount = currentProgress / taskDuration;
                }

                // Check Completion
                if (currentProgress >= taskDuration)
                {
                    CompleteTaskServerRpc();
                    currentProgress = 0; // Reset just in case
                }
            }
            else
            {
                // Player released E, reset progress
                currentProgress = 0;
                if (progressBarUI != null) progressBarUI.SetActive(false);
            }
        }
        else
        {
            // Player walked away
            currentProgress = 0;
            if (progressBarUI != null) progressBarUI.SetActive(false);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void CompleteTaskServerRpc(ServerRpcParams rpcParams = default)
    {
        if (!isCompleted.Value)
        {
            isCompleted.Value = true;
            Debug.Log($"[Task] {taskName} Completed!");

            // --- LEADERBOARD LOGIC ---
            if (GameStateManager.Instance != null)
            {
                ulong spyId = rpcParams.Receive.SenderClientId;
                GameStateManager.Instance.AddScore(spyId, 50); // 50 Points for Spy
            }
            // -------------------------

            // Notify TaskManager
            if (TaskManager.Instance != null)
            {
                TaskManager.Instance.OnTaskFinishedServer(taskName);
            }
        }
    }
    
    public override void OnNetworkDespawn()
    {
        isCompleted.OnValueChanged -= OnTaskStateChanged;
    }
}