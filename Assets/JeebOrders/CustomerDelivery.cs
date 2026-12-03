using UnityEngine;
using Unity.Netcode;

public class CustomerDelivery : NetworkBehaviour
{
    [Header("Delivery Settings")]
    public float deliveryDistance = 3.5f;

    private CustomerOrder customerOrder;
    private bool orderCompleted = false;

    private void Awake()
    {
        customerOrder = GetComponent<CustomerOrder>();
    }

    private void Update()
    {
        if (!IsServer || orderCompleted || customerOrder == null)
            return;

        if (NetworkManager.Singleton == null)
            return;

        foreach (NetworkObject networkObject in
                 NetworkManager.Singleton.SpawnManager.SpawnedObjects.Values)
        {
            PickupItem pickup = networkObject.GetComponent<PickupItem>();

            if (pickup == null || pickup.HeldBy.Value == ulong.MaxValue)
                continue;

            FoodItem food = networkObject.GetComponent<FoodItem>();

            if (food == null)
                continue;

            // Check whether the carried food is close enough.
            if (Vector3.Distance(transform.position, networkObject.transform.position)
                > deliveryDistance)
                continue;

            // Check whether the customer requested this food.
            int foodIndex = (int)food.foodType;
            int requestedIndex =
                customerOrder.RequestedItems.IndexOf(foodIndex);

            if (requestedIndex == -1)
                continue;

            FoodType deliveredFood = food.foodType;

            // Remove the food from the order.
            customerOrder.RequestedItems.RemoveAt(requestedIndex);

            // Despawn the delivered food.
            networkObject.Despawn(true);

            Debug.Log("Correct food delivered: " + deliveredFood);

            // Check whether the order is complete.
            if (customerOrder.RequestedItems.Count == 0)
            {
                CompleteOrder();
            }

            return;
        }
    }

    private void CompleteOrder()
    {
        if (orderCompleted)
            return;

        orderCompleted = true;

        Debug.Log("Customer order completed!");

        JeebSpawnManager spawnManager =
            Object.FindFirstObjectByType<JeebSpawnManager>();

        if (spawnManager != null)
        {
            spawnManager.SpawnNextCustomer();
        }
    }
}