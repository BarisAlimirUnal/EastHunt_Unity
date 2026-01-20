using Unity.Netcode;
using UnityEngine;
using TMPro;
using System.Collections;

public class RoleDisplay : NetworkBehaviour
{
    [Header("UI References")]
    public TMP_Text roleText;

    [Header("Settings")]
    public float displayDuration = 3.0f;

    public override void OnNetworkSpawn()
    {
        // 1. Decide Role based on connection status
        // (Later, when you implement Identity Shift, you can call ShowRole again)
        if (IsServer)
        {
            ShowRole("HUNTER", Color.red);
        }
        else
        {
            ShowRole("SPY", Color.green);
        }
    }

    public void ShowRole(string roleName, Color color)
    {
        if (roleText != null)
        {
            roleText.text = $"YOU ARE THE\n{roleName}";
            roleText.color = color;
            roleText.gameObject.SetActive(true);

            // Start timer to hide it
            StartCoroutine(HideTextRoutine());
        }
    }

    private IEnumerator HideTextRoutine()
    {
        yield return new WaitForSeconds(displayDuration);
        
        if (roleText != null)
        {
            roleText.gameObject.SetActive(false);
        }
    }
}