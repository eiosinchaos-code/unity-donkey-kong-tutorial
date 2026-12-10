using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PreferencesUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private Slider barrelSpeedSlider;
    [SerializeField] private TMP_Text barrelSpeedValueText;

    [SerializeField] private Slider minSpawnSlider;
    [SerializeField] private Slider maxSpawnSlider;
    [SerializeField] private TMP_Text spawnRangeValueText;

    [SerializeField] private TMP_Dropdown livesDropdown;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button backToIntroButton;

    private readonly int[] liveOptions = { 1, 2, 3, 5 };

    private void Start()
    {
        Time.timeScale = 1f;

        if (nameInput != null)
            nameInput.text = KongSessionData.PlayerName;

        if (barrelSpeedSlider != null)
        {
            barrelSpeedSlider.minValue = 0.5f;
            barrelSpeedSlider.maxValue = 5f;
            barrelSpeedSlider.value = KongSessionData.BarrelSpeed;
            barrelSpeedSlider.onValueChanged.AddListener(_ => RefreshLabels());
        }

        if (minSpawnSlider != null)
        {
            minSpawnSlider.minValue = 0.5f;
            minSpawnSlider.maxValue = 6f;
            minSpawnSlider.value = KongSessionData.MinBarrelTime;
            minSpawnSlider.onValueChanged.AddListener(_ => RefreshLabels());
        }

        if (maxSpawnSlider != null)
        {
            maxSpawnSlider.minValue = 1f;
            maxSpawnSlider.maxValue = 8f;
            maxSpawnSlider.value = KongSessionData.MaxBarrelTime;
            maxSpawnSlider.onValueChanged.AddListener(_ => RefreshLabels());
        }

        if (livesDropdown != null)
        {
            livesDropdown.ClearOptions();
            List<string> options = new List<string>();
            int defaultIndex = 2; // 3 lives

            for (int i = 0; i < liveOptions.Length; i++)
            {
                options.Add(liveOptions[i].ToString());
                if (liveOptions[i] == KongSessionData.StartingLives)
                    defaultIndex = i;
            }

            livesDropdown.AddOptions(options);
            livesDropdown.value = defaultIndex;
            livesDropdown.RefreshShownValue();
        }

        RefreshLabels();

        if (startGameButton != null)
            startGameButton.onClick.AddListener(ApplyAndStartGame);

        if (backToIntroButton != null)
            backToIntroButton.onClick.AddListener(() => SceneManager.LoadScene(KongSceneNames.Intro));
    }

    private void RefreshLabels()
    {
        if (barrelSpeedSlider != null && barrelSpeedValueText != null)
            barrelSpeedValueText.text = $"{barrelSpeedSlider.value:F1}";

        if (minSpawnSlider != null && maxSpawnSlider != null && spawnRangeValueText != null)
        {
            float minVal = minSpawnSlider.value;
            float maxVal = Mathf.Max(minVal, maxSpawnSlider.value);
            spawnRangeValueText.text = $"{minVal:F1}s - {maxVal:F1}s";
        }
    }

    private void ApplyAndStartGame()
    {
        string chosenName = (nameInput != null && !string.IsNullOrWhiteSpace(nameInput.text))
            ? nameInput.text.Trim()
            : "Player";

        float speed = barrelSpeedSlider != null ? barrelSpeedSlider.value : 1f;
        float minTime = minSpawnSlider != null ? minSpawnSlider.value : 2f;
        float maxTime = maxSpawnSlider != null ? Mathf.Max(minTime, maxSpawnSlider.value) : 4f;

        int lives = 3;
        if (livesDropdown != null && livesDropdown.value >= 0 && livesDropdown.value < liveOptions.Length)
            lives = liveOptions[livesDropdown.value];

        KongSessionData.PlayerName = chosenName;
        KongSessionData.BarrelSpeed = speed;
        KongSessionData.MinBarrelTime = minTime;
        KongSessionData.MaxBarrelTime = maxTime;
        KongSessionData.StartingLives = lives;

        if (GameManager.Instance != null)
            GameManager.Instance.StartNewSession();

        SceneManager.LoadScene(KongSceneNames.Level1);
    }
}