using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;
using TMPro;

public class DumpsterSpawner : NetworkBehaviour
{
    [Header("Food Prefabs")]
    [SerializeField] private NetworkObject[] foodPrefabs;

    [Header("Spawn Point")]
    [SerializeField] private Transform foodSpawnPoint;

    [Header("Spawning Settings")]
    [SerializeField] private float spawnInterval = 1f;
    [SerializeField] private float interactionDistance = 3f;

    [Header("Food Launch Settings")]
    [SerializeField] private float launchForce = 5f;
    [SerializeField] private float upwardForce = 3f;
    [SerializeField] private float randomSpread = 1.5f;
    [SerializeField] private float randomTorque = 3f;

    private NetworkObject localPlayer;
    private bool playerInside = false;

    private float spawnTimer = 0f;

    private DirectionalSpriteAnimator localAnimator;

    [Header("Interaction UI")]
[SerializeField] private TextMeshProUGUI interactionPrompt;

    //Server-side cooldown for each player FUCK you jeeb
    private Dictionary<ulong, float> playerCooldowns =
        new Dictionary<ulong, float>();

    private void Update()
{
    if (!IsClient || !playerInside || localPlayer == null)
        return;

    if (!localPlayer.IsOwner)
        return;

        // Update the digging animation while F is held
if (localAnimator != null)
{
    localAnimator.SetDigging(Input.GetKey(KeyCode.F));
}

    if (Input.GetKeyDown(KeyCode.E))
    {
        Debug.Log("E KEY DETECTED!");
    }

    if (Input.GetKeyDown(KeyCode.F))
{
    Debug.Log("F KEY DETECTED!");
}

if (Input.GetKey(KeyCode.F))
{
    spawnTimer += Time.deltaTime;

    if (spawnTimer >= spawnInterval)
    {
        spawnTimer = 0f;
        RequestFoodSpawnRpc();
    }
}
else
{
    spawnTimer = 0f;
}
}

    private void OnTriggerEnter(Collider other)
{
    NetworkObject player =
        other.GetComponentInParent<NetworkObject>();

    if (player != null && player.IsOwner)
    {
        localPlayer = player;
        playerInside = true;
        spawnTimer = 0f;

        localAnimator =
            player.GetComponentInChildren<DirectionalSpriteAnimator>();

        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(true);
            interactionPrompt.text = "HOLD F TO SEARCH";
        }

        Debug.Log("HOLD F to search the dumpster!");
    }
}

    private void OnTriggerExit(Collider other)
{
    NetworkObject player =
        other.GetComponentInParent<NetworkObject>();

    if (player != null && player == localPlayer)
    {
        // Stop digging when leaving the dumpster.
if (localAnimator != null)
{
    localAnimator.SetDigging(false);
}

playerInside = false;
localPlayer = null;
localAnimator = null;
spawnTimer = 0f;

        if (interactionPrompt != null)
        {
            interactionPrompt.gameObject.SetActive(false);
        }

        Debug.Log("You left the dumpster.");
    }
}

    //Client sends a request to the server
   [Rpc(SendTo.Server, RequireOwnership = false)]
private void RequestFoodSpawnRpc(RpcParams rpcParams = default)
{
    Debug.Log("SERVER: RPC RECEIVED!");

    ulong senderId = rpcParams.Receive.SenderClientId;

    Debug.Log("SERVER: Request from Client ID: " + senderId);

    if (!IsServer)
    {
        Debug.Log("ERROR: This instance is not the server!");
        return;
    }

    Debug.Log("SERVER: Checking food prefabs...");

    if (foodPrefabs == null || foodPrefabs.Length == 0)
    {
        Debug.LogError("ERROR: Food Prefabs array is empty!");
        return;
    }

    Debug.Log("SERVER: Food prefab count: " + foodPrefabs.Length);

    if (foodSpawnPoint == null)
    {
        Debug.LogError("ERROR: Food Spawn Point is missing!");
        return;
    }

    Debug.Log("SERVER: Food Spawn Point assigned!");

    SpawnRandomFood();
}

    //ONLY RUNS ON THE SERVER!!
    private void SpawnRandomFood()
    {
        int randomIndex = Random.Range(0, foodPrefabs.Length);

        NetworkObject selectedFood = foodPrefabs[randomIndex];

        if (selectedFood == null)
            return;

        GameObject food = Instantiate(
            selectedFood.gameObject,
            foodSpawnPoint.position,
            foodSpawnPoint.rotation
        );

        NetworkObject networkFood =
            food.GetComponent<NetworkObject>();

        if (networkFood == null)
        {
            Destroy(food);
            return;
        }

        //Synchronize the food across all connected players
        networkFood.Spawn();

        Rigidbody rb = food.GetComponent<Rigidbody>();

        if (rb != null)
        {
            Vector3 forceDirection =
                foodSpawnPoint.forward * launchForce +
                Vector3.up * upwardForce +
                Random.insideUnitSphere * randomSpread;

            rb.AddForce(
                forceDirection,
                ForceMode.Impulse
            );

            rb.AddTorque(
                Random.insideUnitSphere * randomTorque,
                ForceMode.Impulse
            );
        }
    }
}
