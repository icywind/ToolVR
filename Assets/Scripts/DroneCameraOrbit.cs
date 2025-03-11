using UnityEngine;
using UnityEngine.InputSystem;

public class DroneCameraOrbit : MonoBehaviour
{
    public Vector3 centerPoint = new Vector3(-0.025f, 1.666475f, 0.0082f);
    public float orbitRadius = 10f;
    public float orbitSpeed = 30f;

    private bool isOrbiting = true;
    private float currentAngle = 0f;

    public float FieldOfView = 50f;

    void Start()
    {
        // Set initial camera position and rotation as specified
        transform.position = new Vector3(-7.9f, 6.4f, -16.01f);
        transform.rotation = Quaternion.Euler(6.4f, 22.55f, 0f);

        // Set initial field of view
        Camera.main.fieldOfView = FieldOfView;
    }

    void Update()
    {
        // Toggle orbiting when 'z' key is pressed
        if (Keyboard.current.spaceKey.isPressed)
        {
            isOrbiting = !isOrbiting;
        }
        // Perform orbiting if enabled
        if (isOrbiting)
        {
            // Increment angle
            currentAngle += orbitSpeed * Time.deltaTime;

            // Calculate new position using trigonometry
            float x = centerPoint.x + Mathf.Cos(currentAngle * Mathf.Deg2Rad) * orbitRadius;
            float z = centerPoint.z + Mathf.Sin(currentAngle * Mathf.Deg2Rad) * orbitRadius;

            // Keep the same Y height as the center point
            transform.position = new Vector3(x, centerPoint.y, z);

            // Always look at the center point
            transform.LookAt(centerPoint);
        }
    }
}