using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Speeds")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 7f;
    [SerializeField] private float crouchSpeed = 2f;
    [SerializeField] private float moveSmoothTime = 0.12f;
    [SerializeField] private float rotationSmoothTime = 0.02f;

    [Header("Jump & Gravity")]
    [SerializeField] private float jumpForce = 5f;
    [SerializeField] private float gravity = -15f;

    [Header("Crouch")]
    [SerializeField] private float standHeight = 2f;
    [SerializeField] private float crouchHeight = 1.2f;
    [SerializeField] private float crouchSmoothSpeed = 4f;

    [Header("Third Person Camera")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform cameraTarget;
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minVerticalAngle = -30f;
    [SerializeField] private float maxVerticalAngle = 60f;
    [SerializeField] private float cameraDistance = 4f;
    [SerializeField] private float cameraHeight = 1.5f;
    [SerializeField] private float cameraSmoothSpeed = 10f;
    [SerializeField] private float cameraCollisionRadius = 0.2f;
    [SerializeField] private LayerMask cameraCollisionMask = ~0;

    [Header("Sprint FOV")]
    [SerializeField] private float normalFOV = 60f;
    [SerializeField] private float sprintFOV = 68f;
    [SerializeField] private float fovSmoothSpeed = 6f;

    [Header("Table Lock")]
    [SerializeField] private Transform tableLookTarget;
    [SerializeField] private Transform tableCameraPoint;
    [SerializeField] private Transform dealerCameraPoint;
    [SerializeField] private Vector3 tableSeatedPosition = new Vector3(0, 0.9f, 0);
    [SerializeField] private float lockTransitionSpeed = 5f;
    [SerializeField] private float maxLockDistance = 3f;

    [Header("Bar Lock")]
    [SerializeField] private Transform barLookTarget;
    [SerializeField] private Transform barCameraPoint;
    [SerializeField] private Transform barSeatedPosition;

    [Header("Shelf Lock")]
    [SerializeField] private Transform shelfLookTarget;
    [SerializeField] private Transform shelfCameraPoint;
    [SerializeField] private GameObject characterModel;  // assign the 3D body mesh — hidden when at shelf

    private CharacterController characterController;

    // Camera
    private float yaw;
    private float pitch;

    // Movement
    private Vector3 currentVelocity;
    private Vector3 smoothVelocity;
    private float verticalVelocity;
    private float rotationVelocity;

    // Crouch
    private bool isCrouching;
    private float currentHeight;

    // Lock state
    private bool isMovementLocked;
    private bool isCameraLocked;
    private bool isLockedToTable;
    private bool isLockedToBar;
    private bool isLockedToShelf;
    private bool isTransitioning;
    private Vector3 currentSeatedPosition;
    private Vector3 savedCameraPosition;
    private Quaternion savedCameraRotation;

    // Active camera point — DealerManager switches this between dealer and table view
    private Transform activeCameraPoint;

    // Interaction prompt
    private bool canInteract;
    private string interactText = "";

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        currentHeight = standHeight;

        if (playerCamera != null)
        {
            normalFOV = playerCamera.fieldOfView;
            yaw = transform.eulerAngles.y;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            if (!isLockedToTable && !isLockedToBar && !isLockedToShelf)
            {
                if (CanLockToTable())
                    LockToTable();
                else if (CanLockToBar())
                    LockToBar();
                else if (CanLockToShelf())
                    LockToShelf();
            }
        }

        if (isLockedToTable || isLockedToBar || isLockedToShelf)
        {
            canInteract = false;
            interactText = "";
            HandleLockedState();
        }
        else
        {
            if (!isCameraLocked)
                HandleCameraInput();

            if (!isMovementLocked)
            {
                HandleMovement();
                HandleCrouch();
            }

            UpdateInteractionPrompt();
        }
    }

    void LateUpdate()
    {
        if (!isLockedToTable && !isLockedToBar && !isLockedToShelf && !isCameraLocked)
            HandleCameraPosition();
    }

    // ==================== CAMERA ====================

    void HandleCameraInput()
    {
        yaw   += Input.GetAxisRaw("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
        pitch  = Mathf.Clamp(pitch, minVerticalAngle, maxVerticalAngle);
    }

    void HandleCameraPosition()
    {
        if (playerCamera == null) return;

        Vector3 targetPos = transform.position + Vector3.up * cameraHeight;
        if (cameraTarget != null)
            targetPos = cameraTarget.position;

        Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 desiredPosition   = targetPos - (cameraRotation * Vector3.forward) * cameraDistance;

        float actualDistance = cameraDistance;
        if (Physics.SphereCast(targetPos, cameraCollisionRadius,
            (desiredPosition - targetPos).normalized, out RaycastHit hit, cameraDistance, cameraCollisionMask))
        {
            actualDistance = Mathf.Max(hit.distance - 0.1f, 0.5f);
        }

        Vector3 finalPosition = targetPos - (cameraRotation * Vector3.forward) * actualDistance;

        playerCamera.transform.position = Vector3.Lerp(
            playerCamera.transform.position, finalPosition, Time.deltaTime * cameraSmoothSpeed);
        playerCamera.transform.LookAt(targetPos);
    }

    // ==================== MOVEMENT ====================

    void HandleMovement()
    {
        bool grounded = characterController.isGrounded;

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical   = Input.GetAxisRaw("Vertical");
        Vector3 inputRaw = new Vector3(horizontal, 0, vertical);
        if (inputRaw.sqrMagnitude > 1f) inputRaw.Normalize();

        bool hasInput = inputRaw.sqrMagnitude > 0.01f;

        Vector3 inputDir = Vector3.zero;
        if (hasInput)
        {
            float targetAngle  = Mathf.Atan2(inputRaw.x, inputRaw.z) * Mathf.Rad2Deg + yaw;
            float smoothAngle  = Mathf.SmoothDampAngle(
                transform.eulerAngles.y, targetAngle, ref rotationVelocity, rotationSmoothTime);
            transform.rotation = Quaternion.Euler(0, smoothAngle, 0);
            inputDir           = Quaternion.Euler(0, targetAngle, 0) * Vector3.forward;
        }

        bool isSprinting = Input.GetKey(KeyCode.LeftShift) && !isCrouching && hasInput;

        float targetSpeed = isCrouching ? crouchSpeed : isSprinting ? sprintSpeed : walkSpeed;

        Vector3 targetVelocity = inputDir * targetSpeed;
        currentVelocity = Vector3.SmoothDamp(
            currentVelocity, targetVelocity, ref smoothVelocity, moveSmoothTime);

        if (Input.GetKeyDown(KeyCode.Space) && grounded && !isCrouching)
        {
            verticalVelocity = jumpForce;
            AudioManager.Instance?.PlayJump();
        }

        verticalVelocity += gravity * Time.deltaTime;

        characterController.Move((currentVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);

        AudioManager.Instance?.UpdateFootsteps(hasInput, isSprinting, grounded);

        HandleFOV(isSprinting);
    }

    // ==================== CROUCH ====================

    bool CanStandUp()
    {
        float checkDistance = standHeight - crouchHeight;
        Vector3 origin = transform.position + Vector3.up * crouchHeight;
        return !Physics.SphereCast(origin, characterController.radius * 0.8f, Vector3.up, out _, checkDistance);
    }

    void HandleCrouch()
    {
        if (Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C))
        {
            if (isCrouching) { if (CanStandUp()) isCrouching = false; }
            else               isCrouching = true;
        }

        if (isCrouching && Input.GetKey(KeyCode.LeftShift) && Input.GetAxisRaw("Vertical") > 0f)
            if (CanStandUp()) isCrouching = false;

        if (isCrouching && Input.GetKeyDown(KeyCode.Space) && CanStandUp())
            isCrouching = false;

        if (!characterController.isGrounded && isCrouching)
            isCrouching = false;

        float targetHeight  = isCrouching ? crouchHeight : standHeight;
        currentHeight       = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime * crouchSmoothSpeed);
        characterController.height = currentHeight;
        characterController.center = new Vector3(0, currentHeight / 2f, 0);
    }

    // ==================== FOV ====================

    void HandleFOV(bool isSprinting)
    {
        if (playerCamera == null) return;
        float targetFOV = isSprinting ? sprintFOV : normalFOV;
        playerCamera.fieldOfView = Mathf.Lerp(
            playerCamera.fieldOfView, targetFOV, Time.deltaTime * fovSmoothSpeed);
    }

    // ==================== INTERACTION ====================

    void UpdateInteractionPrompt()
    {
        canInteract  = false;
        interactText = "";

        if (CanLockToTable())      { canInteract = true; interactText = "Press E to play"; }
        else if (CanLockToBar())   { canInteract = true; interactText = "Press E to sit at bar"; }
        else if (CanLockToShelf()) { canInteract = true; interactText = "Press E to manage charms"; }
    }

    // ==================== LOCKED STATE ====================

    void HandleLockedState()
    {
        if (isTransitioning)
        {
            transform.position = Vector3.Lerp(
                transform.position, currentSeatedPosition, Time.deltaTime * lockTransitionSpeed);

            if (Vector3.Distance(transform.position, currentSeatedPosition) < 0.01f)
            {
                transform.position = currentSeatedPosition;
                isTransitioning    = false;
            }
        }

        // DealerManager switches activeCameraPoint between dealerCameraPoint and tableCameraPoint
        Transform camPoint = activeCameraPoint;
        if (camPoint == null)
            camPoint = isLockedToBar ? barCameraPoint
                     : isLockedToShelf ? shelfCameraPoint
                     : tableCameraPoint;

        if (camPoint != null)
        {
            playerCamera.transform.position = Vector3.Lerp(
                playerCamera.transform.position, camPoint.position, Time.deltaTime * lockTransitionSpeed);
            playerCamera.transform.rotation = Quaternion.Slerp(
                playerCamera.transform.rotation, camPoint.rotation, Time.deltaTime * lockTransitionSpeed);
        }
    }

    // ==================== TABLE / BAR LOCK ====================

    bool CanLockToTable()
    {
        if (tableLookTarget == null) return false;
        return Vector3.Distance(transform.position, tableLookTarget.position) <= maxLockDistance;
    }

    bool CanLockToBar()
    {
        if (barLookTarget == null) return false;
        return Vector3.Distance(transform.position, barLookTarget.position) <= maxLockDistance;
    }

    void LockToTable()
    {
        savedCameraPosition = playerCamera.transform.position;
        savedCameraRotation = playerCamera.transform.rotation;

        isLockedToTable   = true;
        isTransitioning   = true;
        isMovementLocked  = true;
        isCameraLocked    = true;
        currentSeatedPosition = tableSeatedPosition;

        // Start with dealer camera view — DealerManager will switch to table after greeting
        activeCameraPoint = dealerCameraPoint;

        currentVelocity = Vector3.zero;
        smoothVelocity  = Vector3.zero;

        if (playerCamera != null) playerCamera.fieldOfView = normalFOV;
        AudioManager.Instance?.UpdateFootsteps(false, false, true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        DealerManager dealer = FindObjectOfType<DealerManager>();
        if (dealer != null) dealer.BeginInteraction();
        AudioManager.Instance?.PlaySitAtTable();
    }

    void LockToBar()
    {
        savedCameraPosition = playerCamera.transform.position;
        savedCameraRotation = playerCamera.transform.rotation;

        isLockedToBar     = true;
        isTransitioning   = true;
        isMovementLocked  = true;
        isCameraLocked    = true;
        currentSeatedPosition = barSeatedPosition.position;
        activeCameraPoint = null;

        currentVelocity = Vector3.zero;
        smoothVelocity  = Vector3.zero;

        if (playerCamera != null) playerCamera.fieldOfView = normalFOV;
        AudioManager.Instance?.UpdateFootsteps(false, false, true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        BarUIManager barManager = FindObjectOfType<BarUIManager>();
        if (barManager != null) barManager.SetBarActive(true);
        AudioManager.Instance?.PlayBottleClink();
    }

    bool CanLockToShelf()
    {
        if (shelfLookTarget == null) return false;
        return Vector3.Distance(transform.position, shelfLookTarget.position) <= maxLockDistance;
    }

    void LockToShelf()
    {
        savedCameraPosition = playerCamera.transform.position;
        savedCameraRotation = playerCamera.transform.rotation;

        isLockedToShelf  = true;
        isMovementLocked = true;
        isCameraLocked   = true;
        isTransitioning  = false;
        activeCameraPoint = null;

        if (characterModel != null) characterModel.SetActive(false);

        currentVelocity = Vector3.zero;
        smoothVelocity  = Vector3.zero;

        if (playerCamera != null) playerCamera.fieldOfView = normalFOV;
        AudioManager.Instance?.UpdateFootsteps(false, false, true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;

        ShelfUIManager.Instance?.SetShelfActive(true);
    }

    void UnlockAll()
    {
        isLockedToTable  = false;
        isLockedToBar    = false;
        isLockedToShelf  = false;
        isTransitioning  = false;
        isMovementLocked = false;
        isCameraLocked   = false;
        activeCameraPoint = null;

        playerCamera.transform.position = savedCameraPosition;
        playerCamera.transform.rotation = savedCameraRotation;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        BettingManager bettingManager = FindObjectOfType<BettingManager>();
        if (bettingManager != null) bettingManager.SetBettingActive(false);

        BarUIManager barManager = FindObjectOfType<BarUIManager>();
        if (barManager != null) barManager.SetBarActive(false);

        ShelfUIManager.Instance?.SetShelfActive(false);
        if (characterModel != null) characterModel.SetActive(true);
    }

    // ==================== PUBLIC API ====================

    public void UnlockFromTable() => UnlockAll();
    public void UnlockFromShelf() => UnlockAll();
    public void LockMovement(bool locked)  => isMovementLocked = locked;
    public void LockCamera(bool locked)    => isCameraLocked   = locked;

    /// <summary>DealerManager calls this to switch camera between dealer view and table view.</summary>
    public void SetCameraPoint(string view)
    {
        if (view == "dealer")
            activeCameraPoint = dealerCameraPoint;
        else if (view == "table")
            activeCameraPoint = tableCameraPoint;
    }

    /// <summary>Called by StartMenuManager after repositioning the player — snaps orbit camera instantly.</summary>
    public void InitializeCamera()
    {
        yaw   = transform.eulerAngles.y;
        pitch = 0f;

        if (playerCamera == null) return;

        Vector3 targetPos = transform.position + Vector3.up * cameraHeight;
        if (cameraTarget != null) targetPos = cameraTarget.position;

        Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 finalPosition     = targetPos - (cameraRotation * Vector3.forward) * cameraDistance;

        playerCamera.transform.position = finalPosition;
        playerCamera.transform.LookAt(targetPos);
    }

    public bool IsLockedToTable()    => isLockedToTable;
    public bool IsLockedToBar()      => isLockedToBar;
    public bool IsLockedToShelf()    => isLockedToShelf;
    public bool GetCanInteract()     => canInteract;
    public string GetInteractText()  => interactText;
    public bool IsCrouching()        => isCrouching;
    public bool IsSprinting()        => Input.GetKey(KeyCode.LeftShift)
                                        && currentVelocity.sqrMagnitude > 0.1f && !isCrouching;

    public void SetBaseFOV(float newFOV)
    {
        // Keep sprint kick proportional to base FOV
        float ratio = sprintFOV / Mathf.Max(0.01f, normalFOV);
        normalFOV = newFOV;
        sprintFOV = newFOV * ratio;
        if (playerCamera != null)
            playerCamera.fieldOfView = newFOV;
    }
}
