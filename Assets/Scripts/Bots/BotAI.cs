using Unity.Netcode;
using Unity.Netcode.Components; // Needed for NetworkAnimator
using UnityEngine;

public class BotAI : NetworkBehaviour
{
    [Header("Settings")]
    public float moveSpeed = 3f; // Slightly slower/faster than players? Or same?
    public float changeDirectionInterval = 2f;
    public float idleChance = 0.3f; // 30% chance to stop and wait

    [Header("References")]
    public Rigidbody2D rb;
    public Animator animator;
    public SpriteRenderer spriteRenderer;
    public NetworkAnimator netAnimator; // Add this reference

    [Header("Skins")]
    public RuntimeAnimatorController[] characterSkins; // Drag the exact same skins here

    // State
    private Vector2 currentDir;
    private float timer;
    private NetworkVariable<int> skinIndex = new NetworkVariable<int>();

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            // 1. Pick a Random Skin
            skinIndex.Value = Random.Range(0, characterSkins.Length);
            
            // 2. Initial Move
            PickNewDirection();
        }

        // 3. Apply Skin (Everyone does this)
        skinIndex.OnValueChanged += OnSkinChanged;
        ApplySkin(skinIndex.Value);
    }

    private void Update()
    {
        // AI Logic runs ONLY on Server
        if (!IsServer) return;

        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            PickNewDirection();
            timer = Random.Range(1f, changeDirectionInterval);
        }

        // Update Animator Parameters (Server Side)
        // NetworkAnimator will automatically sync these trigger/float changes if configured
        animator.SetFloat("Horizontal", currentDir.x);
        animator.SetFloat("Vertical", currentDir.y);
        

        if (currentDir.magnitude > 0.1f)
        {
            animator.SetFloat("LastHorizontal", currentDir.x);
            animator.SetFloat("LastVertical", currentDir.y);
             
        }
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;
        rb.velocity = currentDir * moveSpeed;
    }

    private void PickNewDirection()
    {
        // Chance to just stand still
        if (Random.value < idleChance)
        {
            currentDir = Vector2.zero;
            return;
        }

        // Pick one of 4 cardinal directions
        int r = Random.Range(0, 4);
        switch (r)
        {
            case 0: currentDir = Vector2.up; break;
            case 1: currentDir = Vector2.down; break;
            case 2: currentDir = Vector2.left; break;
            case 3: currentDir = Vector2.right; break;
        }
    }
    
    // --- Collision Avoidance ---
    // If the bot hits a wall, immediately turn around
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!IsServer) return;
        
        // Pick a new direction immediately
        PickNewDirection();
        timer = Random.Range(1f, changeDirectionInterval); // Reset timer
    }

    private void OnSkinChanged(int oldVal, int newVal)
    {
        ApplySkin(newVal);
    }

    private void ApplySkin(int index)
    {
        // SAFETY CHECK: Prevents network crash if skins are missing
        if (characterSkins == null || characterSkins.Length == 0)
        {
            Debug.LogError($"[BotAI] CRITICAL: No skins assigned on Bot Prefab for object {gameObject.name}");
            return;
        }

        if (index >= 0 && index < characterSkins.Length)
        {
            if (animator != null)
            {
                animator.runtimeAnimatorController = characterSkins[index];
            }
            else
            {
                 Debug.LogWarning("[BotAI] Animator missing on Bot Prefab.");
            }
        }
    }
    
    public override void OnNetworkDespawn()
    {
        skinIndex.OnValueChanged -= OnSkinChanged;
    }
}