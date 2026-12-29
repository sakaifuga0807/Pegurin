
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverButton : MonoBehaviour
{
    // リトライ

    public void Retry()
    {
        Time.timeScale = 1f;

        RunManager runManager =
            FindFirstObjectByType<RunManager>();

        if (runManager != null)
        {
            runManager.RestartRun();
        }
        else
        {
            Debug.LogError("RunManagerが見つかりません！");
        }
    }


    // タイトルに戻る
    public void ReturnTitle()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene("Title");
    }
}
