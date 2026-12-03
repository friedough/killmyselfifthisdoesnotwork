
using Unity.Netcode;
using UnityEngine;

public class NPCSpawner : MonoBehaviour
{
    [Header("NPC")]
    [SerializeField] private GameObject npcPrefab;

    [Header("Route")]
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private Transform endPoint;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnInterval = 5f;
    [SerializeField] private int maxNPCs = 5;

    private float spawnTimer;

    private void Update()
    {
        // Only the server can spawn NPCs.
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsListening ||
            !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        spawnTimer += Time.deltaTime;

        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnNPC();
        }
    }

    private void SpawnNPC()
    {
        if (npcPrefab == null || startPoint == null ||
            endPoint == null)
            return;

        int currentNPCs =
            FindObjectsByType<NPCWaypointMovement>(
                FindObjectsSortMode.None).Length;

        if (currentNPCs >= maxNPCs)
            return;

        GameObject npc = Instantiate(
            npcPrefab,
            startPoint.position,
            startPoint.rotation
        );

        NPCWaypointMovement movement =
            npc.GetComponent<NPCWaypointMovement>();

        if (movement == null)
        {
            Debug.LogError("NPC prefab is missing NPCWaypointMovement!");
            Destroy(npc);
            return;
        }

        // Give the NPC its route before networking it.
        movement.SetRoute(waypoints, endPoint);

        // Spawn across the network.
        NetworkObject networkObject =
            npc.GetComponent<NetworkObject>();

        networkObject.Spawn();

        Debug.Log("NPC spawned successfully!");
    }
}
