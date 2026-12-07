using UnityEngine;
using TMPro;

public class gem : MonoBehaviour
{
    [Header("Letter Display")]
    public char letter = 'A';
    public TMP_Text letterText;

    [Header("Speed & Visuals")]
    [Tooltip("Downward falling speed.")]
    public float fallSpeed = 3.5f;

    [Tooltip("Font size of the letter on the falling crystal.")]
    public float fontSize = 4.5f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.freezeRotation = true;
            rb.useGravity = false; // Constant, mathematically controlled fall speed
        }

        EnsureTextComponent();
    }

    private void FixedUpdate()
    {
        // Maintain exact downward fall speed
        if (rb != null)
        {
            rb.velocity = new Vector3(0f, -fallSpeed, 0f);
        }
        else
        {
            transform.position += Vector3.down * (fallSpeed * Time.fixedDeltaTime);
        }

        // Safety fallback if ground collider missed
        if (transform.position.y < -7f)
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.LetterMissed(letter);
            }
            Destroy(gameObject);
        }
    }

    private void EnsureTextComponent()
    {
        if (letterText == null)
        {
            letterText = GetComponentInChildren<TMP_Text>();
        }

        // If no TMP text exists on the prefab, automatically create a 3D label
        if (letterText == null)
        {
            GameObject textObj = new GameObject("LetterLabel");
            textObj.transform.SetParent(transform, false);
            textObj.transform.localPosition = new Vector3(0f, 0f, -0.65f);

            TextMeshPro tmp = textObj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.fontStyle = FontStyles.Bold;

            letterText = tmp;
        }
        else
        {
            if (letterText is TextMeshPro tmp)
            {
                tmp.fontSize = fontSize;
            }
        }
    }

    /// <summary>
    /// Initializes the crystal with its assigned letter and level fall speed.
    /// </summary>
    public void Initialize(char newLetter, float speed)
    {
        letter = char.ToUpper(newLetter);
        fallSpeed = speed;

        EnsureTextComponent();

        if (letterText != null)
        {
            letterText.text = letter.ToString();
        }
    }

    /// <summary>
    /// Backward-compatible letter setter.
    /// </summary>
    public void SetLetter(char newLetter)
    {
        Initialize(newLetter, fallSpeed);
    }

    private void LateUpdate()
    {
        // Keep the letter text facing forward towards the camera
        if (letterText != null)
        {
            letterText.transform.rotation = Quaternion.identity;
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.LetterCaught(letter);
            }

            Destroy(gameObject);
        }
        else if (collision.gameObject.CompareTag("Ground"))
        {
            if (GameManager.instance != null)
            {
                GameManager.instance.LetterMissed(letter);
            }

            Destroy(gameObject);
        }
    }
}
