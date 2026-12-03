
using UnityEngine;
using Unity.Netcode;
using TMPro;
using Unity.Cinemachine;
using System.Collections.Generic;

public class CarEnterExitSystem : NetworkBehaviour
{
    private const ulong NoDriver = ulong.MaxValue;

    private static CarEnterExitSystem activePromptCar;
    private static TextMeshProUGUI sharedPrompt;

    private static List<CarEnterExitSystem> nearbyCars =
        new List<CarEnterExitSystem>();

    [Header("Car References")]
    public Transform CarSeatPoint;
    public Transform CarCameraPoint;
    public Transform CarExitPoint;
    public Collider InteractionTrigger;

    private TextMeshProUGUI interactionPrompt;

    private NetworkVariable<ulong> DriverClientId =
        new NetworkVariable<ulong>(
            NoDriver,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private NetworkObject localPlayer;
    private HashSet<Collider> playerCollidersInside =
        new HashSet<Collider>();

    private Collider[] savedPlayerColliders;
    private bool[] colliderStates;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        activePromptCar = null;
        sharedPrompt = null;
        nearbyCars.Clear();
    }

    public override void OnNetworkSpawn()
    {
        if (sharedPrompt == null)
        {
            GameObject promptObject =
                GameObject.Find("CarInteractionPrompt");

            if (promptObject != null)
                sharedPrompt = promptObject.GetComponent<TextMeshProUGUI>();
        }

        interactionPrompt = sharedPrompt;

        if (nearbyCars.Count == 0 && interactionPrompt != null)
            interactionPrompt.gameObject.SetActive(false);
    }

    public override void OnNetworkDespawn()
    {
        nearbyCars.Remove(this);

        if (activePromptCar == this)
        {
            activePromptCar = nearbyCars.Count > 0
                ? nearbyCars[nearbyCars.Count - 1]
                : null;
        }

        if (activePromptCar == null && sharedPrompt != null)
            sharedPrompt.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (NetworkManager.Singleton == null)
            return;

        ulong clientId = NetworkManager.Singleton.LocalClientId;

        if (DriverClientId.Value == clientId &&
            Input.GetKeyDown(KeyCode.G))
        {
            RequestExitRpc();
        }

        if (activePromptCar != this)
            return;

        if (interactionPrompt == null)
            return;

        if (playerCollidersInside.Count == 0)
        {
            interactionPrompt.gameObject.SetActive(false);
            return;
        }

        bool available = DriverClientId.Value == NoDriver;
        bool isDriver = DriverClientId.Value == clientId;

        interactionPrompt.gameObject.SetActive(true);

        if (isDriver)
            interactionPrompt.text = "(G) EXIT";
        else if (available)
            interactionPrompt.text = "(F) ENTER";
        else
            interactionPrompt.text = "(OCCUPIED!)";

        if (available && Input.GetKeyDown(KeyCode.F))
            RequestEnterRpc();
    }

    private NetworkObject GetPlayer(Collider other)
    {
        NetworkObject player =
            other.GetComponentInParent<NetworkObject>();

        if (player == null || !player.gameObject.CompareTag("Player"))
            return null;

        return player;
    }

    private void OnTriggerEnter(Collider other)
    {
        NetworkObject player = GetPlayer(other);

        if (player == null || !player.IsOwner)
            return;

        if (localPlayer != player)
        {
            localPlayer = player;
            playerCollidersInside.Clear();
        }

        playerCollidersInside.Add(other);

        if (!nearbyCars.Contains(this))
            nearbyCars.Add(this);

        activePromptCar = this;
    }

    private void OnTriggerExit(Collider other)
    {
        NetworkObject player = GetPlayer(other);

        if (player == null || player != localPlayer)
            return;

        playerCollidersInside.Remove(other);

        if (playerCollidersInside.Count > 0)
            return;

        localPlayer = null;
        nearbyCars.Remove(this);

        if (activePromptCar == this)
        {
            activePromptCar = nearbyCars.Count > 0
                ? nearbyCars[nearbyCars.Count - 1]
                : null;
        }

        if (activePromptCar == null && sharedPrompt != null)
            sharedPrompt.gameObject.SetActive(false);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestEnterRpc(RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        if (DriverClientId.Value != NoDriver)
            return;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(
            clientId, out var client))
            return;

        NetworkObject playerObject = client.PlayerObject;

        if (playerObject == null)
            return;

        if (InteractionTrigger != null)
        {
            Collider[] playerCols =
                playerObject.GetComponentsInChildren<Collider>();

            bool inside = false;

            foreach (Collider col in playerCols)
            {
                if (InteractionTrigger.bounds.Intersects(col.bounds))
                {
                    inside = true;
                    break;
                }
            }

            if (!inside)
                return;
        }

        if (!playerObject.TrySetParent(NetworkObject))
            return;

        playerObject.transform.SetPositionAndRotation(
            CarSeatPoint.position,
            CarSeatPoint.rotation
        );

        DriverClientId.Value = clientId;
        NetworkObject.ChangeOwnership(clientId);

        GetComponent<CarController>().StartDriving();

        SetPlayerDrivingRpc(
            playerObject.NetworkObjectId,
            true,
            clientId,
            CarSeatPoint.position,
            CarSeatPoint.rotation
        );
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    private void RequestExitRpc(RpcParams rpcParams = default)
    {
        ulong clientId = rpcParams.Receive.SenderClientId;

        if (DriverClientId.Value != clientId)
            return;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(
            clientId, out var client))
            return;

        NetworkObject playerObject = client.PlayerObject;

        if (playerObject == null)
            return;

        playerObject.TryRemoveParent();

        Vector3 exitPosition = CarExitPoint != null
            ? CarExitPoint.position
            : transform.position + transform.right * 2.5f;

        playerObject.transform.SetPositionAndRotation(
            exitPosition,
            transform.rotation
        );

        GetComponent<CarController>().StopDriving();

        DriverClientId.Value = NoDriver;
        NetworkObject.RemoveOwnership();

        SetPlayerDrivingRpc(
            playerObject.NetworkObjectId,
            false,
            clientId,
            exitPosition,
            transform.rotation
        );
    }

    [Rpc(SendTo.Everyone)]
    private void SetPlayerDrivingRpc(
        ulong playerObjectId,
        bool driving,
        ulong driverClientId,
        Vector3 targetPosition,
        Quaternion targetRotation)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(
            playerObjectId, out NetworkObject playerObject))
            return;

        PlayerMovement movement =
            playerObject.GetComponent<PlayerMovement>();

        PlayerInteraction interaction =
            playerObject.GetComponent<PlayerInteraction>();

        if (driving)
        {
            savedPlayerColliders =
                playerObject.GetComponentsInChildren<Collider>(true);

            colliderStates = new bool[savedPlayerColliders.Length];

            for (int i = 0; i < savedPlayerColliders.Length; i++)
            {
                colliderStates[i] = savedPlayerColliders[i].enabled;
                savedPlayerColliders[i].enabled = false;
            }

            if (movement != null)
                movement.enabled = false;

            if (interaction != null)
                interaction.enabled = false;
        }
        else
        {
            if (savedPlayerColliders != null && colliderStates != null)
            {
                for (int i = 0; i < savedPlayerColliders.Length; i++)
                {
                    if (savedPlayerColliders[i] != null)
                        savedPlayerColliders[i].enabled = colliderStates[i];
                }
            }

            if (movement != null)
                movement.enabled = true;

            if (interaction != null)
                interaction.enabled = true;
        }

        if (NetworkManager.Singleton.LocalClientId != driverClientId)
            return;

        playerObject.transform.SetPositionAndRotation(
            targetPosition,
            targetRotation
        );

        CinemachineCamera playerVCam =
            playerObject.GetComponentInChildren<CinemachineCamera>(true);

        CinemachineCamera carVCam =
            CarCameraPoint != null
                ? CarCameraPoint.GetComponent<CinemachineCamera>()
                : null;

        if (driving)
        {
            if (playerVCam != null)
                playerVCam.enabled = false;

            if (carVCam != null)
                carVCam.enabled = true;
            else
                Debug.LogWarning("CarCameraPoint has no CinemachineCamera!");
        }
        else
        {
            if (carVCam != null)
                carVCam.enabled = false;

            if (playerVCam != null)
                playerVCam.enabled = true;
        }
    }
}
