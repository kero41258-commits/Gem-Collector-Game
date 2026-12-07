using System;
using UnityEngine;

[CreateAssetMenu(fileName = "NewLevelData", menuName = "WordGame/Level Data", order = 1)]
public class LevelData : ScriptableObject
{
    [Header("Level Information")]
    public string levelName = "Level 1: Rookie Speller";
    public int levelNumber = 1;

    [Header("Word Bank")]
    [Tooltip("Target words for this level. Level 1: 3-4 letters, Level 2: 5-6 letters, Level 3: 7+ letters.")]
    public string[] wordBank = new string[] { "CAT", "GEM", "BOX", "STAR", "GOLD", "PLAY" };

    [Tooltip("How many words must be successfully spelled to complete this level.")]
    public int wordsToCompleteLevel = 3;

    [Header("Speed & Mathematical Balancing")]
    [Tooltip("Movement speed of the player's box/container.")]
    public float playerSpeed = 10f;

    [Tooltip("Downward falling speed of crystals/letters (units/sec).")]
    public float fallSpeed = 3.5f;

    [Tooltip("Spawn interval in seconds between falling items.")]
    public float spawnInterval = 2.0f;

    [Header("Smart Spawner Tuning")]
    [Range(0.2f, 1f)]
    [Tooltip("Base probability that the next spawned item is the active needed letter.")]
    public float targetLetterChance = 0.50f;

    [Tooltip("Maximum non-target spawns allowed before forcing the active needed letter (prevents waiting).")]
    public int maxConsecutiveDistractors = 2;

    [Header("Scoring")]
    public int correctLetterScore = 10;
    public int wordBonusScore = 50;
    public int wrongLetterPenaltyScore = 5;
}
