using System.Collections;
using UnityEngine;

/// <summary>
/// Controls the behavior of a wrench tool in VR/AR environment
/// Handles latching/unlatching mechanics, swing input, and bolt interaction
/// </summary>
public class WrenchController : MonoBehaviour
{
    /// <summary>
    /// The bolt GameObject this wrench interacts with
    /// </summary>
    public GameObject bolt;
    public CollideDetector wrenchHead;
    
    /// <summary>
    /// Transform representing the bolt's head position
    /// </summary>
    public Transform BoltHead;
    
    /// <summary>
    /// Transform representing the center of the wrench handle
    /// Used for swing calculations
    /// </summary>
    public Transform handleCenter;

    /// <summary>
    /// Distance the bolt moves per full rotation (360 degrees)
    /// Automatically calculated based on bolt height
    /// </summary>
    [SerializeField] private float threadingDistance = 0.05f;
    
    /// <summary>
    /// Whether the wrench is currently being grabbed by the user.
    /// The SeriealizedFields permits monitoring the variable from the Editor Inspector.
    /// </summary>
    [SerializeField] bool IsGrabbing;
    
    /// <summary>
    /// Maximum distance for latching to a bolt
    /// </summary>
    public float latchDistance = 0.3f;
    
    /// <summary>
    /// Speed multiplier for wrench swing rotation
    /// </summary>
    public float swingSpeed = 5f;
    
    /// <summary>
    /// Minimum Y position for bolt movement
    /// </summary>
    public float minY = 0.5f;
    
    /// <summary>
    /// Maximum Y position for bolt movement
    /// </summary>
    public float maxY = 0.75f;

    /// <summary>
    /// Whether the wrench is currently latched to a bolt
    /// </summary>
    [SerializeField]
    private bool isLatched = false;
    private float boltRotationAngle = 0f;
    private Vector3 lastWrenchDirection;

    public GameObject WrenchBody;

    /// <summary>
    /// Rigidbody component of the wrench for physics interactions
    /// </summary>
    private Rigidbody rb;

    /// <summary>
    /// Grace period after unlatching to prevent immediate re-latching
    /// </summary>
    [SerializeField] private float unlatchGracePeriod = 5f;

    /// <summary>
    /// Timestamp when the unlatch grace period ends
    /// </summary>
    private float unlatchCooldownEndTime = 0f;

    /// <summary>
    /// Read-only property indicating if wrench is latched
    /// </summary>
    public bool IsLatchedState => isLatched;

    /// <summary>
    /// Initializes wrench settings and components
    /// Calculates threading distance based on bolt height
    /// Sets up rigidbody constraints and initial state
    /// </summary>
    public void Initialize()
    {
        MeshFilter boltMesh = bolt.GetComponentInChildren<MeshFilter>();
        if (boltMesh != null && boltMesh.sharedMesh != null)
        {
            float boltHeight = boltMesh.sharedMesh.bounds.size.y * bolt.transform.localScale.y;
            threadingDistance = boltHeight / 600f;
            Debug.Log($"Bolt Height: {boltHeight}, Threading Distance: {threadingDistance}");
        }
        else
        {
            Debug.LogWarning("No MeshFilter found in bolt hierarchy; using default threadingDistance = 0.05");
        }
        BoltHead = bolt.transform.FindChildRecursive("Head");

        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.None;
        
        lastWrenchDirection = (handleCenter.position - BoltHead.position).normalized;

        wrenchHead.OnCollisionEnter += HandleWretchCollision;

        Unlatch(); // Start state
    }

    /// <summary>
    ///   When the wrench head hit something 
    /// </summary>
    /// <param name="collider">the object hits the wrentch</param>
    void HandleWretchCollision(Collider collider)
    {
        if (collider.name == "BoltHead")
        {
            LatchToBolt();
        }
    }

    /// <summary>
    /// Updates wrench state based on input
    /// Handles latching/unlatching and swing mechanics
    /// </summary>
    /// <param name="input">Input implementation providing swing and grab states</param>
    public void UpdateWrench(ISwingInput input)
    {
        if (input.ShouldForceLatch())
        {
            if (!isLatched)
            {
                LatchToBolt();
            }
            else
            {
                Debug.Log("Unlatched via toggle");
                Unlatch();
            }
        }
        else if (isLatched && input.ShouldUnlatch())
        {
            Debug.Log("Unlatched via swing gesture");
            Unlatch();
        }
        else
        {
            IsGrabbing = input.IsGrabbing();

            if (input.IsGrabbing())
            {
                // if (!isLatched && input.ShouldLatch(transform.position, BoltHead.position, latchDistance) && Time.time >= unlatchCooldownEndTime)
                // {
                //     Debug.Log("+++++> Latching to bolt");
                //     LatchToBolt();
                // }

                if (isLatched)
                {
                    float swingDelta = input.GetSwingDelta();
                    SwingWrench(swingDelta);
                }
                else
                {
                    MoveWrenchFreely();
                }
            }
        }
    }

    /// <summary>
    /// Allows free movement of wrench when not latched
    /// Freezes X and Z rotation while allowing Y rotation
    /// Maintains wrench orientation while allowing movement
    /// </summary>
    private void MoveWrenchFreely()
    {
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    /// <summary>
    /// Unlatches wrench from bolt
    /// Resets constraints and starts unlatch grace period
    /// </summary>
    void Unlatch()
    {
        isLatched = false;
        InputManager.instance.ToggleLatchState(isLatched: false);
        WrenchBody.transform.SetParent(InputManager.instance.UnlatchedState.transform);
        MoveWrenchFreely();
        unlatchCooldownEndTime = Time.time + unlatchGracePeriod;
    }

    /// <summary>
    /// Coroutine to delay execution of an action
    /// </summary>
    /// <param name="delay">Time in seconds to wait before executing action</param>
    /// <param name="action">Action to execute after delay</param>
    /// <returns>IEnumerator for coroutine execution</returns>
    IEnumerator DelayActivate(float delay, System.Action action)
    {
        yield return new WaitForSeconds(delay);
        action();
    }

    /// <summary>
    /// Latches wrench to bolt
    /// Sets position constraints and parent transform
    /// </summary>
    private void LatchToBolt()
    {
        isLatched = true;
        InputManager.instance.ToggleLatchState(isLatched: true);
        WrenchBody.transform.SetParent(InputManager.instance.LatchedState.transform);
        Debug.Log("Latched state activated");

        StartCoroutine(DelayActivate(0.2f, () =>
        {
            transform.position = BoltHead.position;
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            lastWrenchDirection = (handleCenter.position - bolt.transform.position).normalized;
            rb.constraints = RigidbodyConstraints.FreezePosition | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            Debug.Log("Latched to bolt - Position locked, transformer enabled");
        }
        ));
    }

    /// <summary>
    /// Handles wrench swing mechanics when latched
    /// Rotates bolt and adjusts its position based on swing input
    /// </summary>
    /// <param name="swingDelta">Amount of swing input in degrees (positive = counter-clockwise, negative = clockwise)</param>
    private void SwingWrench(float swingDelta)
    {
        if (bolt.transform.position.y <= minY + 0.001f && swingDelta < 0)
        {
            // Debug.Log("Bolt fully tightened; cannot turn clockwise further");
            return;
        }

        if (!InputManager.instance.useOculusInput) // Editor only
        {
            float rotationAmount = -swingDelta * swingSpeed * Time.deltaTime;
            transform.RotateAround(bolt.transform.position, Vector3.up, rotationAmount);
        }

        Vector3 currentWrenchDirection = (handleCenter.position - BoltHead.position).normalized;
        float angleChange = Vector3.SignedAngle(lastWrenchDirection, currentWrenchDirection, Vector3.up);

        boltRotationAngle += angleChange;
        bolt.transform.localRotation = Quaternion.Euler(0f, boltRotationAngle, 0f);

        float yChange = -(angleChange / 360f) * threadingDistance;
        Vector3 newBoltPosition = bolt.transform.position + Vector3.up * yChange;
        newBoltPosition.y = Mathf.Clamp(newBoltPosition.y, minY, maxY);
        bolt.transform.position = newBoltPosition;

        Vector3 wrenchPosition = transform.position;
        wrenchPosition.y = BoltHead.position.y;
        transform.position = wrenchPosition;

        lastWrenchDirection = currentWrenchDirection;

        if (boltRotationAngle > 360f)
        {
            boltRotationAngle = 360f;
        }
        else if (boltRotationAngle < -360f)
        {
            boltRotationAngle = -360f;
        }
    }
}
