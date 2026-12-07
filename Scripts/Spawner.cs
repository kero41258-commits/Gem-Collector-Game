using UnityEngine;
using UnityEngine.Serialization;
using TMPro;

public class Spawner : MonoBehaviour
{
    [Header("Prefab & Spawning Area")]
    [FormerlySerializedAs("gemPrefab")]
    public GameObject letterPrefab;

    [FormerlySerializedAs("xRange")]
    public float xBound = 7.5f;

    [Header("Current Level Runtime Settings")]
    [FormerlySerializedAs("spawnInterval")]
    public float spawnRate = 2f;
    public float currentFallSpeed = 3.5f;

    [Range(0.2f, 1f)]
    public float targetLetterChance = 0.50f;
    public int maxConsecutiveDistractors = 2;

    private int consecutiveDistractorCount = 0;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    void Start()
    {
        StartSpawning();
    }

    /// <summary>
    /// Configures spawner parameters for the current difficulty level and restarts spawning.
    /// </summary>
    public void SetLevelParameters(float newSpawnRate, float newFallSpeed, float newTargetChance, int newMaxDistractors)
    {
        spawnRate = newSpawnRate;
        currentFallSpeed = newFallSpeed;
        targetLetterChance = newTargetChance;
        maxConsecutiveDistractors = newMaxDistractors;
        consecutiveDistractorCount = 0;

        RestartSpawning();
    }

    public void StartSpawning()
    {
        CancelInvoke(nameof(SpawnLetter));
        InvokeRepeating(nameof(SpawnLetter), 0.5f, Mathf.Max(0.5f, spawnRate));
    }

    public void StopSpawning()
    {
        CancelInvoke(nameof(SpawnLetter));
    }

    public void RestartSpawning()
    {
        StopSpawning();
        StartSpawning();
    }

    /// <summary>
    /// Destroys all current falling gems in the scene (used when clearing/resetting levels).
    /// </summary>
    public void ClearActiveGems()
    {
        gem[] activeGems = FindObjectsOfType<gem>();
        foreach (gem g in activeGems)
        {
            if (g != null)
            {
                Destroy(g.gameObject);
            }
        }
    }

    void SpawnLetter()
    {
        if (letterPrefab == null)
        {
            Debug.LogWarning("Spawner: No letterPrefab assigned!");
            return;
        }

        Vector3 spawnPos = new Vector3(Random.Range(-xBound, xBound), transform.position.y, 0f);
        GameObject spawnedLetter = Instantiate(letterPrefab, spawnPos, Quaternion.identity);

        char chosenChar = PickLetterSmartly();

        // Initialize gem with chosen letter and level falling speed
        gem gemScript = spawnedLetter.GetComponent<gem>();
        if (gemScript != null)
        {
            gemScript.Initialize(chosenChar, currentFallSpeed);
        }
        else
        {
            TMP_Text textComponent = spawnedLetter.GetComponentInChildren<TMP_Text>();
            if (textComponent != null)
            {
                textComponent.text = chosenChar.ToString();
            }
        }
    }

    /// <summary>
    /// Smart weighted selection that guarantees fair delivery of the needed letter
    /// without long waiting times (anti-starvation).
    /// </summary>
    char PickLetterSmartly()
    {
        if (GameManager.instance == null)
        {
            return Alphabet[Random.Range(0, Alphabet.Length)];
        }

        char activeNeeded = GameManager.instance.GetActiveTargetLetter();

        // If no active letter needed (word complete / transition), spawn distractor
        if (activeNeeded == '\0')
        {
            return Alphabet[Random.Range(0, Alphabet.Length)];
        }

        // Anti-starvation check: If too many non-target letters have spawned in a row, FORCE target letter
        if (consecutiveDistractorCount >= maxConsecutiveDistractors)
        {
            consecutiveDistractorCount = 0;
            return activeNeeded;
        }

        float roll = Random.value;

        // Base chance to spawn the active needed letter
        if (roll < targetLetterChance)
        {
            consecutiveDistractorCount = 0;
            return activeNeeded;
        }

        // Secondary chance: spawn another upcoming letter from the target word
        char upcomingLetter = GameManager.instance.GetRandomUpcomingWordLetter();
        if (upcomingLetter != '\0' && roll < (targetLetterChance + 0.20f))
        {
            consecutiveDistractorCount++;
            return upcomingLetter;
        }

        // Otherwise spawn a random distractor from the alphabet
        consecutiveDistractorCount++;
        char distractor = Alphabet[Random.Range(0, Alphabet.Length)];

        // Avoid accidental target match
        if (distractor == activeNeeded)
        {
            consecutiveDistractorCount = 0;
        }

        return distractor;
    }
}
