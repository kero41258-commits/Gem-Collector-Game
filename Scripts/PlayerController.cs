using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [Tooltip("Current horizontal movement speed.")]
    public float speed = 10f;
    [Tooltip("Maximum horizontal boundary clamp.")]
    public float xBound = 7.5f;

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    /// <summary>
    /// Dynamically scales player speed as difficulty levels progress.
    /// </summary>
    public void SetSpeed(float newSpeed)
    {
        speed = newSpeed;
    }

    /// <summary>
    /// Resets the player box to the center of the play area.
    /// </summary>
    public void ResetPosition()
    {
        if (rb != null)
        {
            rb.velocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.position = new Vector3(0f, transform.position.y, transform.position.z);
        }
        else
        {
            transform.position = new Vector3(0f, transform.position.y, transform.position.z);
        }
    }

    void FixedUpdate()
    {
        float horizontalInput = Input.GetAxis("Horizontal");

        // Move using Rigidbody physics for smooth collision handling
        Vector3 moveDirection = new Vector3(horizontalInput, 0f, 0f) * speed * Time.fixedDeltaTime;
        rb.MovePosition(rb.position + moveDirection);

        // Clamp the player's horizontal position
        float clampedX = Mathf.Clamp(transform.position.x, -xBound, xBound);
        transform.position = new Vector3(clampedX, transform.position.y, transform.position.z);
    }
}
