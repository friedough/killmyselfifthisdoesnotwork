
using UnityEngine;
using Unity.Netcode;

public class CarController : NetworkBehaviour
{
    public Rigidbody rigid;
    public WheelCollider wheel1, wheel2, wheel3, wheel4;
    public float driveSpeed, steerSpeed;

    float horizontalInput, verticalInput;

    private NetworkVariable<bool> isBeingDriven =
        new NetworkVariable<bool>();

    private NetworkVariable<float> syncedSteerAngle =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    void Update()
    {
        if (!IsOwner || !isBeingDriven.Value) return;

        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        if (IsServer)
        {
            horizontalInput = horizontal;
            verticalInput = vertical;
        }
        else
        {
            SubmitInputRpc(horizontal, vertical);
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    void SubmitInputRpc(float horizontal, float vertical,
        RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId != OwnerClientId)
            return;

        if (!isBeingDriven.Value) return;

        horizontalInput = horizontal;
        verticalInput = vertical;
    }

    void FixedUpdate()
    {
        // Joining players receive the steering angle for wheel visuals.
        if (!IsServer)
        {
            wheel1.steerAngle = syncedSteerAngle.Value;
            wheel2.steerAngle = syncedSteerAngle.Value;
            return;
        }

        if (!isBeingDriven.Value) return;

        float speed = Vector3.Dot(rigid.linearVelocity, transform.forward);
        float motor = verticalInput * driveSpeed;
        float brake = 0;

        if (verticalInput < 0 && speed > 0.1f ||
            verticalInput > 0 && speed < -0.1f)
        {
            motor = 0;
            brake = 15000;

            rigid.linearVelocity = Vector3.Lerp(
                rigid.linearVelocity,
                Vector3.zero,
                2f * Time.fixedDeltaTime
            );
        }

        wheel1.motorTorque = motor;
        wheel2.motorTorque = motor;
        wheel3.motorTorque = motor;
        wheel4.motorTorque = motor;

        wheel1.brakeTorque = brake;
        wheel2.brakeTorque = brake;
        wheel3.brakeTorque = brake;
        wheel4.brakeTorque = brake;

        float steeringAngle = steerSpeed * horizontalInput;

        wheel1.steerAngle = steeringAngle;
        wheel2.steerAngle = steeringAngle;

        syncedSteerAngle.Value = steeringAngle;
    }

    public void StartDriving()
    {
        if (!IsServer) return;

        isBeingDriven.Value = true;
    }

    public void StopDriving()
    {
        if (!IsServer) return;

        isBeingDriven.Value = false;
        horizontalInput = 0;
        verticalInput = 0;

        syncedSteerAngle.Value = 0;
        wheel1.steerAngle = 0;
        wheel2.steerAngle = 0;
    }
}
