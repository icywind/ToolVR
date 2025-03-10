using UnityEngine;

/// <summary>
///   Pass the collision triggering event to delegate
/// </summary>
public class CollideDetector : MonoBehaviour
{
    public System.Action<Collider> OnCollisionEnter;
    private void OnTriggerEnter(Collider other)
    {
        OnCollisionEnter?.Invoke(other);
    }

    void OnDestroy()
    {
        OnCollisionEnter = null;
    }
}