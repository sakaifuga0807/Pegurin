using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// タイトル画面。シーン遷移はせず、RunManager のフェーズ通知で表示を切り替える。
/// このコンポーネントは常にアクティブな TitleCanvas に付け、root だけを出し入れする。
/// </summary>
public class TitleScreen : MonoBehaviour
{
    [SerializeField] private RunManager runManager;
    [SerializeField] private OptionScreen optionScreen;
    [SerializeField] private GameObject root;
    [SerializeField] private CanvasGroup buttons;
    [SerializeField] private Button startButton;
    [SerializeField] private Button optionButton;
    [SerializeField] private Button exitButton;

    [Header("タイトル中だけ見えなくするもの(プレイヤーHPなど)")]
    [SerializeField] private GameObject[] hideOnTitle;

    private GameObject lastSelected;
    private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
    private readonly List<Graphic> hiddenGraphics = new List<Graphic>();

    private void Awake()
    {
        startButton.onClick.AddListener(runManager.StartRun);
        optionButton.onClick.AddListener(optionScreen.Open);
        exitButton.onClick.AddListener(Quit);
        runManager.OnRunStarted += Hide;
        runManager.OnReturnedToTitle += Show;
    }

    private void Start()
    {
        if (runManager.Phase == RunPhase.Title) Show();
        else Hide();
    }

    private void OnDestroy()
    {
        if (runManager == null) return;
        runManager.OnRunStarted -= Hide;
        runManager.OnReturnedToTitle -= Show;
    }

    private void Update()
    {
        if (!root.activeSelf || EventSystem.current == null) return;

        // 設定画面を開いている間は、キー操作で裏のボタンが押されないようにする
        buttons.interactable = !optionScreen.IsOpen;
        if (optionScreen.IsOpen) return;

        // 何もない所をクリックしても選択が消えないようにする
        GameObject current = EventSystem.current.currentSelectedGameObject;
        if (current != null && current.transform.IsChildOf(buttons.transform)) lastSelected = current;
        else EventSystem.current.SetSelectedGameObject(lastSelected != null ? lastSelected : startButton.gameObject);
    }

    private void Show()
    {
        root.SetActive(true);
        SetGameUiVisible(false);
        buttons.interactable = true;
        lastSelected = startButton.gameObject;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(lastSelected);
    }

    private void Hide()
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        root.SetActive(false);
        SetGameUiVisible(true);
    }

    // オブジェクトは止めずに描画だけを切る(HP更新などのスクリプトは動いたままになる)
    private void SetGameUiVisible(bool visible)
    {
        if (visible)
        {
            foreach (Renderer r in hiddenRenderers) if (r != null) r.enabled = true;
            foreach (Graphic g in hiddenGraphics) if (g != null) g.enabled = true;
            hiddenRenderers.Clear();
            hiddenGraphics.Clear();
            return;
        }

        if (hideOnTitle == null) return;
        foreach (GameObject target in hideOnTitle)
        {
            if (target == null) continue;
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>(true))
                if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            foreach (Graphic g in target.GetComponentsInChildren<Graphic>(true))
                if (g.enabled) { g.enabled = false; hiddenGraphics.Add(g); }
        }
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}