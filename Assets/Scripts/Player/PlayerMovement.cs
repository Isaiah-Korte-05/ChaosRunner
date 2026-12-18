using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float[] lanes = { -3f, 0f, 3f };
    private int currentLaneIndex = 1;
    public float laneChangeSpeed = 15f;

    [Header("Crouch Settings")]
    public float normalHeight = 2f;
    public float crouchHeight = 1f;
    public float crouchTransitionSpeed = 15f;
    public float crouchTime = 0.5f; // How long a player is allowed to crouch before they stand up again (if they are holding the crouch button)
    private float crouchTimer = 0f;
    private bool crouchExhausted = false;
    public Transform playerVisual;

    private CapsuleCollider capsuleCollider;
    private float normalCenterY;
    private float crouchCenterY;
    private Vector3 normalVisualScale;
    private Vector3 crouchVisualScale;

    [Header("Jump Settings")]
    public float targetJumpHeight = 3f;
    public float timeToApex = 0.35f;
    public LayerMask groundLayer;
    public Transform groundCheck;
    public float groundCheckRadius = 0.2f;

    private Rigidbody rb;
    private bool isGrounded;

    private float ascentGravity;
    private float descentGravity;
    private float initialJumpVelocity;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        capsuleCollider = GetComponent<CapsuleCollider>();

        // Automatically find the renderer component on any child object
        SkinnedMeshRenderer skinRenderer = GetComponentInChildren<SkinnedMeshRenderer>();

        if (skinRenderer != null)
        {
            playerVisual = skinRenderer.transform;
        }
        else
        {
            // Fallback: try MeshFilter if it's a standard 3D mesh object instead of a skinned mesh
            MeshFilter meshFilter = GetComponentInChildren<MeshFilter>();
            if (meshFilter != null)
            {
                playerVisual = meshFilter.transform;
            }
            else
            {
                Debug.LogWarning("Could not find any MeshRenderer or SkinnedMeshRenderer in children!");
            }
        }

        if (playerVisual != null)
        {
            normalVisualScale = playerVisual.localScale;
            crouchVisualScale = new Vector3(normalVisualScale.x, normalVisualScale.y * (crouchHeight / normalHeight), normalVisualScale.z);
        }

        rb.useGravity = false;

        Vector3 pos = transform.position;
        pos.x = lanes[currentLaneIndex];
        transform.position = pos;

        CalculateJumpPhysics();
    }

    private void OnValidate()
    {
        CalculateJumpPhysics();
    }

    void CalculateJumpPhysics()
    {
        float safeApexTime = Mathf.Max(0.01f, timeToApex);
        float safeDescentTime = Mathf.Max(0.01f, timeToApex);

        initialJumpVelocity = (2f * targetJumpHeight) / safeApexTime;
        ascentGravity = (-2f * targetJumpHeight) / (safeApexTime * safeApexTime);
        descentGravity = ((-2f * targetJumpHeight) / (safeDescentTime * safeDescentTime)) *0.6f;
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        // Handle lane change input
        if (Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame) { ChangeLane(-1); }
        if (Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame) { ChangeLane(1); }

        // Handle jump input
        if (groundCheck != null)
            isGrounded = Physics.CheckSphere(groundCheck.position, groundCheckRadius, groundLayer);
        if (Keyboard.current.spaceKey.wasPressedThisFrame && isGrounded) { Jump(); }

        // Handle crouch input
        bool wantsToCrouch = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;
        if(wantsToCrouch)
        {
            if (!crouchExhausted)
            {
                crouchTimer += Time.deltaTime;
                if (crouchTimer >= crouchTime)
                    crouchExhausted = true;
            }
        }
        else
        {
            crouchTimer = 0f;
            crouchExhausted = false;
        }

        bool isCrouching = wantsToCrouch && !crouchExhausted;
        HandleCrouch(isCrouching);
    }

    void FixedUpdate()
    {
        float targetX = lanes[currentLaneIndex];
        float xDifference = targetX - transform.position.x;
        float targetXVelocity = xDifference * laneChangeSpeed;

        float currentGravity = rb.linearVelocity.y < 0f ? descentGravity : ascentGravity;
        float newVelocityY = rb.linearVelocity.y + (currentGravity * Time.fixedDeltaTime);

        rb.linearVelocity = new Vector3(targetXVelocity, newVelocityY, 0f);
    }

    void ChangeLane(int direction)
    {
        currentLaneIndex += direction;
        currentLaneIndex = Mathf.Clamp(currentLaneIndex, 0, lanes.Length - 1);
    }

    void HandleCrouch(bool isCrouching)
    {
        float lerpFactor = 1f - Mathf.Exp(-crouchTransitionSpeed * Time.deltaTime);

        if (capsuleCollider != null)
        {
            float targetHeight = isCrouching ? crouchHeight : normalHeight;
            float targetCenterY = isCrouching ? crouchCenterY : normalCenterY;

            capsuleCollider.height = Mathf.Lerp(capsuleCollider.height, targetHeight, lerpFactor);

            Vector3 center = capsuleCollider.center;
            center.y = Mathf.Lerp(center.y, targetCenterY, lerpFactor);
            capsuleCollider.center = center;
        }

        // Smoothly scale the visual model object
        if (playerVisual != null)
        {
            Vector3 targetScale = isCrouching ? crouchVisualScale : normalVisualScale;
            playerVisual.localScale = Vector3.Lerp(playerVisual.localScale, targetScale, lerpFactor);
        }
    }

    void Jump()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, initialJumpVelocity, rb.linearVelocity.z);
    }
}