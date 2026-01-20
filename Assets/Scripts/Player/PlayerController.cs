using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cinemachine;
using TMPro;
using System.Collections; // Required for Coroutines

public class PlayerController : NetworkBehaviour
{
    [Header("Settings")]
    public float moveSpeed = 5f;

    [Header("References")]
    public Rigidbody2D rb;
    public Animator animator;
    public SpriteRenderer spriteRenderer;

    [Header("Skins")]
    public RuntimeAnimatorController[] characterSkins;

    private NetworkVariable<int> skinIndex = new NetworkVariable<int>(
        0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    [Header("Game Roles")]
    public NetworkVariable<PlayerTeam> currentTeam = new NetworkVariable<PlayerTeam>(
        PlayerTeam.Spy, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server
    );

    // Cooldown to prevent spam-clicking
    private float attackCooldown = 0f;

    [Header("Hunter Penalty")]
    public TMP_Text livesText; // Will be found automatically
    public int maxLives = 3;
    public float stunDuration = 15f;
    
    // Track stats
    private NetworkVariable<int> currentLives = new NetworkVariable<int>(3);
    private bool isStunned = false;

    private Vector2 moveInput;
    private bool cameraFound = false;

    public override void OnNetworkSpawn()
    {
        string currentScene = SceneManager.GetActiveScene().name;
        bool isLobby = (currentScene == "LobbyStaging" || currentScene == "NetBootstrap");
        
        ToggleVisuals(!isLobby);

        skinIndex.OnValueChanged += OnSkinChanged;
        
        if (IsServer)
        {
            skinIndex.Value = Random.Range(0, characterSkins.Length);
            NetworkManager.SceneManager.OnSceneEvent += OnSceneEventServer;
        }
        else
        {
            ApplySkin(skinIndex.Value);
        }

        currentTeam.OnValueChanged += OnTeamChanged;
        currentLives.OnValueChanged += OnLivesChanged;

        if (IsServer)
        {
            // Host = Hunter, Client = Spy
            if (IsOwner)
            {
                currentTeam.Value = PlayerTeam.Hunter;
                currentLives.Value = maxLives;
            }
            else
            {
                currentTeam.Value = PlayerTeam.Spy;
            }
        }

        if (IsOwner)
        {
            // A. Link the UI Text
            GameObject uiObj = GameObject.Find("HunterLivesUI");
            if (uiObj != null)
            {
                livesText = uiObj.GetComponent<TMP_Text>();
                UpdateLivesUI(currentLives.Value);
            }

            // B. Link the Camera
            var cam = FindObjectOfType<Cinemachine.CinemachineVirtualCamera>();
            if (cam != null) cam.Follow = transform;

            StartCoroutine(SyncNameRoutine());
        }
    }

    private System.Collections.IEnumerator SyncNameRoutine()
    {
        // 1. Get the name
        string myName = PlayerPrefs.GetString("PlayerName", "Agent " + OwnerClientId);
        
        while (GameStateManager.Instance == null)
        {
            yield return null;
        }

        yield return new WaitForSeconds(0.5f);

        Debug.Log($"[NameSync] Sending Name '{myName}' for ID {OwnerClientId}");

        for (int i = 0; i < 5; i++)
        {
            if (IsServer)
            {
                GameStateManager.Instance.UpdateName(OwnerClientId, myName);
            }
            else
            {
                SubmitNameServerRpc(myName);
            }
            
            yield return new WaitForSeconds(1.0f);
        }
    }

    [ServerRpc]
    private void SubmitNameServerRpc(string name)
    {
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.UpdateName(OwnerClientId, name);
        }
    }

    // --- UI UPDATES ---
    private void OnLivesChanged(int oldLives, int newLives)
    {
        if (IsOwner)
        {
            UpdateLivesUI(newLives);
        }
    }

    private void UpdateLivesUI(int lives)
    {
        if (livesText == null) return;

        if (currentTeam.Value == PlayerTeam.Hunter)
        {
            livesText.text = $"Lives: {lives}";
        }
        else
        {
            livesText.text = ""; 
        }
    }

    // --- MOVEMENT & INPUT ---
    void Update()
    {
        if (!IsOwner) return;

        // STUN CHECK
        if (isStunned)
        {
            moveInput = Vector2.zero;
            return; 
        }

        // HUNTER INPUT
        if (currentTeam.Value == PlayerTeam.Hunter)
        {
            HandleHunterInput();
        }

        // CAMERA LOGIC
        if (!cameraFound && SceneManager.GetActiveScene().name == "GameScene")
        {
            var vCam = FindObjectOfType<CinemachineVirtualCamera>();
            if (vCam != null)
            {
                vCam.Follow = transform;
                cameraFound = true;
            }
        }

        // MOVEMENT LOGIC
        float mx = Input.GetAxisRaw("Horizontal");
        float my = Input.GetAxisRaw("Vertical");

        if (Mathf.Abs(mx) > Mathf.Abs(my)) my = 0;
        else mx = 0;

        moveInput = new Vector2(mx, my).normalized;

        animator.SetFloat("Horizontal", moveInput.x);
        animator.SetFloat("Vertical", moveInput.y);

        if (moveInput.magnitude > 0.01f)
        {
            animator.SetFloat("LastHorizontal", moveInput.x);
            animator.SetFloat("LastVertical", moveInput.y);
        }
    }

    void FixedUpdate()
    {
        if (!IsOwner) return;
        rb.velocity = moveInput * moveSpeed;
    }

    // --- HUNTER MECHANICS ---
    private void HandleHunterInput()
    {
        if (attackCooldown > 0)
        {
            attackCooldown -= Time.deltaTime;
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            
            Debug.DrawLine(transform.position, mousePos, Color.red, 1.0f);

            // Cast the ray
            RaycastHit2D hit = Physics2D.Raycast(mousePos, Vector2.zero);

            if (hit.collider != null)
            {
                // DEBUG LOG
                Debug.Log($"[Hunter Click] Hit Object: {hit.collider.name}");

                // Check for NetworkObject
                if (hit.collider.TryGetComponent<NetworkObject>(out var targetNetObj))
                {
                    Debug.Log($"[Hunter Click] Object has NetworkID: {targetNetObj.NetworkObjectId}.");

                    if (targetNetObj.NetworkObjectId == NetworkObjectId) 
                    {
                         Debug.Log("[Hunter Click] Ignored: Clicked self.");
                         return;
                    }
                    // -------------------

                    // Send to Server
                    Debug.Log("Sending Catch RPC...");
                    CatchTargetServerRpc(targetNetObj.NetworkObjectId);
                    attackCooldown = 1.0f; 
                }
                else
                {
                    Debug.LogWarning("[Hunter Click] FAIL: Object does not have a 'NetworkObject' component!");
                }
            }
            else
            {
                Debug.Log("[Hunter Click] Missed everything.");
            }
        }
    }

    [ServerRpc]
    private void CatchTargetServerRpc(ulong targetId)
    {
        if (NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(targetId, out var targetObj))
        {
            // 1. IS IT A PLAYER?
            var targetPlayer = targetObj.GetComponent<PlayerController>();
            if (targetPlayer != null)
            {
                if (targetPlayer.currentTeam.Value == PlayerTeam.Spy)
                {
                    targetPlayer.currentTeam.Value = PlayerTeam.Hunter;
                    ShowNotificationClientRpc("A Spy was caught!");

                    if (GameStateManager.Instance != null) 
                    {
                        GameStateManager.Instance.AddScore(OwnerClientId, 100);
                        GameStateManager.Instance.UpdateTeam(targetPlayer.OwnerClientId, PlayerTeam.Hunter);
                    }
                    
                    // SAFETY CHECK: Victory
                    if (VictoryManager.Instance != null)
                    {
                        VictoryManager.Instance.CheckHuntersWin();
                    }
                }
                return; 
            }

            // 2. IS IT A BOT?
            var targetBot = targetObj.GetComponent<BotAI>();
            if (targetBot != null)
            {
                // Kill the bot
                targetObj.Despawn(); 
                
                // Penalty Logic
                currentLives.Value--;
                
                if (currentLives.Value <= 0)
                {
                    ApplyStunClientRpc();
                    currentLives.Value = maxLives; 
                }
                else
                {
                    ShowNotificationClientRpc($"Wrong Target! {currentLives.Value} lives left.");
                }
            }
        }
    }

    
    // --- VISUAL FEEDBACK (RPCs) ---

    [ClientRpc]
    private void ApplyStunClientRpc()
    {
        if (IsOwner) StartCoroutine(StunRoutine());
    }

    private IEnumerator StunRoutine()
    {
        isStunned = true;
        
        if (TaskManager.Instance != null && TaskManager.Instance.hunterAlertText != null)
        {
            TaskManager.Instance.hunterAlertText.text = "PENALTY: FROZEN FOR 15s";
            TaskManager.Instance.hunterAlertText.color = Color.red;
        }

        yield return new WaitForSeconds(stunDuration);

        isStunned = false;
        
        if (TaskManager.Instance != null && TaskManager.Instance.hunterAlertText != null)
        {
            TaskManager.Instance.hunterAlertText.text = "";
        }
    }

    [ClientRpc]
    private void ShowNotificationClientRpc(string msg)
    {
        if (IsOwner)
        {
            StartCoroutine(ShowBriefAlert(msg));
        }
    }

    private IEnumerator ShowBriefAlert(string message)
    {
        if (TaskManager.Instance != null && TaskManager.Instance.hunterAlertText != null)
        {
            TaskManager.Instance.hunterAlertText.text = message;
            TaskManager.Instance.hunterAlertText.color = Color.yellow; 
            yield return new WaitForSeconds(2f);
            TaskManager.Instance.hunterAlertText.text = "";
        }
    }

    // --- UTILITIES ---

    private void OnTeamChanged(PlayerTeam oldTeam, PlayerTeam newTeam)
    {
        if (IsOwner)
        {
            string roleName = (newTeam == PlayerTeam.Hunter) ? "HUNTER" : "SPY";
            Color roleColor = (newTeam == PlayerTeam.Hunter) ? Color.red : Color.green;
            FindObjectOfType<RoleDisplay>()?.ShowRole(roleName, roleColor);
            
            // Refresh UI visibility based on new role
            UpdateLivesUI(currentLives.Value);
        }
    }

    private void OnSceneEventServer(SceneEvent sceneEvent)
    {
        if (sceneEvent.SceneEventType != SceneEventType.LoadComplete) return;
        if (sceneEvent.ClientId != OwnerClientId) return;
        if (sceneEvent.SceneName == "GameScene")
        {
            Vector3 spawnPos = SpawnPoint.GetUniqueSpawnPos();
            if (IsOwner) transform.position = spawnPos;
            else TeleportClientRpc(spawnPos);

            ToggleVisualsClientRpc(true);
        }
    }

    [ClientRpc]
    private void TeleportClientRpc(Vector3 newPos)
    {
        if (IsOwner) transform.position = newPos;
    }

    [ClientRpc]
    private void ToggleVisualsClientRpc(bool isOn)
    {
        ToggleVisuals(isOn);
    }

    private void ToggleVisuals(bool isOn)
    {
        if (spriteRenderer != null) spriteRenderer.enabled = isOn;
        var canvas = GetComponentInChildren<Canvas>();
        if (canvas != null) canvas.enabled = isOn;
    }

    private void OnSkinChanged(int oldIndex, int newIndex)
    {
        ApplySkin(newIndex);
    }


    private void ApplySkin(int index)
    {
        if (characterSkins.Length > 0 && index >= 0 && index < characterSkins.Length)
        {
            animator.runtimeAnimatorController = characterSkins[index];
        }
    }
    
    public override void OnNetworkDespawn()
    {
        skinIndex.OnValueChanged -= OnSkinChanged;
        currentTeam.OnValueChanged -= OnTeamChanged;
        currentLives.OnValueChanged -= OnLivesChanged; // Clean up!

        if (IsServer && NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.SceneManager.OnSceneEvent -= OnSceneEventServer;
        }
    }
}

public enum PlayerTeam
{
    Spy,
    Hunter
}