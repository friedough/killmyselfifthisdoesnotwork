
using System.Collections;
using UnityEngine;

public class MainMenuCameraManager : MonoBehaviour
{
    [Header("Camera References")]
    [SerializeField] private Camera cinematicCamera;
    [SerializeField] private Camera menuCamera;

    [Header("Orbit Settings")]
    [SerializeField] private Transform orbitCenter;
    [SerializeField] private float orbitRadius = 25f;
    [SerializeField] private float orbitHeight = 12f;
    [SerializeField] private float rotationSpeed = 5f;
    [SerializeField] private float lookHeight = 2f;

    [Header("Transition Settings")]
    [SerializeField] private float transitionDuration = 2f;

    private float currentAngle = 0f;
    private bool isOrbiting = true;
    private Coroutine transitionRoutine;

    private void Start()
    {
        // Start with the cinematic camera
        cinematicCamera.enabled = true;
        menuCamera.enabled = false;

        // Position the cinematic camera
        ApplyOrbitPosition();
    }

    private void LateUpdate()
    {
        if (isOrbiting)
        {
            currentAngle += rotationSpeed * Time.deltaTime;
            ApplyOrbitPosition();
        }
    }

    private void ApplyOrbitPosition()
    {
        Vector3 offset = Quaternion.Euler(0f, currentAngle, 0f)
            * new Vector3(0f, orbitHeight, -orbitRadius);

        cinematicCamera.transform.position =
            orbitCenter.position + offset;

        cinematicCamera.transform.LookAt(
            orbitCenter.position + Vector3.up * lookHeight
        );
    }

    // Called when Host or Join is clicked
    public void EnterMenuCamera()
    {
        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(
            MoveToMenuCamera()
        );
    }

    private IEnumerator MoveToMenuCamera()
    {
        isOrbiting = false;

        Vector3 startPosition =
            cinematicCamera.transform.position;

        Quaternion startRotation =
            cinematicCamera.transform.rotation;

        Vector3 targetPosition =
            menuCamera.transform.position;

        Quaternion targetRotation =
            menuCamera.transform.rotation;

        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f,
                Mathf.Clamp01(elapsed / transitionDuration)
            );

            cinematicCamera.transform.position =
                Vector3.Lerp(startPosition, targetPosition, t);

            cinematicCamera.transform.rotation =
                Quaternion.Slerp(startRotation, targetRotation, t);

            yield return null;
        }

        // Match the two camera positions exactly
        cinematicCamera.transform.position = targetPosition;
        cinematicCamera.transform.rotation = targetRotation;

        // Switch to your existing menu camera
        cinematicCamera.enabled = false;
        menuCamera.enabled = true;

        transitionRoutine = null;
    }

    // Called when Leave or Back is clicked
    public void ReturnToOrbitCamera()
    {
        if (transitionRoutine != null)
            StopCoroutine(transitionRoutine);

        transitionRoutine = StartCoroutine(
            MoveToOrbitCamera()
        );
    }

    private IEnumerator MoveToOrbitCamera()
    {
        // Copy the menu camera's current view
        cinematicCamera.transform.position =
            menuCamera.transform.position;

        cinematicCamera.transform.rotation =
            menuCamera.transform.rotation;

        // Switch cameras before moving
        menuCamera.enabled = false;
        cinematicCamera.enabled = true;

        Vector3 startPosition =
            cinematicCamera.transform.position;

        Quaternion startRotation =
            cinematicCamera.transform.rotation;

        // Calculate where the orbit camera should be
        Vector3 offset = Quaternion.Euler(0f, currentAngle, 0f)
            * new Vector3(0f, orbitHeight, -orbitRadius);

        Vector3 targetPosition =
            orbitCenter.position + offset;

        Quaternion targetRotation = Quaternion.LookRotation(
            (orbitCenter.position + Vector3.up * lookHeight)
            - targetPosition
        );

        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f, 1f,
                Mathf.Clamp01(elapsed / transitionDuration)
            );

            cinematicCamera.transform.position =
                Vector3.Lerp(startPosition, targetPosition, t);

            cinematicCamera.transform.rotation =
                Quaternion.Slerp(startRotation, targetRotation, t);

            yield return null;
        }

        cinematicCamera.transform.position = targetPosition;
        cinematicCamera.transform.rotation = targetRotation;

        // Resume orbiting
        isOrbiting = true;

        transitionRoutine = null;
    }
}
