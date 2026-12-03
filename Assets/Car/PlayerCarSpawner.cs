using Unity.Netcode;
using UnityEngine;

public class PlayerCarSpawner : NetworkBehaviour
{
    public NetworkObject carPrefab;

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        FindFirstObjectByType<CarSpawnManager>()
            .SpawnCar(carPrefab, OwnerClientId);
    }
}
