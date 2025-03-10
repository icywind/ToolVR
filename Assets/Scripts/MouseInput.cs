using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Implements mouse-based input for wrench interaction
/// </summary>
/// <remarks>
/// Handles mouse movement, click interactions, and keyboard shortcuts for wrench control
/// </remarks>
public class MouseInput : MonoBehaviour, ISwingInput
{
    private Collider _collider;
    private Vector3 grabOffset;
    private float lastMouseX;
    private bool isGrabbing = false;
    private Vector3 grabStartPosition;

    /// <summary>
    /// Movement speed for W/S key controls
    /// </summary>
    public float moveSpeed = 0.5f;

    // Swing detection parameters
    private float rotationThreshold = 10f;
    private float shakeTimeWindow = 1.5f;
    private int swingCount = 0;
    private float lastSwingTime = 0f;
    private float lastRotation = 0f;
    private float lastSwingDirection = 0f;

    private WrenchController wrenchController;
    private GameObject wrench;

    // GUI Display
    private GUIStyle guiStyle;

    /// <summary>
    /// Initializes mouse input system
    /// </summary>
    void Start()
    {
        _collider = GetComponentInChildren<Collider>();
        wrenchController = GetComponentInParent<WrenchController>();
        wrench = wrenchController.gameObject;
        lastRotation = wrench.transform.eulerAngles.y;

        SetupGUI();
    }

    /// <summary>
    /// Resets swing count when disabled
    /// </summary>
    void OnDisable()
    {
        ResetSwingCount();       
    }

    /// <summary>
    /// Handles mouse input and wrench movement
    /// </summary>
    void Update()
    {
        Vector2 mousePosition = Mouse.current.position.ReadValue();
        Ray ray = Camera.main.ScreenPointToRay(mousePosition);
        RaycastHit hit;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (Physics.Raycast(ray, out hit) && hit.collider == _collider)
            {
                isGrabbing = true;
                grabStartPosition = wrench.transform.position;
                Plane plane = new Plane(Camera.main.transform.forward, grabStartPosition);
                float distance;
                if (plane.Raycast(ray, out distance))
                {
                    Vector3 hitPoint = ray.GetPoint(distance);
                    grabOffset = grabStartPosition - hitPoint;
                }
                lastMouseX = mousePosition.x;
            }
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            isGrabbing = false;
            swingCount = 0;
        }

        if (isGrabbing && wrenchController.IsLatchedState)
        {
            MoveWrenchFreely(ray);
            CheckForUnlatchSwing();
        }
        else if (isGrabbing)
        {
            MoveWrenchFreely(ray);
        }

        // Handle W/S key movement
        if (Keyboard.current.wKey.isPressed)
        {
            Vector3 moveDirection = Camera.main.transform.forward;
            Vector3 moveAmount = moveDirection * moveSpeed * Time.deltaTime;
            wrench.transform.position += moveAmount;
            if (isGrabbing)
            {
                grabStartPosition += moveAmount;
            }
        }
        else if (Keyboard.current.sKey.isPressed)
        {
            Vector3 moveDirection = -Camera.main.transform.forward;
            Vector3 moveAmount = moveDirection * moveSpeed * Time.deltaTime;
            wrench.transform.position += moveAmount;
            if (isGrabbing)
            {
                grabStartPosition += moveAmount;
            }
        }
    }

    void SetupGUI() {
        // Set up GUI style
        guiStyle = new GUIStyle();
        guiStyle.fontSize = 12;
        guiStyle.normal.textColor = Color.white;
        guiStyle.alignment = TextAnchor.UpperLeft;
    }
    /// <summary>
    /// Gets the current swing delta from mouse or keyboard input
    /// </summary>
    /// <returns>Rotation delta in degrees</returns>
    public float GetSwingDelta()
    {
        var keySwing = KeyToSwing();
        if (keySwing != 0f) return keySwing;

        if (!isGrabbing) return 0f;
        float currentMouseX = Mouse.current.position.ReadValue().x;
        float delta = currentMouseX - lastMouseX;
        lastMouseX = currentMouseX;
        return delta;
    }

    /// <summary>
    /// Checks if wrench is currently grabbed
    /// </summary>
    /// <returns>True if wrench is grabbed, false otherwise</returns>
    public bool IsGrabbing()
    {
        return isGrabbing;
    }


    /// <summary>
    /// Checks for manual latch command (Z key)
    /// </summary>
    /// <returns>True if Z key is pressed, false otherwise</returns>
    public bool ShouldForceLatch()
    {
        if (Keyboard.current.zKey.isPressed)
        {
            isGrabbing = false;
            ResetSwingCount();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Determines if wrench should unlatch based on swing count
    /// </summary>
    /// <returns>True if swing count threshold reached, false otherwise</returns>
    public bool ShouldUnlatch()
    {
        return swingCount >= 3; // 3 swings (2+ direction changes)
    }

    /// <summary>
    /// Resets swing detection counters
    /// </summary>
    void ResetSwingCount()
    {
        swingCount = 0;
    }

/// <summary>
    /// Draws GUI overlay with key bindings
    /// </summary>
    void OnGUI()
    {
        // Semi-transparent background
        GUI.color = new Color(0, 0, 0, 0.5f);
        GUI.DrawTexture(new Rect(10, 10, 300, 140), Texture2D.whiteTexture);

        // Key bindings text
        GUI.color = Color.white;
        GUI.Label(new Rect(20, 20, 200, 20), "Controls:", guiStyle);
        GUI.Label(new Rect(20, 40, 200, 20), "Left Mouse: Grab/Move", guiStyle);
        GUI.Label(new Rect(20, 60, 200, 20), "W: Push Wrench Farther", guiStyle);
        GUI.Label(new Rect(20, 80, 200, 20), "S: Pull Wrench Closer", guiStyle);
        GUI.Label(new Rect(20, 100, 200, 20), "A/D: Swing Left/Right (while latched + mouse hold)", guiStyle);
        GUI.Label(new Rect(20, 120, 200, 20), "Z: Force Latch", guiStyle);
    }

    /// <summary>
    /// Converts A/D key presses to swing values
    /// </summary>
    /// <returns>Swing delta value based on key input</returns>
    private float KeyToSwing()
    {
        if (Keyboard.current.aKey.isPressed) return -50f;
        if (Keyboard.current.dKey.isPressed) return 50f;
        return 0f;
    }

    /// <summary>
    /// Moves wrench based on mouse position
    /// </summary>
    /// <param name="ray">Current mouse ray</param>
    private void MoveWrenchFreely(Ray ray)
    {
        Vector2 currentMousePos = Mouse.current.position.ReadValue();
        if (Vector2.Distance(currentMousePos, new Vector2(lastMouseX, currentMousePos.y)) > 1f)
        {
            Plane plane = new Plane(Camera.main.transform.forward, grabStartPosition);
            float distance;
            if (plane.Raycast(ray, out distance))
            {
                Vector3 targetPoint = ray.GetPoint(distance);
                Vector3 targetPosition = targetPoint + grabOffset;
                wrench.transform.position = Vector3.Lerp(wrench.transform.position, targetPosition, Time.deltaTime * 10f);
            }
        }
    }

    /// <summary>
    /// Detects swing gestures for unlatching
    /// </summary>
    private void CheckForUnlatchSwing()
    {
        float currentRotation = wrench.transform.eulerAngles.y;
        float rotationDelta = Mathf.DeltaAngle(lastRotation, currentRotation); // Handles 360° wraparound
        float rotationMagnitude = Mathf.Abs(rotationDelta);

        if (rotationMagnitude > rotationThreshold)
        {
            float currentSwingDirection = Mathf.Sign(rotationDelta);
            float currentTime = Time.time;

            if (lastSwingDirection != 0f && currentSwingDirection != lastSwingDirection)
            {
                swingCount++;
                Debug.Log($"Swing direction changed! Count: {swingCount}, Delta: {rotationDelta}, Time since last: {currentTime - lastSwingTime}");
            }

            if (currentTime - lastSwingTime > shakeTimeWindow)
            {
                swingCount = 1; // Start new count
                Debug.Log("Time window expired, resetting swing count");
            }

            lastSwingTime = currentTime;
            lastSwingDirection = currentSwingDirection;
            lastRotation = currentRotation; // Update last rotation after swing
        }
    }
}
