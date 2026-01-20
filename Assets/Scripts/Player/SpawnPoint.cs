using UnityEngine;
using System.Collections.Generic;

public class SpawnPoint : MonoBehaviour
{
    // Static list to track all active spawn points in the scene
    public static List<SpawnPoint> AvailableSpawns = new List<SpawnPoint>();

    private void OnEnable()
    {
        AvailableSpawns.Add(this);
    }

    private void OnDisable()
    {
        AvailableSpawns.Remove(this);
    }

    // --- CHANGED METHOD BELOW ---
    // Helper to get a UNIQUE position (and remove it so no one else takes it)
    public static Vector3 GetUniqueSpawnPos()
    {
        if (AvailableSpawns.Count == 0) 
        {
            Debug.LogWarning("No spawn points left! Defaulting to zero.");
            return Vector3.zero;
        }
        
        // 1. Pick a random index
        int index = Random.Range(0, AvailableSpawns.Count);
        
        // 2. Save the position
        Vector3 chosenPos = AvailableSpawns[index].transform.position;

        // 3. REMOVE it from the list immediately
        // This ensures the next player cannot possibly pick this index
        AvailableSpawns.RemoveAt(index);

        return chosenPos;
    }

    // Draw a gizmo so we can see them in the Editor
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
    }
}