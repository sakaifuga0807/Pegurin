using System;
using UnityEngine;
using UnityEngine.UI;

//報酬の候補1つぶん(四角い枠)。タップされたことを、報酬画面に伝える。
public class RewardOptionView : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image iconImage;
    [Tooltip("選択中に出す緑の枠。")]
    [SerializeField] private GameObject highlight;
    [Tooltip("画像が未設定のときに出す仮の画像。")]
    [SerializeField] private Sprite placeholderIcon;
    [Header("選択中の見た目")]
    [Tooltip("枠の背景。選択中に色を変える。空ならこのオブジェクトのImageを使う")]
    [SerializeField] private Image frameImage;
    [SerializeField] private Color normalColor = new Color(0.16f, 0.16f, 0.20f, 0.9f);
    [SerializeField] private Color selectedColor = new Color(0.31f, 0.78f, 0.39f, 1f);

    public string Title { get; private set; }
    public string Description { get; private set; }

    private Action<RewardOptionView> onClicked;

    private void Awake()
    {
        if (button == null) button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(OnClick);
        if (frameImage == null) frameImage = GetComponent<Image>();
    }

    //中身を入れて、表示する。
    public void Setup(Sprite icon, string title, string description, Action<RewardOptionView> clicked)
    {
        iconImage.sprite = icon != null ? icon : placeholderIcon;
        Title = title;
        Description = description;
        onClicked = clicked;
        SetSelected(false);
        gameObject.SetActive(true);
    }

    //選択中の緑の枠を出す・消す。
    public void SetSelected(bool selected)
    {
        if (highlight != null) highlight.SetActive(selected);
        if (frameImage != null) frameImage.color = selected ? selectedColor : normalColor;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void OnClick()
    {
        Debug.Log($"[RewardOption] クリック：{name}（行き先あり={onClicked != null}）");
        onClicked?.Invoke(this);
    }
}