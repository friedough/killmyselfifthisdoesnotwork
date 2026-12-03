
using System;
using UnityEngine;
using Unity.Netcode;
using Unity.Collections;

public class CustomerOrder : NetworkBehaviour
{
    public static CustomerOrder Current { get; private set; }

    public static event Action<CustomerOrder> OnCurrentCustomerChanged;

    public event Action OnOrderUpdated;

    public NetworkList<int> RequestedItems =
        new NetworkList<int>();

    public NetworkVariable<FixedString128Bytes> CustomerLocation =
        new NetworkVariable<FixedString128Bytes>();

    public override void OnNetworkSpawn()
    {
        Current = this;
        OnCurrentCustomerChanged?.Invoke(this);

        RequestedItems.OnListChanged += HandleOrderChanged;
        CustomerLocation.OnValueChanged += HandleLocationChanged;
    }

    public override void OnNetworkDespawn()
    {
        RequestedItems.OnListChanged -= HandleOrderChanged;
        CustomerLocation.OnValueChanged -= HandleLocationChanged;

        if (Current == this)
        {
            Current = null;
            OnCurrentCustomerChanged?.Invoke(null);
        }
    }

    private void HandleOrderChanged(NetworkListEvent<int> changeEvent)
    {
        OnOrderUpdated?.Invoke();
    }

    private void HandleLocationChanged(
        FixedString128Bytes previous,
        FixedString128Bytes current)
    {
        OnOrderUpdated?.Invoke();
    }

    public void GenerateOrder(string location)
    {
        if (!IsServer)
            return;

        CustomerLocation.Value = location;
        RequestedItems.Clear();

        FoodType[] foods =
        {
            FoodType.Berger,
            FoodType.Fry,
            FoodType.Piza
        };

        for (int i = 0; i < foods.Length; i++)
        {
            int randomIndex = UnityEngine.Random.Range(i, foods.Length);

            FoodType temp = foods[i];
            foods[i] = foods[randomIndex];
            foods[randomIndex] = temp;
        }

        int orderSize = UnityEngine.Random.Range(1, 4);

        for (int i = 0; i < orderSize; i++)
        {
            RequestedItems.Add((int)foods[i]);
        }
    }
}
