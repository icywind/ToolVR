# Tool VR

## Project Summary

This is a **Unity VR project** for Oculus Quest that provides an immersive wrench interaction experience.
<img src="Screenshots/EditorScreenshot.png" alt="Project Screenshot" width="640px">
### Core Functionality
- **Grab** a wrench using hand tracking
- **Latch** the wrench onto a bolt when positioned correctly
- **Tighten/Loosen** the bolt by rotating the wrench clockwise/counter-clockwise
- **Unlatch** by shaking the wrench

### Technical Stack
- **Unity 2022.3+** with Universal Render Pipeline (URP)
- **Meta XR Interaction SDK** (v72.0.0) for hand tracking
- **OpenXR Plugin** for VR support
- **Target Device:** Meta Oculus Quest 2+

### Architecture
The project uses a clean input abstraction pattern:
- `ISwingInput` interface abstracts input controls
- `OculusInput` - VR hand tracking implementation
- `MouseInput` - Editor testing implementation
- `WrenchController` - Core wrench logic (latching, rotation detection)
- `InputManager` - Dependency injection for input

Built in ~4 days as an XR programming exercise, with dual input support allowing quick iteration in the Unity Editor before testing on actual VR hardware.

## Setup

**Working environment:**

*   Unity Unity 2022.3 or higher
*   Meta Oculus Quest 2 or newer

### Project Import

Open the project, and Unity should load all the required packages automatically. The required packages are:

*   Meta XR Interaction SDK
*   OpenXR Plugin

After the project has loaded, do the following:

1.  Accept all the XR setting updates (Project Settings -> XR Plug-in Management).
<img src="Screenshots/ValidateXR.png" alt="Validate XR plugin settings" width="640px">
2.  Fix URP rendering (Windows -> Rendering -> Render Pipeline Converter).
    1.  Select "Rendering Settings" and "Material Upgrade."
    2.  Click “Convert Assets,” then click “Initialize And Convert.”


<img src="Screenshots/FixRendering.png" alt="Fix URP rendering settings" width="640px">

## Running the Project

### Oculus Quest

-   Use hand tracking in the gameplay. Ensure that the Quest device has this feature enabled.
-   **Grabbing:** Use your hand to grab the wrench and move it around.
-   **Latching:** When the open-ended wrench head gets close enough to the bolt's head, it should latch onto the bolt.
-   **Tightening:** Turn the wrench in a clockwise direction.
-   **Loosening:** Turn the wrench in a counter-clockwise direction.
-   **Unlatching:** Shake the wrench a few times to unlatch it.

### Unity Editor

The editor serves as a quick testing environment during project implementation. Ignore any OVR related warning in the Editor.

-   **Grabbing:** Use the mouse to grab the wrench and move it around.
-   **Latching:** When the open-ended wrench head gets close enough to the bolt's head, it should latch onto the bolt.
-   **Tightening:** Turn the wrench clockwise by holding the mouse button down and pressing A.
-   **Loosening:** Turn the wrench counter-clockwise by holding the mouse button down and pressing D.
-   **Unlatching:** Shake the wrench a few times to unlatch it.
-   **Other keys:**
    *   W: Move the wrench farther from the camera.
    *   S: Move the wrench closer to the camera.
    *   Z: Toggle latch and unlatch immediately (forced latch or unlatch).

## Implementation

**Core Requirements:**

1.  The wrench turns clockwise to tighten the bolt. This means the bolt should move down in the vertical direction while rotating clockwise.
2.  The wrench and the bolt should be tidally locked while turning.
3.  The bolt should stop moving down when the surface blocks its head.

**Unstated, but Preferred:**

4.  The bolt stops rising vertically when it is completely loose.
5.  The wrench can be freely moved around when it is not interacting with the bolt.

**Solutions:**

1.  The bolt should move vertically by a distance proportional to the rotation, defined by a "thread length." Provide a `threadingDistance` amount as the unit for this movement. Code snippet for the vertical movement:

    ```csharp
    float yChange = -(angleChange / 360f) * threadingDistance;
    Vector3 newBoltPosition = bolt.transform.position + Vector3.up * yChange;
    newBoltPosition.y = Mathf.Clamp(newBoltPosition.y, minY, maxY);
    bolt.transform.position = newBoltPosition;
    ```

2.  The tidal lock can be thought of as a synchronized rotation of the wrench and the bolt. We determine the amount of rotation of the wrench and apply that to the bolt's transform:

    ```csharp
    Vector3 currentWrenchDirection = (handleCenter.position - BoltHead.position).normalized;
    float angleChange = Vector3.SignedAngle(lastWrenchDirection, currentWrenchDirection, Vector3.up);

    boltRotationAngle += angleChange;
    bolt.transform.localRotation = Quaternion.Euler(0f, boltRotationAngle, 0f);
    ```

3. and 4: Add a threshold for how high/deep the bolt can go and clamp it. Note that a small delta is added to the comparison to improve floating-point comparison and visual consistency.

    ```csharp
    if (bolt.transform.position.y <= minY + 0.001f && swingDelta < 0)
    {
        return;
    }
    /// more code

    newBoltPosition.y = Mathf.Clamp(newBoltPosition.y, minY, maxY);
    ```

4. It is given as part of the hand interaction. Key components from the Meta SDK are:

    *   `HandGrabInteractable`
    *   `Grabbable`
    *   Appropriate setup using the Meta SDK prefab `OculusInteractionSampleRig`

Now it is determined that the wrench and bolt interaction could have two states:

    1.  **Latched:** When the wrench is latched to the bolt's head.
    2.  **Unlatched:** When the wrench is not latched to the bolt's head, i.e., the wrench's free movement state.

The "Latched" state further implies that the wrench should only have a swing movement to properly tighten or loosen the bolt.

This is achieved by leveraging the `OneGrabRotateTransformer` component to constrain the wrench to movement only on the Y-axis. Also, we use its Rigidbody to constrain the position, as if the wrench is locked on.

A problem in the implementation detail occurred: if we have the `OneGrabRotateTransformer` attached, the wrench will remain constrained even in the "Unlatched" state, even if it is disabled. We tried the "Inject Optional" method, but it did not work well. To get the implementation working, I created two state GameObjects to host the two different component setups. The `InputManager` class manages toggling between the two state objects to make use of the conditional components.

### Latching

If the wrench is being grabbed and it moves onto the bolt's head, it will enter the "Latched" state. The placement is detected using a collider located at the wrench's open-end head. It is set up to signal an "IsTriggered" event. The `WrenchController` registers a callback to this event and checks if it should go into the "Latched" state.

There is a short asynchronous transition to move the wrench to the latched position.

### Unlatching

Since the wrench is constrained to horizontal movement during the "Latched" state, we need a gesture to signal the intention to unlatch. The gesture is shaking the wrench left and right a few times. It is detected if more than three swings are recorded within a defined short time window. After unlatching from the bolt, the wrench can be freely moved around.

## Architecture
![Flowchart](diagram.svg)
See [architecture.md](architecture.md) for a detailed explanation of the architecture.

## Class Overview

### WrenchController

The `WrenchController` class controls the central logic of the wrench, including latching and unlatching actions. Several input parameters are configurable through the Inspector.

### InputManager

The `InputManager` is responsible for injecting input as a dependency into the `WrenchController`. The input is abstracted as the `ISwingInput` interface.

### ISwingInput

Interface declaration:

*   `IsGrabbing`: Is the wrench being grabbed?
*   `GetSwingDelta`: How much has the wrench rotated on the Y-axis?
*   `ShouldUnlatch`: Should the wrench unlatch?
*   `ShouldForceLatch`: Did the user force the latch to occur?

The implementation includes the `OculusInput` and `MouseInput` classes.

Note that `ShouldForceLatch` is provided as a cheat function for quick testing; it does not count as a natural movement. For `OculusInput`, it will require switching to a controller to pull the trigger button.

### OculusInput

The VR-specific implementation for implementing the `ISwingInput` interface.

### MouseInput

The Editor/Computer environment input.

## Project Conclusion

The project progressed in about four days, with the following stages:

1.  Environment setup, including Unity Editor/Oculus SDK and Simulator setup (10%).
2.  Technology exploration (20%):
    *   How the Interaction SDK works.
    *   Hand vs. controller control.
    *   Grabbable constraints.
    *   Other approaches, etc.
3.  Coding using mouse input (30%).
4.  Oculus implementation and testing (30%).
5.  Documentation and wrap-up (10%).

A note on other approaches: The current solution may not be perfect. A few things were tried along the way but not used:

*   **Joints:** It has real-life physics elements that could be leveraged. It could be used as a method to synchronize the wrench and bolt for tidal locking. However, within a time-boxed prototyping and test phase, this seemed to require a lot of tweaking and understanding. Since delivery is the first priority, I struke with existing knowledge. However, it may be worth investigating later to ensure it could be brought to good use in the future.
*   **Unlatching with natural movement:** Not impossible, but it could make wrench turning actions prone to errors and create a fluctuating user experience. So, using two states to manage the behavior is a better approach.

In summary, the project is a good exercise in XR programming, and there is more than one way to do things. The current solution meets the given requirements within the time constraint, and any feedback is welcome.
