using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class IntroUI : MonoBehaviour
{
    [SerializeField] private TMP_Text instructionsText;
    [SerializeField] private Button preferencesButton;
    [SerializeField] private Button playDirectlyButton;

    private void Start()
    {
        Time.timeScale = 1f;

        if (instructionsText != null)
        {
            instructionsText.text =
                "DONKEY KONG - HOW TO PLAY\n\n" +
                "• Move Left / Right: A / D or Left / Right Arrow\n" +
                "• Climb Ladders: W / S or Up / Down Arrow\n" +
                "• Jump Over Barrels: Space (Jump)\n" +
                "• Pause / Resume: P\n" +
                "• Mouse: Click UI buttons to navigate menus or pause/stop during gameplay\n\n" +
                "Reach the top objective to clear each level (+1000 pts) and avoid barrels!";
        }

        if (preferencesButton != null)
            preferencesButton.onClick.AddListener(() => SceneManager.LoadScene(KongSceneNames.Preferences));

        if (playDirectlyButton != null)
            playDirectlyButton.onClick.AddListener(StartGameDirectly);
    }

    private void StartGameDirectly()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StartNewSession();

        SceneManager.LoadScene(KongSceneNames.Level1);
    }
}