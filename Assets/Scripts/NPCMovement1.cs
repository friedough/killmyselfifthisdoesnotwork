
using Unity.Netcode;
using UnityEngine;

public class NPCWaypointMovement : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 5f;

    private Transform[] waypoints;
    private Transform endPoint;

    private int currentWaypoint = 0;
    private bool routeAssigned = false;

    public void SetRoute(Transform[] points, Transform end)
    {
        waypoints = points;
        endPoint = end;
        currentWaypoint = 0;
        routeAssigned = true;
    }

    private void Update()
    {
        // Only the server controls movement.
        if (!IsServer || !routeAssigned)
            return;

        MoveAlongRoute();
    }

    private void MoveAlongRoute()
    {
        Transform target;

        // Follow regular waypoints first.
        if (currentWaypoint < waypoints.Length)
        {
            target = waypoints[currentWaypoint];
        }
        else
        {
            // After the last waypoint, go to EndPoint.
            target = endPoint;
        }

        if (target == null)
            return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        // Rotate towards destination.
        if (direction.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        // Move towards destination.
        transform.position = Vector3.MoveTowards(
            transform.position,
            target.position,
            moveSpeed * Time.deltaTime
        );

        // Check if destination is reached.
        if (Vector3.Distance(transform.position, target.position) < 0.1f)
        {
            if (currentWaypoint < waypoints.Length)
            {
                currentWaypoint++;
            }
            else
            {
                // Reached EndPoint.
                GetComponent<NetworkObject>().Despawn(true);
            }
        }
    }
}


