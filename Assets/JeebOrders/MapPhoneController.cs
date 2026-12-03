
using UnityEngine;
using TMPro;

public class MapPhoneController : MonoBehaviour
{
    [Header("UI Settings")]
    public GameObject MapPhone;
    public TMP_Text OrderText;

    private bool gameStarted = false;
    private CustomerOrder currentOrder;

    private void OnEnable()
    {
        GameManager.OnGameStarted += HandleGameStarted;
        CustomerOrder.OnCurrentCustomerChanged += HandleCustomerChanged;

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState.Value == GameState.Playing)
        {
            gameStarted = true;
        }

        if (CustomerOrder.Current != null)
        {
            HandleCustomerChanged(CustomerOrder.Current);
        }
    }

    private void OnDisable()
    {
        GameManager.OnGameStarted -= HandleGameStarted;
        CustomerOrder.OnCurrentCustomerChanged -= HandleCustomerChanged;

        if (currentOrder != null)
        {
            currentOrder.OnOrderUpdated -= RefreshOrderText;
        }
    }

    private void Start()
    {
        MapPhone.SetActive(false);
        RefreshOrderText();
    }

    private void HandleGameStarted()
    {
        gameStarted = true;
    }

    private void HandleCustomerChanged(CustomerOrder newCustomer)
    {
        if (currentOrder != null)
        {
            currentOrder.OnOrderUpdated -= RefreshOrderText;
        }

        currentOrder = newCustomer;

        if (currentOrder != null)
        {
            currentOrder.OnOrderUpdated += RefreshOrderText;
        }

        RefreshOrderText();
    }

    private void RefreshOrderText()
    {
        if (OrderText == null)
            return;

        if (currentOrder == null)
        {
            OrderText.text = "Waiting for customer...";
            return;
        }

        string order = "";

        order += currentOrder.CustomerLocation.Value.ToString() + "\n\n";

        order += "plea give:\n";

        if (currentOrder.RequestedItems.Count == 0)
        {
            order += "Waiting for order...";
        }
        else
        {
            for (int i = 0; i < currentOrder.RequestedItems.Count; i++)
            {
                FoodType food =
                    (FoodType)currentOrder.RequestedItems[i];

                order += "- " + food.ToString() + "\n";
            }
        }

        OrderText.text = order;
    }

    private void Update()
    {
        if (!gameStarted)
            return;

        MapPhone.SetActive(Input.GetKey(KeyCode.Tab));
    }
}
