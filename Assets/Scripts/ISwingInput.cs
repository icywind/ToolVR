using UnityEngine;

/// <summary>
/// Interface for handling wrench input from various sources
/// (e.g., mouse, VR controllers, etc.)
/// </summary>
public interface ISwingInput
{
    /// <summary>
    /// Gets the current swing delta (rotation amount)
    /// </summary>
    /// <returns>Rotation delta in degrees (positive = clockwise, negative = counter-clockwise)</returns>
    float GetSwingDelta();

    /// <summary>
    /// Checks if wrench is currently being grabbed
    /// </summary>
    /// <returns>True if wrench is grabbed, false otherwise</returns>
    bool IsGrabbing();

    /// <summary>
    /// Checks if wrench should unlatch based on input gesture
    /// </summary>
    /// <returns>True if wrench should unlatch, false otherwise</returns>
    bool ShouldUnlatch();

    /// <summary>
    /// Checks for explicit latch gesture command from input
    /// </summary>
    /// <returns>True if manual latch command was received, false otherwise</returns>
    bool ShouldForceLatch();
}
