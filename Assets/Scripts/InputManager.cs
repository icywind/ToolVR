using UnityEngine;

/// <summary>
/// Manages input system for wrench interaction, handling both VR (Oculus) and mouse input modes
/// </summary>
public class InputManager : MonoBehaviour
{
    /// <summary>
    /// Toggles between Oculus VR input and mouse input
    /// </summary>
    /// <remarks>
    /// Set to true for VR HMD usage, false for Editor mouse input
    /// </remarks>
    public bool useOculusInput = false;

    /// <summary>
    /// Reference to the WrenchController that handles wrench behavior
    /// </summary>
    [SerializeField]
    private WrenchController wrenchController;

    /// <summary>
    /// GameObject representing the unlatched wrench state
    /// </summary>
    public GameObject UnlatchedState;

    /// <summary>
    /// GameObject representing the latched wrench state
    /// </summary>
    public GameObject LatchedState;

    private ISwingInput swingInput;

    /// <summary>
    /// Singleton instance of InputManager
    /// </summary>
    public static InputManager instance;

    /// <summary>
    /// Initializes singleton instance
    /// </summary>
    void Awake()
    {
        instance = this;
    }

    /// <summary>
    /// Initializes input system based on platform and settings
    /// </summary>
    void Start()
    {
        wrenchController.Initialize();
#if UNITY_ANDROID && !UNITY_EDITOR
        useOculusInput = true;  // override in case forgotten to set before run the build
#endif
        if (useOculusInput)
        {
            swingInput = UnlatchedState.AddComponent<OculusInput>();
            LatchedState.AddComponent<OculusInput>();
        }
        else
        {
            swingInput = UnlatchedState.AddComponent<MouseInput>();
            LatchedState.AddComponent<MouseInput>();
        }
    }

    /// <summary>
    /// Switches between latched and unlatched input states
    /// </summary>
    /// <param name="isLatched">True to switch to latched state, false for unlatched</param>
    public void ToggleLatchState(bool isLatched)
    {
        if (isLatched) {
            LatchedState.SetActive(true);
            UnlatchedState.SetActive(false);
        }
        else {
            LatchedState.SetActive(false);
            UnlatchedState.SetActive(true);
        }
        swingInput = isLatched ? LatchedState.GetComponent<ISwingInput>() : UnlatchedState.GetComponent<ISwingInput>();
    }

    /// <summary>
    /// Updates wrench state based on current input
    /// </summary>
    void Update()
    {
        if (swingInput != null) {
            wrenchController.UpdateWrench(swingInput);
        }
    }
}
