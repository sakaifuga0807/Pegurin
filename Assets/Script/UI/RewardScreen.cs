using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

//報酬画面。オーブ→パッシブの順に、1枚の画面の中身を入れ替えて選ばせる。
//このスクリプトは、常に有効なオブジェクトに付ける(画面本体のpanelは非表示になるため)。
public class RewardScreen : MonoBehaviour
{
    private enum Step { None, Orb, Passive }

    [Header("つなぐもの(空ならBattleContextから取る)")]
    [SerializeField] private RunManager runManager;

    [Header("画面の部品")]
    [Tooltip("画面本体。表示・非表示を切り替える。このスクリプトとは別のオブジェクトにする")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text healText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private Button confirmButton;
    [Tooltip("候補の枠。並べたい最大数(3つ)ぶん")]
    [SerializeField] private RewardOptionView[] optionViews;

    [Header("文言")]
    [SerializeField] private string orbTitle = "オーブを1つ選べ";
    [SerializeField] private string passiveTitle = "パッシブを1つ選べ";
    [SerializeField] private string noSelectionHint = "選んでください";

    private List<OrbData> orbs = new List<OrbData>();
    private List<PassiveEffect> passives = new List<PassiveEffect>();
    private Step step = Step.None;
    private RewardOptionView selected;

    private void Awake()
    {
        if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirm);
        if (panel != null) panel.SetActive(false);
    }

    private void Start()
    {
        if (runManager == null && BattleContext.Current != null) runManager = BattleContext.Current.RunManager;
        if (runManager == null)
        {
            Debug.LogWarning("RewardScreen:RunManagerがありません。");
            return;
        }

        runManager.OnRewardStarted += OnRewardStarted;
        runManager.OnRunStarted += Hide;
        runManager.OnReturnedToTitle += Hide;
        runManager.OnRunGameOver += Hide;
    }

    private void OnDestroy()
    {
        if (runManager == null) return;
        runManager.OnRewardStarted -= OnRewardStarted;
        runManager.OnRunStarted -= Hide;
        runManager.OnReturnedToTitle -= Hide;
        runManager.OnRunGameOver -= Hide;
    }

    //報酬が始まった。まずオーブ、なければパッシブ、どちらもなければ出さない。
    private void OnRewardStarted(List<OrbData> orbList, List<PassiveEffect> passiveList, int healed)
    {
        orbs = orbList ?? new List<OrbData>();
        passives = passiveList ?? new List<PassiveEffect>();
        if (healText != null) healText.text = healed > 0 ? $"HP +{healed}" : "";

        if (orbs.Count > 0) ShowOrbStep();
        else if (passives.Count > 0) ShowPassiveStep();
        else Hide();
    }

    private void ShowOrbStep()
    {
        step = Step.Orb;
        if (titleText != null) titleText.text = orbTitle;
        for (int i = 0; i < optionViews.Length; i++)
        {
            if (i < orbs.Count)
            {
                var orb = orbs[i];
                optionViews[i].Setup(orb.icon, orb.orbName, orb.description, OnOptionClicked);
            }
            else optionViews[i].Hide();
        }
        ResetSelection();
        if (panel != null) panel.SetActive(true);
    }

    private void ShowPassiveStep()
    {
        step = Step.Passive;
        if (titleText != null) titleText.text = passiveTitle;
        for (int i = 0; i < optionViews.Length; i++)
        {
            if (i < passives.Count)
            {
                var passive = passives[i];
                optionViews[i].Setup(passive.Icon, passive.PassiveName, passive.Description, OnOptionClicked);
            }
            else optionViews[i].Hide();
        }
        ResetSelection();
        if (panel != null) panel.SetActive(true);
    }

    //何も選んでいない状態に戻す。
    private void ResetSelection()
    {
        selected = null;
        if (descriptionText != null) descriptionText.text = noSelectionHint;
        if (confirmButton != null) confirmButton.interactable = false;
    }

    //候補がタップされた。緑の枠を移して、説明文を出す。
    private void OnOptionClicked(RewardOptionView view)
    {
        Debug.Log($"[RewardScreen] 選択：{view.Title}");
        selected = view;
        foreach (var option in optionViews) option.SetSelected(option == view);

        if (descriptionText != null)
        {
            descriptionText.text = string.IsNullOrEmpty(view.Description)
                ? view.Title
                : $"{view.Title}\n{view.Description}";
        }
        if (confirmButton != null) confirmButton.interactable = true;
    }

    //決定。選んだものをRunManagerに伝えて、次の画面へ進む。
    private void OnConfirm()
    {
        Debug.Log($"[RewardScreen] 決定：step={step}、選択中={(selected != null ? selected.Title : "なし")}");
        if (selected == null || runManager == null) return;
        int index = System.Array.IndexOf(optionViews, selected);
        if (index < 0) return;

        if (step == Step.Orb && index < orbs.Count)
        {
            runManager.SelectRewardOrb(orbs[index]);
            if (passives.Count > 0) ShowPassiveStep();
            else Hide();
        }
        else if (step == Step.Passive && index < passives.Count)
        {
            runManager.SelectRewardPassive(passives[index]);
            Hide();
        }
    }

    private void Hide()
    {
        step = Step.None;
        selected = null;
        if (panel != null) panel.SetActive(false);
    }
}