
using UnityEngine;
using Unity.Netcode;

public class JeebSpawnManager : MonoBehaviour
{
    [Header("NPC Settings")]
    public GameObject NPCPrefab;
    public Transform[] SpawnPoints;

    private NetworkObject currentNPC;
    private int lastSpawnIndex = -1;
    private bool gameStarted = false;

    private void OnEnable()
    {
        GameManager.OnGameStarted += HandleGameStarted;
    }

    private void OnDisable()
    {
        GameManager.OnGameStarted -= HandleGameStarted;
    }

    private void HandleGameStarted()
    {
        if (gameStarted)
            return;

        gameStarted = true;

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsServer)
        {
            SpawnNextCustomer();
        }
    }

    public void SpawnNextCustomer()
    {
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsServer)
            return;

        if (NPCPrefab == null || SpawnPoints == null ||
            SpawnPoints.Length == 0)
        {
            Debug.LogWarning("NPC prefab or spawn points are missing!");
            return;
        }

        if (currentNPC != null && currentNPC.IsSpawned)
        {
            currentNPC.Despawn();
            currentNPC = null;
        }

        int spawnIndex = Random.Range(0, SpawnPoints.Length);

        if (SpawnPoints.Length > 1)
        {
            while (spawnIndex == lastSpawnIndex)
            {
                spawnIndex = Random.Range(0, SpawnPoints.Length);
            }
        }

        lastSpawnIndex = spawnIndex;

        Transform spawnPoint = SpawnPoints[spawnIndex];

        GameObject npc = Instantiate(
            NPCPrefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        currentNPC = npc.GetComponent<NetworkObject>();

        if (currentNPC == null)
        {
            Debug.LogError("NPC prefab is missing a NetworkObject!");
            Destroy(npc);
            return;
        }

        currentNPC.Spawn();

        // Generate this customer's order.
        CustomerOrder customerOrder = npc.GetComponent<CustomerOrder>();

        if (customerOrder != null)
        {
            customerOrder.GenerateOrder(spawnPoint.name);
        }
        else
        {
            Debug.LogError("NPC prefab is missing CustomerOrder!");
        }

        Debug.Log("NPC spawned at: " + spawnPoint.name);
    }
}
