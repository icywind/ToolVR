using UnityEngine;
using Oculus.Interaction;
using Oculus.Interaction.HandGrab;

/// <summary>
/// Handles Oculus VR controller input for wrench interaction
/// Implements ISwingInput interface for VR-specific controls
/// Manages:
/// - Wrench grabbing via hand tracking
/// - Swing detection for rotation input
/// - Latching/unlatching mechanics
/// - Force latching via trigger input
/// </summary>
public class OculusInput : MonoBehaviour, ISwingInput
{
    private HandGrabInteractable handGrab;
    private WrenchController wrenchController; // Reference to monitor rotation

    /// <summary>
    /// Minimum rotation in degrees required to count as a swing
    /// </summary>
    [SerializeField] private float rotationThreshold = 10f;

    /// <summary>
    /// Time window (in seconds) for detecting consecutive swings
    /// Resets swing count if time between swings exceeds this value
    /// </summary>
    [SerializeField] private float shakeTimeWindow = 1.5f;

    /// <summary>
    /// Current count of detected swings (direction changes)
    /// </summary>
    private int swingCount = 0;

    /// <summary>
    /// Timestamp of the last detected swing
    /// </summary>
    private float lastSwingTime = 0f;

    /// <summary>
    /// Last recorded Y rotation of the wrench
    /// Used to calculate rotation delta
    /// </summary>
    private float lastRotation = 0f;

    /// <summary>
    /// Last detected swing direction (1 = positive, -1 = negative)
    /// Used to detect direction changes
    /// </summary>
    private float lastSwingDirection = 0f;

    void Awake()
    {
        handGrab = GetComponent<HandGrabInteractable>();
    }

    void Start()
    {
        wrenchController = GetComponentInParent<WrenchController>();
        if (wrenchController == null)
        {
            Debug.LogError("WrenchController not found in parent hierarchy!");
        }
        lastRotation = transform.eulerAngles.y; // Initialize with wrench’s rotation
    }

    void Update()
    {
        if (handGrab.State == InteractableState.Select && wrenchController.IsLatchedState)
        {
            CheckForUnlatchSwing();
        }
        else if (handGrab.State != InteractableState.Select)
        {
            swingCount = 0; // Reset swing count when not grabbing
        }
    }
    void OnDisable()
    {
        ResetSwingCount();       
    }
    /// <summary>
    /// Gets the current swing delta from controller rotation
    /// </summary>
    /// <returns>
    /// Rotation delta in degrees (positive = counter-clockwise, negative = clockwise)
    /// Scaled by 0.1 to provide smoother control
    /// </returns>
    public float GetSwingDelta()
    {
        if (handGrab.State != InteractableState.Select) return 0f;
        Vector3 controllerForward = transform.forward;
        Vector3 flatForward = Vector3.ProjectOnPlane(controllerForward, Vector3.up).normalized;
        float swingDelta = -Vector3.SignedAngle(Vector3.forward, flatForward, Vector3.up) * 0.1f;
        return swingDelta;
    }

    /// <summary>
    /// Checks if the wrench is currently being grabbed via hand tracking
    /// </summary>
    /// <returns>
    /// True if hand is actively grabbing the wrench, false otherwise
    /// </returns>
    public bool IsGrabbing()
    {
        return handGrab.State == InteractableState.Select;
    }
    /// <summary>
    /// Determines if wrench should latch to bolt based on proximity
    /// </summary>
    /// <param name="wrenchPosition">Current position of the wrench</param>
    /// <param name="boltPosition">Target position of the bolt</param>
    /// <param name="latchDistance">Maximum distance for latching</param>
    /// <returns>
    /// True if wrench is within latching distance of bolt, false otherwise
    /// </returns>
    public bool ShouldLatch(Vector3 wrenchPosition, Vector3 boltPosition, float latchDistance)
    {
        float distance = Vector3.Distance(wrenchPosition, boltPosition);
        // Debug.Log($"Wrench to BoltHead Distance: {distance}, Latch Distance: {latchDistance}, Should Latch: {distance < latchDistance}");
        return distance < latchDistance;
    }

    /// <summary>
    /// Checks if force latching should occur via trigger press
    /// </summary>
    /// <returns>
    /// True if either controller's primary index trigger is pressed, false otherwise
    /// </returns>
    public bool ShouldForceLatch()
    {
        return OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch) || 
               OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);
    }

    /// <summary>
    /// Determines if wrench should unlatch based on swing count
    /// </summary>
    /// <returns>
    /// True if 3 or more swings detected (2+ direction changes), false otherwise
    /// </returns>
    public bool ShouldUnlatch()
    {
        return swingCount >= 3; // 3 swings (2+ direction changes)
    }
    /// <summary>
    /// Resets the swing count to zero
    /// Called when wrench is released or when swing detection is reset
    /// </summary>
    void ResetSwingCount()
    {
        swingCount = 0;
    }

    /// <summary>
    /// Detects swing gestures for unlatching
    /// Tracks rotation changes and counts direction reversals
    /// Resets count if time between swings exceeds shakeTimeWindow
    /// </summary>
    private void CheckForUnlatchSwing()
    {
        float currentRotation = transform.eulerAngles.y;
        float rotationDelta = Mathf.DeltaAngle(lastRotation, currentRotation); // Handles 360° wraparound
        float rotationMagnitude = Mathf.Abs(rotationDelta);

        // Debug.Log($"Current:{currentRotation} Delta: {rotationDelta}, Magnitude: {rotationMagnitude}");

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
