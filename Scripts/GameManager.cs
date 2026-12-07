using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [Header("Score & Status")]
    public int score = 0;
    public TextMeshProUGUI scoreText;

    [Header("Level Progression Architecture")]
    [Tooltip("List of progressive difficulty levels. If empty, default progressive levels will be generated.")]
    public List<LevelData> levels = new List<LevelData>();
    public int currentLevelIndex = 0;
    public int wordsCompletedInLevel = 0;

    [Header("Current Word State")]
    public string currentTargetWord = "CAT";
    public int currentLetterSequenceIndex = 0; // Index of the next required letter in targetWord
    private List<string> remainingWordsInCurrentLevel = new List<string>();

    [Header("Core Rules & Penalty Values")]
    [Tooltip("Catching a letter out of order or not in the word deducts 1 Life immediately.")]
    public bool wrongLetterLosesLife = true;
    public int wrongLetterPenaltyScore = 10;
    public int correctLetterScore = 10;
    public int wordCompletedBonus = 50;
    public int missedGems = 0;
    public int maxMisses = 3;

    [Header("UI Styling")]
    [Tooltip("Font size percentage for collected letters in the UI.")]
    [Range(50, 120)]
    public int collectedLetterSizePercent = 85;

    [Header("UI Text References")]
    [Tooltip("Main target word display showing collected vs active vs upcoming letters.")]
    public TextMeshProUGUI wordText;
    [Tooltip("Displays remaining misses or lives (e.g., Lives: ♥♥♥ (3/3)).")]
    public TextMeshProUGUI livesText;
    [Tooltip("Displays current level name (e.g., LEVEL 1: ROOKIE SPELLER).")]
    public TextMeshProUGUI levelText;
    [Tooltip("Shown when max misses is reached.")]
    public TextMeshProUGUI gameOverText;
    [Tooltip("Optional banner for word completion.")]
    public TextMeshProUGUI wordCompleteText;

    [Header("UI Panels")]
    public GameObject levelCompletePanel;
    public TextMeshProUGUI levelCompleteMessageText;
    public GameObject victoryPanel;
    public TextMeshProUGUI victoryScoreText;
    public TextMeshProUGUI victoryActionText;
    public GameObject gameOverPanel;
    public TextMeshProUGUI gameOverScoreText;
    public TextMeshProUGUI gameOverActionText;

    [Header("Actor References")]
    public PlayerController player;
    public Spawner spawner;

    // Active runtime level parameters
    private LevelData activeLevel;
    private bool isLevelTransitioning = false;

    void Awake()
    {
        instance = this;

        if (player == null) player = FindObjectOfType<PlayerController>();
        if (spawner == null) spawner = FindObjectOfType<Spawner>();

        EnsureDefaultLevels();
        ConfigureTextComponents();
    }

    void Start()
    {
        Time.timeScale = 1f;

        HideAllPanels();
        StartLevel(currentLevelIndex);
    }

    void Update()
    {
        // Allow pressing Escape to quickly return to Main Menu from any state
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            GoToMainMenu();
            return;
        }

        // Quick restart / retry inputs during GameOver or Victory screens
        if (gameOverPanel != null && gameOverPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                RetryCurrentLevel();
            }
        }
        else if (victoryPanel != null && victoryPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
            {
                RestartGame();
            }
        }
    }

    /// <summary>
    /// Creates a balanced default set of 3 progressive levels if no ScriptableObjects were assigned.
    /// </summary>
    void EnsureDefaultLevels()
    {
        if (levels != null && levels.Count > 0) return;

        levels = new List<LevelData>();

        // Level 1: 3-4 letters, relaxed speed ratio
        LevelData l1 = ScriptableObject.CreateInstance<LevelData>();
        l1.levelNumber = 1;
        l1.levelName = "Level 1 - Rookie Speller";
        l1.wordBank = new string[] { "CAT", "GEM", "BOX", "STAR", "GOLD", "PLAY" };
        l1.wordsToCompleteLevel = 2;
        l1.playerSpeed = 10.0f;
        l1.fallSpeed = 3.5f;
        l1.spawnInterval = 2.0f;
        l1.targetLetterChance = 0.55f;
        l1.maxConsecutiveDistractors = 2;
        l1.correctLetterScore = 10;
        l1.wordBonusScore = 50;
        l1.wrongLetterPenaltyScore = 5;
        levels.Add(l1);

        // Level 2: 5-6 letters, moderate speed ratio
        LevelData l2 = ScriptableObject.CreateInstance<LevelData>();
        l2.levelNumber = 2;
        l2.levelName = "Level 2 - Word Explorer";
        l2.wordBank = new string[] { "MAGIC", "PLANET", "SILVER", "WIZARD", "FOREST", "CASTLE" };
        l2.wordsToCompleteLevel = 2;
        l2.playerSpeed = 12.5f;
        l2.fallSpeed = 5.0f;
        l2.spawnInterval = 1.5f;
        l2.targetLetterChance = 0.50f;
        l2.maxConsecutiveDistractors = 2;
        l2.correctLetterScore = 15;
        l2.wordBonusScore = 75;
        l2.wrongLetterPenaltyScore = 10;
        levels.Add(l2);

        // Level 3: 7+ letters, fast & challenging
        LevelData l3 = ScriptableObject.CreateInstance<LevelData>();
        l3.levelNumber = 3;
        l3.levelName = "Level 3 - Master Speller";
        l3.wordBank = new string[] { "DIAMOND", "TREASURE", "UNIVERSE", "ADVENTURE", "CHAMPION" };
        l3.wordsToCompleteLevel = 3;
        l3.playerSpeed = 15.0f;
        l3.fallSpeed = 6.5f;
        l3.spawnInterval = 1.1f;
        l3.targetLetterChance = 0.45f;
        l3.maxConsecutiveDistractors = 2;
        l3.correctLetterScore = 20;
        l3.wordBonusScore = 100;
        l3.wrongLetterPenaltyScore = 15;
        levels.Add(l3);
    }

    /// <summary>
    /// Starts or initializes a specific level index with balanced actor parameters.
    /// </summary>
    public void StartLevel(int index)
    {
        if (index < 0 || index >= levels.Count)
        {
            TriggerVictory();
            return;
        }

        currentLevelIndex = index;
        activeLevel = levels[currentLevelIndex];
        wordsCompletedInLevel = 0;
        isLevelTransitioning = false;
        Time.timeScale = 1f;

        // Apply progressive speeds to player and spawner
        if (player != null)
        {
            player.SetSpeed(activeLevel.playerSpeed);
            player.ResetPosition();
        }

        if (spawner != null)
        {
            spawner.ClearActiveGems();
            spawner.SetLevelParameters(activeLevel.spawnInterval, activeLevel.fallSpeed, activeLevel.targetLetterChance, activeLevel.maxConsecutiveDistractors);
        }

        // Initialize word bank for this level
        remainingWordsInCurrentLevel = new List<string>(activeLevel.wordBank);
        PickNextWord();

        HideAllPanels();
        UpdateAllUI();
    }

    void PickNextWord()
    {
        if (remainingWordsInCurrentLevel.Count == 0)
        {
            remainingWordsInCurrentLevel = new List<string>(activeLevel.wordBank);
        }

        int randomIndex = Random.Range(0, remainingWordsInCurrentLevel.Count);
        currentTargetWord = remainingWordsInCurrentLevel[randomIndex].ToUpper();
        remainingWordsInCurrentLevel.RemoveAt(randomIndex);

        currentLetterSequenceIndex = 0;
        UpdateAllUI();
    }

    /// <summary>
    /// Returns the exact character the player MUST collect next according to sequential rules.
    /// </summary>
    public char GetActiveTargetLetter()
    {
        if (isLevelTransitioning || string.IsNullOrEmpty(currentTargetWord)) return '\0';

        if (currentLetterSequenceIndex < currentTargetWord.Length)
        {
            return currentTargetWord[currentLetterSequenceIndex];
        }

        return '\0';
    }

    /// <summary>
    /// Returns a random upcoming letter from the target word (used by spawner for preview excitement).
    /// </summary>
    public char GetRandomUpcomingWordLetter()
    {
        if (isLevelTransitioning || string.IsNullOrEmpty(currentTargetWord)) return '\0';

        if (currentLetterSequenceIndex + 1 < currentTargetWord.Length)
        {
            int index = Random.Range(currentLetterSequenceIndex + 1, currentTargetWord.Length);
            return currentTargetWord[index];
        }

        return '\0';
    }

    /// <summary>
    /// Core gameplay rule: Letters MUST be collected sequentially.
    /// Catching the exact active letter advances the sequence.
    /// Catching any other letter immediately deducts 1 Life and subtracts points.
    /// </summary>
    public void LetterCaught(char letter)
    {
        if (isLevelTransitioning) return;

        char upper = char.ToUpper(letter);
        char activeRequired = GetActiveTargetLetter();

        if (upper == activeRequired)
        {
            // Correct Sequential Letter Collected!
            score += (activeLevel != null) ? activeLevel.correctLetterScore : correctLetterScore;
            currentLetterSequenceIndex++;

            UpdateAllUI();

            // Check if current word is completed
            if (currentLetterSequenceIndex >= currentTargetWord.Length)
            {
                OnWordCompleted();
            }
        }
        else
        {
            // Wrong Letter Caught!
            int penalty = (activeLevel != null) ? activeLevel.wrongLetterPenaltyScore : wrongLetterPenaltyScore;
            score = Mathf.Max(0, score - penalty);

            if (wrongLetterLosesLife)
            {
                missedGems++;
                if (missedGems >= maxMisses)
                {
                    GameOver();
                    return;
                }
            }

            UpdateAllUI();
        }
    }

    /// <summary>
    /// Called when a crystal hits the ground.
    /// Letting non-target crystals hit the ground is harmless (rewards dodging).
    /// </summary>
    public void LetterMissed(char letter)
    {
        // No penalty for ground hits — this ensures the player can safely let distractors pass!
    }

    void OnWordCompleted()
    {
        score += (activeLevel != null) ? activeLevel.wordBonusScore : wordCompletedBonus;
        wordsCompletedInLevel++;

        UpdateAllUI();

        if (wordCompleteText != null)
        {
            wordCompleteText.text = $"WORD COMPLETED: {currentTargetWord}!";
            wordCompleteText.gameObject.SetActive(true);
            CancelInvoke(nameof(HideWordCompleteBanner));
            Invoke(nameof(HideWordCompleteBanner), 1.5f);
        }

        // Check if level quota is met
        int quota = (activeLevel != null) ? activeLevel.wordsToCompleteLevel : 3;
        if (wordsCompletedInLevel >= quota)
        {
            StartCoroutine(LevelCompleteSequence());
        }
        else
        {
            Invoke(nameof(PickNextWord), 0.6f);
        }
    }

    void HideWordCompleteBanner()
    {
        if (wordCompleteText != null)
        {
            wordCompleteText.gameObject.SetActive(false);
        }
    }

    IEnumerator LevelCompleteSequence()
    {
        isLevelTransitioning = true;
        if (spawner != null)
        {
            spawner.StopSpawning();
            spawner.ClearActiveGems();
        }

        if (levelCompletePanel != null)
        {
            if (levelCompleteMessageText != null)
            {
                levelCompleteMessageText.text = $"{activeLevel.levelName} Cleared!\nGet ready for next challenge...";
            }
            levelCompletePanel.SetActive(true);
        }

        yield return new WaitForSeconds(2.0f);

        if (levelCompletePanel != null)
        {
            levelCompletePanel.SetActive(false);
        }

        if (currentLevelIndex + 1 < levels.Count)
        {
            StartLevel(currentLevelIndex + 1);
        }
        else
        {
            TriggerVictory();
        }
    }

    void TriggerVictory()
    {
        isLevelTransitioning = true;
        Time.timeScale = 0f;

        if (spawner != null)
        {
            spawner.StopSpawning();
            spawner.ClearActiveGems();
        }

        if (victoryPanel != null)
        {
            if (victoryScoreText != null)
            {
                victoryScoreText.text = $"Final Score: {score}   |   All Levels Cleared!";
            }
            if (victoryActionText != null)
            {
                victoryActionText.text = "[ Press R or SPACE to Play Again ]       [ Press ESC for Main Menu ]";
            }
            victoryPanel.SetActive(true);
        }
        else if (gameOverText != null)
        {
            gameOverText.text = $"VICTORY! All Levels Cleared!\nFinal Score: {score}\n\n[ Press R to Play Again | ESC for Menu ]";
            gameOverText.gameObject.SetActive(true);
        }
    }

    public void GameOver()
    {
        Time.timeScale = 0f;
        if (spawner != null)
        {
            spawner.StopSpawning();
            spawner.ClearActiveGems();
        }

        UpdateAllUI();

        if (gameOverPanel != null)
        {
            if (gameOverScoreText != null)
            {
                gameOverScoreText.text = $"Final Score: {score}   |   Level Reached: {currentLevelIndex + 1}";
            }
            if (gameOverActionText != null)
            {
                gameOverActionText.text = "[ Press R or SPACE to Retry ]       [ Press ESC for Main Menu ]";
            }
            gameOverPanel.SetActive(true);
        }
        else if (gameOverText != null)
        {
            gameOverText.text = $"Game Over!\nScore: {score}\n\n[ Press R to Retry | ESC for Menu ]";
            gameOverText.gameObject.SetActive(true);
        }
    }

    // --- UI Layout & Formatting ---

    void ConfigureTextComponents()
    {
        if (scoreText != null)
        {
            scoreText.enableWordWrapping = false;
            scoreText.overflowMode = TextOverflowModes.Overflow;
        }

        if (wordText != null)
        {
            wordText.enableWordWrapping = false;
            wordText.overflowMode = TextOverflowModes.Overflow;
        }

        if (livesText != null)
        {
            livesText.enableWordWrapping = false;
        }

        if (levelText != null)
        {
            levelText.enableWordWrapping = false;
        }
    }

    public void UpdateAllUI()
    {
        UpdateScoreText();
        UpdateWordUI();
        UpdateLivesUI();
        UpdateLevelUI();
    }

    void UpdateScoreText()
    {
        if (scoreText != null)
        {
            // If separate wordText is not hooked up, compose unified top HUD
            if (wordText == null)
            {
                string lvlName = (activeLevel != null) ? $"Lv.{activeLevel.levelNumber}" : $"Lv.{currentLevelIndex + 1}";
                scoreText.text = $"{lvlName}   |   Word: {GetFormattedWordString()}   |   SCORE: {score}   |   {GetLivesString()}";
            }
            else
            {
                scoreText.text = $"SCORE: {score}";
            }
        }
    }

    void UpdateWordUI()
    {
        if (wordText != null)
        {
            wordText.text = GetFormattedWordString();
        }
    }

    void UpdateLivesUI()
    {
        if (livesText != null)
        {
            livesText.text = GetLivesString();
        }
    }

    void UpdateLevelUI()
    {
        if (levelText != null)
        {
            string lvlName = (activeLevel != null) ? activeLevel.levelName : $"Level {currentLevelIndex + 1}";
            int quota = (activeLevel != null) ? activeLevel.wordsToCompleteLevel : 3;

            if (scoreText == null)
            {
                levelText.text = $"{lvlName} ({wordsCompletedInLevel}/{quota})   |   SCORE: {score}";
            }
            else
            {
                levelText.text = $"{lvlName} ({wordsCompletedInLevel}/{quota})";
            }
        }
    }

    /// <summary>
    /// Requirement 6: Displays target word with rich visual differentiation:
    /// - Collected letters: Vibrant Green
    /// - Next required letter (active): Pulsing highlighted gold bracket [ X ]
    /// - Remaining upcoming letters: Subdued Gray
    /// </summary>
    public string GetFormattedWordString()
    {
        if (string.IsNullOrEmpty(currentTargetWord))
        {
            return "";
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder();

        for (int i = 0; i < currentTargetWord.Length; i++)
        {
            char c = currentTargetWord[i];

            if (i < currentLetterSequenceIndex)
            {
                // Already collected in exact sequence: Vibrant Green
                sb.Append($"<color=#00FF66><size={collectedLetterSizePercent}%><b>{c}</b></size></color> ");
            }
            else if (i == currentLetterSequenceIndex)
            {
                // Active Target letter required NEXT: Highlighted bracketed Gold
                sb.Append($"<color=#FFD700><size=115%><b>[ {c} ]</b></size></color> ");
            }
            else
            {
                // Remaining upcoming letters: Subdued Gray
                sb.Append($"<color=#777777>{c}</color> ");
            }
        }

        return $"<nobr>{sb.ToString().TrimEnd()}</nobr>";
    }

    string GetLivesString()
    {
        int remaining = Mathf.Max(0, maxMisses - missedGems);
        System.Text.StringBuilder hearts = new System.Text.StringBuilder();
        for (int i = 0; i < maxMisses; i++)
        {
            if (i < remaining)
            {
                hearts.Append("<color=#FF3366>♥ </color>");
            }
            else
            {
                hearts.Append("<color=#555555>♡ </color>");
            }
        }
        return $"LIVES: {hearts.ToString().TrimEnd()}  ({remaining}/{maxMisses})";
    }

    void HideAllPanels()
    {
        if (levelCompletePanel != null) levelCompletePanel.SetActive(false);
        if (victoryPanel != null) victoryPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        if (wordCompleteText != null) wordCompleteText.gameObject.SetActive(false);
    }

    // --- Scene & Navigation Flow ---

    public void RestartGame()
    {
        score = 0;
        missedGems = 0;
        StartLevel(0);
    }

    public void RetryCurrentLevel()
    {
        missedGems = 0;
        StartLevel(currentLevelIndex);
    }

    public void LoadNextLevel()
    {
        if (currentLevelIndex + 1 < levels.Count)
        {
            StartLevel(currentLevelIndex + 1);
        }
        else
        {
            TriggerVictory();
        }
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0); // scene2 (MainMenu)
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
