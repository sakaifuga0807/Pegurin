using TMPro;
using UnityEngine;
using UnityEngine.UI;

//オプション画面。音量(マスター・BGM・SE)の調整と、タイトルへ戻る。
//開いている間はゲームを止める(ポーズ)。ESCか、歯車(SpriteButtonのOnClickでToggle)で開閉する。
//このスクリプトは、常に有効なオブジェクトに付ける(画面本体のpanelは非表示になるため)。
public class OptionScreen : MonoBehaviour
{
    [Header("つなぐもの(空なら探す)")]
    [SerializeField] private AudioDirector audioDirector;
    [SerializeField] private RunManager runManager;

    [Header("画面の部品")]
    [Tooltip("画面本体。表示・非表示を切り替える。このスクリプトとは別のオブジェクトにする")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider seSlider;
    [Tooltip("スライダーの横の数字(0〜100)。なくてもよい")]
    [SerializeField] private TMP_Text masterValueText;
    [SerializeField] private TMP_Text bgmValueText;
    [SerializeField] private TMP_Text seValueText;
    [SerializeField] private Button closeButton;
    [SerializeField] private Button titleButton;
    [Tooltip("タイトルへ戻るボタンの文字")]
    [SerializeField] private TMP_Text titleButtonLabel;

    [Header("操作")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Escape;

    [Header("文言")]
    [SerializeField] private string titleLabel = "タイトルへ戻る";
    [SerializeField] private string titleConfirmLabel = "本当に戻る？";

    private bool isOpen;
    private bool confirmingTitle;
    private bool settingUp;     //スライダーの初期設定中は、変更の通知を無視する。

    public bool IsOpen => isOpen;

    private void Awake()
    {
        if (panel != null) panel.SetActive(false);

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(_ => OnVolumeChanged());
        if (bgmSlider != null) bgmSlider.onValueChanged.AddListener(_ => OnVolumeChanged());
        if (seSlider != null) seSlider.onValueChanged.AddListener(_ => OnVolumeChanged());
        if (closeButton != null) closeButton.onClick.AddListener(Close);
        if (titleButton != null) titleButton.onClick.AddListener(OnTitleClicked);
    }

    private void Start()
    {
        if (audioDirector == null) audioDirector = FindFirstObjectByType<AudioDirector>();
        if (runManager == null && BattleContext.Current != null) runManager = BattleContext.Current.RunManager;

        if (audioDirector == null) Debug.LogWarning("OptionScreen:AudioDirectorがありません。");
        if (runManager == null) Debug.LogWarning("OptionScreen:RunManagerがありません。");
    }

    private void Update()
    {
        if (!Input.GetKeyDown(toggleKey)) return;
        //タイトル中は、ESCで開けないようにする。ただ、開いてるときはESCでも閉じれる。
        if (!isOpen && runManager != null && !runManager.CanAbort) return;

        Toggle();
    }

    //歯車のSpriteButtonのOnClickから呼ぶ。
    public void Toggle()
    {
        if (isOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (isOpen) return;

        //報酬画面では、オプションを開かせない。
        if (runManager != null && runManager.Phase == RunPhase.Reward) return;

        isOpen = true;
        confirmingTitle = false;

        SyncSliders();
        UpdateTitleButton();
        if (panel != null) panel.SetActive(true);

        GameSpeed.SetPaused(true);
        InputGuard.SetBlocked(this, true);
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        confirmingTitle = false;

        SaveVolumes();
        if (panel != null) panel.SetActive(false);

        GameSpeed.SetPaused(false);
        InputGuard.SetBlocked(this, false);
    }

    //今の音量を、スライダーに映す。
    private void SyncSliders()
    {
        if (audioDirector == null) return;
        settingUp = true;
        SetupSlider(masterSlider, audioDirector.MasterVolume);
        SetupSlider(bgmSlider, audioDirector.BgmVolume);
        SetupSlider(seSlider, audioDirector.SeVolume);
        settingUp = false;
        RefreshValueTexts();
    }

    private static void SetupSlider(Slider slider, float value)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = value;
    }

    //スライダーが動いた。すぐ音量に反映する。
    private void OnVolumeChanged()
    {
        if (settingUp || audioDirector == null) return;
        if (masterSlider != null) audioDirector.SetMasterVolume(masterSlider.value);
        if (bgmSlider != null) audioDirector.SetBgmVolume(bgmSlider.value);
        if (seSlider != null) audioDirector.SetSeVolume(seSlider.value);
        RefreshValueTexts();
    }

    private void RefreshValueTexts()
    {
        SetPercent(masterValueText, masterSlider);
        SetPercent(bgmValueText, bgmSlider);
        SetPercent(seValueText, seSlider);
    }

    private static void SetPercent(TMP_Text text, Slider slider)
    {
        if (text == null || slider == null) return;
        text.text = Mathf.RoundToInt(slider.value * 100f).ToString();
    }

    private void SaveVolumes()
    {
        if (audioDirector == null) return;
        GameSettings.SaveVolumes(audioDirector.MasterVolume, audioDirector.BgmVolume, audioDirector.SeVolume);
    }

    //タイトルへ戻る。1回目は確認、2回目で戻る。
    private void OnTitleClicked()
    {
        if (runManager == null || !runManager.CanAbort) return;

        if (!confirmingTitle)
        {
            confirmingTitle = true;
            UpdateTitleButton();
            return;
        }

        confirmingTitle = false;
        Close();                        //先に画面を閉じて、ポーズを解除する。
        runManager.ReturnToTitle();
    }

    private void UpdateTitleButton()
    {
        if (titleButton != null) titleButton.interactable = runManager != null && runManager.CanAbort;
        if (titleButtonLabel != null) titleButtonLabel.text = confirmingTitle ? titleConfirmLabel : titleLabel;
    }

    private void OnApplicationQuit()
    {
        SaveVolumes();
    }

    private void OnDestroy()
    {
        InputGuard.SetBlocked(this, false);
    }
}