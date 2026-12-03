using UnityEngine;
using Unity.Netcode;

public class CarSpawnManager : MonoBehaviour
{
    public Transform[] spawnPoints;
    NetworkObject[] spawnedCars;

    void Awake()
    {
        spawnedCars = new NetworkObject[spawnPoints.Length];
    }

    public void SpawnCar(NetworkObject carPrefab, ulong ownerClientId)
    {
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnedCars[i] != null && spawnedCars[i].IsSpawned)
                continue;

            Transform point = spawnPoints[i];

            NetworkObject car = Instantiate(
                carPrefab, point.position, point.rotation
            );

            car.Spawn();
            spawnedCars[i] = car;

            Debug.Log("Car spawned at slot " + (i + 1));
            return;
        }

        Debug.LogWarning("No available car spawn points!");
    }
}
