using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ExitUI : MonoBehaviour
{
    [SerializeField] private TMP_Text lastGameStatsText;
    [SerializeField] private TMP_Text topTenText;
    [SerializeField] private Button playAgainButton;
    [SerializeField] private Button exitGameButton;

    private void Start()
    {
        Time.timeScale = 1f;

        if (lastGameStatsText != null)
        {
            lastGameStatsText.text =
                "PAST GAME STATS\n" +
                $"Player: {KongSessionData.PlayerName}\n" +
                $"Score: {KongSessionData.LastScore}\n" +
                $"Level Reached: {KongSessionData.LastLevel}\n" +
                $"Time: {KongSessionData.LastTime:F2}s";
        }

        if (topTenText != null)
            topTenText.text = "TOP 10 LEADERBOARD\nLoading...";

        if (playAgainButton != null)
            playAgainButton.onClick.AddListener(PlayAgain);

        if (exitGameButton != null)
            exitGameButton.onClick.AddListener(ExitGame);

        StartCoroutine(LoadLeaderboardRoutine());
    }

    private IEnumerator LoadLeaderboardRoutine()
    {
        yield return new WaitForSeconds(0.25f);

        KongScoreEntry currentRun = new KongScoreEntry
        {
            name = KongSessionData.PlayerName,
            level = KongSessionData.LastLevel,
            score = KongSessionData.LastScore,
            time = KongSessionData.LastTime,
            isCurrentRun = true
        };

        yield return KongDatabaseService.FetchLeaderboard((success, entries, message) =>
        {
            if (topTenText == null) return;

            if (!success)
            {
                topTenText.text = $"TOP 10 LEADERBOARD\n(Could not load: {message})";
                return;
            }

            List<KongScoreEntry> topTen = KongDatabaseService.BuildTopTen(entries, currentRun);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("TOP 10 LEADERBOARD");

            for (int i = 0; i < topTen.Count; i++)
            {
                KongScoreEntry entry = topTen[i];
                string tag = entry.isCurrentRun ? "  <-- CURRENT GAME" : "";
                sb.AppendLine($"{i + 1}. {entry.name} | Score: {entry.score} | Lv: {entry.level} | Time: {entry.time:F2}s{tag}");
            }

            topTenText.text = sb.ToString();
        });
    }

    private void PlayAgain()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StartNewSession();

        SceneManager.LoadScene(KongSceneNames.Level1);
    }

    private void ExitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}