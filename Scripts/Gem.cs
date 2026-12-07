using UnityEngine;

// Gem.cs - legacy script kept for scene compatibility.
// The active letter-gem logic is in gem.cs (lowercase) which is attached to the Gem.prefab.
// This class is intentionally kept as a stub to avoid compile errors if old scene objects reference it.
public class Gem : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // Forward to the gem (lowercase) script if present, otherwise silently destroy
            gem gemScript = GetComponent<gem>();
            if (gemScript == null && GameManager.instance != null)
            {
                // Fallback: treat as a correct letter catch (safe default)
                GameManager.instance.LetterCaught('?');
            }

            Destroy(gameObject);
        }
        else if (collision.gameObject.CompareTag("Ground"))
        {
            Destroy(gameObject);
        }
    }
}
