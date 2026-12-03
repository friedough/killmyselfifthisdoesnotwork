
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(SpriteRenderer))]
public class DirectionalSpriteAnimator : NetworkBehaviour
{
    [Header("Camera")]
    public Transform cameraTransform;

    [Header("Animation Speed")]
    public float framesPerSecond = 8f;

    [Header("Normal Animations")]
    public Sprite[] forwardIdle;
    public Sprite[] forwardWalk;
    public Sprite[] backwardIdle;
    public Sprite[] backwardWalk;
    public Sprite[] leftIdle;
    public Sprite[] leftWalk;
    public Sprite[] rightIdle;
    public Sprite[] rightWalk;

    [Header("Carrying Animations")]
    public Sprite[] carryingForwardIdle;
    public Sprite[] carryingForwardWalk;
    public Sprite[] carryingBackwardIdle;
    public Sprite[] carryingBackwardWalk;
    public Sprite[] carryingLeftIdle;
    public Sprite[] carryingLeftWalk;
    public Sprite[] carryingRightIdle;
    public Sprite[] carryingRightWalk;

    [Header("Action Animations")]
    public Sprite[] diggingAnimation;

    private SpriteRenderer spriteRenderer;
    private Sprite[] currentAnimation;

    private int currentFrame;
    private float frameTimer;

    private enum Direction
    {
        Forward,
        Backward,
        Left,
        Right
    }

    private enum PlayerAction
    {
        Normal,
        Carrying,
        Digging
    }

    private NetworkVariable<int> networkDirection =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

    private NetworkVariable<bool> networkIsWalking =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

    private NetworkVariable<int> networkAction =
        new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );

    private Direction currentDirection = Direction.Forward;
    private bool isWalking;
    private PlayerAction currentAction = PlayerAction.Normal;

    public override void OnNetworkSpawn()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        // Hide this player's sprite on their own screen.
        spriteRenderer.enabled = !IsOwner;

        networkDirection.OnValueChanged += OnAnimationStateChanged;
        networkIsWalking.OnValueChanged += OnWalkingChanged;
        networkAction.OnValueChanged += OnActionChanged;

        currentDirection = (Direction)networkDirection.Value;
        isWalking = networkIsWalking.Value;
        currentAction = (PlayerAction)networkAction.Value;

        UpdateCurrentAnimation();
    }

    public override void OnNetworkDespawn()
    {
        networkDirection.OnValueChanged -= OnAnimationStateChanged;
        networkIsWalking.OnValueChanged -= OnWalkingChanged;
        networkAction.OnValueChanged -= OnActionChanged;
    }

    private void OnAnimationStateChanged(int previous, int current)
    {
        currentDirection = (Direction)current;
        UpdateCurrentAnimation();
    }

    private void OnWalkingChanged(bool previous, bool current)
    {
        isWalking = current;
        UpdateCurrentAnimation();
    }

    private void OnActionChanged(int previous, int current)
    {
        currentAction = (PlayerAction)current;
        UpdateCurrentAnimation();
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (IsOwner)
            HandleLocalInput();

        AnimateSprite();
    }

    private void HandleLocalInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        bool walking =
            Mathf.Abs(horizontal) > 0.1f ||
            Mathf.Abs(vertical) > 0.1f;

        Direction direction = currentDirection;

        if (walking)
        {
            if (Mathf.Abs(vertical) >= Mathf.Abs(horizontal))
                direction = vertical > 0
                    ? Direction.Forward
                    : Direction.Backward;
            else
                direction = horizontal > 0
                    ? Direction.Right
                    : Direction.Left;
        }

        if (networkDirection.Value != (int)direction)
            networkDirection.Value = (int)direction;

        if (networkIsWalking.Value != walking)
            networkIsWalking.Value = walking;

        currentDirection = direction;
        isWalking = walking;

        UpdateCurrentAnimation();
    }

    // Called when this player starts or stops digging.
    public void SetDigging(bool digging)
    {
        if (!IsOwner || !IsSpawned)
            return;

        SetAction(digging ? PlayerAction.Digging :
            networkAction.Value == (int)PlayerAction.Digging
                ? PlayerAction.Normal
                : (PlayerAction)networkAction.Value);
    }

    // Called when this player picks up or drops an item.
    public void SetCarrying(bool carrying)
    {
        if (!IsOwner || !IsSpawned)
            return;

        SetAction(carrying ? PlayerAction.Carrying :
            networkAction.Value == (int)PlayerAction.Carrying
                ? PlayerAction.Normal
                : (PlayerAction)networkAction.Value);
    }

    private void SetAction(PlayerAction action)
    {
        if (networkAction.Value == (int)action)
            return;

        networkAction.Value = (int)action;
        currentAction = action;

        UpdateCurrentAnimation();
    }

    private void UpdateCurrentAnimation()
    {
        Sprite[] selectedAnimation = null;

        // Digging takes priority over carrying and normal movement.
        if (currentAction == PlayerAction.Digging)
        {
            selectedAnimation = diggingAnimation;
        }
        else if (currentAction == PlayerAction.Carrying)
        {
            selectedAnimation = GetCarryingAnimation();
        }

        // If an action animation is not assigned, use normal movement.
        if (selectedAnimation == null || selectedAnimation.Length == 0)
            selectedAnimation = GetNormalAnimation();

        if (selectedAnimation != currentAnimation)
            SetAnimation(selectedAnimation);
    }

    private Sprite[] GetNormalAnimation()
    {
        switch (currentDirection)
        {
            case Direction.Forward:
                return isWalking ? forwardWalk : forwardIdle;

            case Direction.Backward:
                return isWalking ? backwardWalk : backwardIdle;

            case Direction.Left:
                return isWalking ? leftWalk : leftIdle;

            case Direction.Right:
                return isWalking ? rightWalk : rightIdle;
        }

        return forwardIdle;
    }

    private Sprite[] GetCarryingAnimation()
    {
        Sprite[] animation = null;

        switch (currentDirection)
        {
            case Direction.Forward:
                animation = isWalking
                    ? carryingForwardWalk : carryingForwardIdle;
                break;

            case Direction.Backward:
                animation = isWalking
                    ? carryingBackwardWalk : carryingBackwardIdle;
                break;

            case Direction.Left:
                animation = isWalking
                    ? carryingLeftWalk : carryingLeftIdle;
                break;

            case Direction.Right:
                animation = isWalking
                    ? carryingRightWalk : carryingRightIdle;
                break;
        }

        return animation != null && animation.Length > 0
            ? animation
            : GetNormalAnimation();
    }

    private void SetAnimation(Sprite[] animation)
    {
        if (animation == null || animation.Length == 0)
            return;

        currentAnimation = animation;
        currentFrame = 0;
        frameTimer = 0f;

        spriteRenderer.sprite = currentAnimation[0];
    }

    private void AnimateSprite()
    {
        if (currentAnimation == null ||
            currentAnimation.Length <= 1)
            return;

        frameTimer += Time.deltaTime;

        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);

        if (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;

            currentFrame++;

            if (currentFrame >= currentAnimation.Length)
                currentFrame = 0;

            spriteRenderer.sprite = currentAnimation[currentFrame];
        }
    }

    private void LateUpdate()
    {
        if (!IsSpawned)
            return;

        Transform targetCamera = Camera.main != null
            ? Camera.main.transform
            : cameraTransform;

        if (targetCamera == null)
            return;

        Vector3 direction =
            targetCamera.position - transform.position;

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation =
                Quaternion.LookRotation(direction);
        }
    }
}

