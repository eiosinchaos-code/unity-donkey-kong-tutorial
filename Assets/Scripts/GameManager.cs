using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-1)]
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private const int NUM_LEVELS = 2;

    [Header("TMP HUD & Pause UI")]
    [SerializeField] private TMP_Text playerNameText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text livesText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button stopGameButton;

    public int level { get; private set; } = 1;
    public int lives { get; private set; } = 3;
    public int score { get; private set; } = 0;
    public float elapsedTime { get; private set; } = 0f;
    public bool IsPaused { get; private set; } = false;

    private bool isEndingRun = false;
    private string nextSceneToLoad = KongSceneNames.Level1;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (resumeButton != null)
            resumeButton.onClick.AddListener(ResumeGame);

        if (stopGameButton != null)
            stopGameButton.onClick.AddListener(StopAndGoToExit);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        StartNewSession();
    }

    public void StartNewSession()
    {
        isEndingRun = false;
        IsPaused = false;
        Time.timeScale = 1f;

        score = 0;
        level = 1;
        lives = Mathf.Max(1, KongSessionData.StartingLives);
        elapsedTime = 0f;

        if (pausePanel != null)
            pausePanel.SetActive(false);

        RefreshHud();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Camera cam = Camera.main;
        if (cam != null)
            cam.cullingMask = ~0;

        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (scene.name == KongSceneNames.Level1)
            level = 1;
        else if (scene.name == KongSceneNames.Level2)
            level = 2;

        RefreshHud();
    }

    private void Update()
    {
        if (isEndingRun) return;

        string activeScene = SceneManager.GetActiveScene().name;
        bool inGameScene = activeScene == KongSceneNames.Level1 || activeScene == KongSceneNames.Level2;
        if (!inGameScene) return;

        if (Input.GetKeyDown(KeyCode.P))
        {
            if (IsPaused)
                ResumeGame();
            else
                PauseGame();
        }

        if (!IsPaused)
        {
            elapsedTime += Time.deltaTime;
            UpdateTimeHud();
        }
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void StopAndGoToExit()
    {
        if (isEndingRun) return;
        isEndingRun = true;

        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);

        StartCoroutine(SaveStatsAndLoadExitRoutine());
    }

    private void LoadLevel(int nextLevel)
    {
        level = nextLevel;
        RefreshHud();

        if (level > NUM_LEVELS)
        {
            StopAndGoToExit();
            return;
        }

        Camera camera = Camera.main;
        if (camera != null)
            camera.cullingMask = 0;

        nextSceneToLoad = level == 2 ? KongSceneNames.Level2 : KongSceneNames.Level1;
        Invoke(nameof(LoadTargetSceneDeferred), 0.5f);
    }

    private void LoadTargetSceneDeferred()
    {
        SceneManager.LoadScene(nextSceneToLoad);
    }

    public void LevelComplete()
    {
        if (isEndingRun) return;
        score += 1000;
        RefreshHud();
        LoadLevel(level + 1);
    }

    public void LevelFailed()
    {
        if (isEndingRun) return;
        lives--;
        RefreshHud();

        if (lives <= 0)
        {
            lives = 0;
            RefreshHud();
            StopAndGoToExit();
        }
        else
        {
            string currentScene = SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(currentScene);
        }
    }

    private IEnumerator SaveStatsAndLoadExitRoutine()
    {
        KongSessionData.LastScore = score;
        KongSessionData.LastLevel = level;
        KongSessionData.LastTime = elapsedTime;

        yield return KongDatabaseService.SubmitScore(
            KongSessionData.PlayerName,
            level,
            score,
            elapsedTime
        );

        SceneManager.LoadScene(KongSceneNames.Exit);
    }

    private void RefreshHud()
    {
        if (playerNameText != null)
            playerNameText.text = $"Player: {KongSessionData.PlayerName}";
        if (scoreText != null)
            scoreText.text = $"Score: {score}";
        if (levelText != null)
            levelText.text = $"Level: {level}";
        if (livesText != null)
            livesText.text = $"Lives: {lives}";

        UpdateTimeHud();
    }

    private void UpdateTimeHud()
    {
        if (timeText != null)
            timeText.text = $"Time: {elapsedTime:F1}s";
    }
}