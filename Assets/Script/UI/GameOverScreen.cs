using UnityEngine;
using UnityEngine.UI;

public class GameOverScreen : MonoBehaviour
{
    [SerializeField] private RunManager runManager;
    [SerializeField] private GameObject panel; // GameOver（子）をセット
    [SerializeField] private Button retryButton;
    [SerializeField] private Button titleButton;

    private void Awake()
    {
        Hide();

        if (retryButton != null && runManager != null)
            retryButton.onClick.AddListener(runManager.RestartRun);

        if (titleButton != null && runManager != null)
            titleButton.onClick.AddListener(runManager.ReturnToTitle);
    }

    private void OnEnable()
    {
        if (runManager == null) return;
        runManager.OnRunGameOver += Show;
        runManager.OnRunStarted += Hide;
        runManager.OnReturnedToTitle += Hide;
    }

    private void OnDisable()
    {
        if (runManager == null) return;
        runManager.OnRunGameOver -= Show;
        runManager.OnRunStarted -= Hide;
        runManager.OnReturnedToTitle -= Hide;
    }

    public void Show()
    {
        SetActiveAll(true);
    }

    public void Hide()
    {
        SetActiveAll(false);
    }

    private void SetActiveAll(bool active)
    {
        if (panel != null) panel.SetActive(active);
        if (retryButton != null) retryButton.gameObject.SetActive(active);
        if (titleButton != null) titleButton.gameObject.SetActive(active);
    }
}