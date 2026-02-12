# Wrench Latching/Unlatching Architecture

## Proximity Detection System

The system uses **trigger-based collision detection** rather than distance checking:

```csharp
public class CollideDetector : MonoBehaviour
{
    public System.Action<Collider> OnCollisionEnter;
    private void OnTriggerEnter(Collider other)
    {
        OnCollisionEnter?.Invoke(other);
    }
}
```

## How It Works

### 1. Wrench Head Collider Setup
- A `CollideDetector` component is attached to the wrench head (the open-ended part)
- This has a trigger collider that detects when it overlaps with the bolt head
- The wrench head reference is stored in `WrenchController.wrenchHead`

### 2. Bolt Head Collider
- The bolt has a child GameObject named "BoltHead" with a collider
- When the wrench head trigger enters this collider, it fires an event

### 3. Latching Trigger

```csharp
void HandleWretchCollision(Collider collider)
{
    if (collider.name == "BoltHead")
    {
        LatchToBolt();
    }
}
```

### 4. Latching Process
- Switches to "Latched" state
- Toggles GameObject states (LatchedState active, UnlatchedState inactive)
- After 0.2s delay, snaps wrench to bolt position
- Freezes wrench position and X/Z rotation (only Y-axis rotation allowed)

### 5. Unlatching Mechanism
- Detects **shake gesture**: 3+ rapid swings within a time window
- Tracks rotation direction changes on Y-axis
- When threshold met, calls `Unlatch()`
- Implements 5-second grace period to prevent immediate re-latching

## State Management Architecture

The system uses a clever **dual GameObject pattern**:

- **UnlatchedState GameObject**: Active when wrench is free
  - Has `HandGrabInteractable` for free movement
  - Allows 6DOF (degrees of freedom) movement
  
- **LatchedState GameObject**: Active when wrench is on bolt
  - Has `OneGrabRotateTransformer` component
  - Constrains movement to Y-axis rotation only
  - Rigidbody position is frozen

```csharp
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
}
```

## Architecture Diagram

```
┌─────────────────────────────────────────────────────────────┐
│                      Wrench GameObject                      │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐       │
│  │ Wrench Head  │  │ Unlatched    │  │  Latched     │       │
│  │CollideDetector│ │ State        │  │  State       │       │
│  │              │  │ Free Movement│  │ Y-Axis Only  │       │
│  └──────┬───────┘  └──────────────┘  └──────────────┘       │
│         │                                                   │
│         └──────────────────┐                                │
│                            ▼                                │
│                   ┌──────────────────┐                      │
│                   │ WrenchController │                      │
│                   └──────────────────┘                      │
└─────────────────────────────────────────────────────────────┘
                            │
                            │ OnTriggerEnter
                            ▼
┌─────────────────────────────────────────────────────────────┐
│                       Bolt GameObject                       │
│                   ┌──────────────────┐                      │
│                   │    BoltHead      │                      │
│                   │ Trigger Collider │                      │
│                   └──────────────────┘                      │
└─────────────────────────────────────────────────────────────┘

┌─────────────────────────────────────────────────────────────┐
│                      Input System                           │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐       │
│  │ InputManager │  │ OculusInput  │  │  MouseInput  │       │
│  │              │  │ Shake Detect │  │ Shake Detect │       │
│  └──────────────┘  └──────────────┘  └──────────────┘       │
└─────────────────────────────────────────────────────────────┘
```

## Key Design Decisions

### 1. Why Trigger Colliders Instead of Distance Checking?
- More accurate spatial detection
- Leverages Unity's physics engine
- No need for continuous distance calculations
- Natural feel for VR interaction

### 2. Why Dual GameObject Pattern?
- Meta XR SDK components can't be easily toggled at runtime
- `OneGrabRotateTransformer` remains constrained even when disabled
- Solution: Two separate GameObjects with different component setups
- Only one is active at a time

### 3. Grace Period After Unlatching
- 5-second cooldown prevents accidental re-latching
- Gives user time to move wrench away from bolt
- Improves user experience

### 4. Shake Detection for Unlatching
- Natural gesture that doesn't interfere with tightening/loosening
- Requires 3+ swings (direction changes) within time window
- Works in both VR and Editor modes

## State Flow

```
[Free Movement] 
    ↓ (Wrench head collides with BoltHead)
[Latching Transition] (0.2s delay)
    ↓ (Snap to position, freeze constraints)
[Latched - Y-Axis Rotation Only]
    ↓ (Shake gesture detected)
[Unlatching]
    ↓ (5s grace period starts)
[Free Movement]
```

## Summary

This architecture solves the challenge of switching between free 6DOF movement and constrained rotational movement while maintaining compatibility with Meta's XR Interaction SDK. The trigger-based collision detection provides accurate proximity sensing, while the dual GameObject pattern enables seamless state transitions between different interaction modes.

