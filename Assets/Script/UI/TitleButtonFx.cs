using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>カーソルが重なっている間だけ、ボタンを拡大して色を変える。</summary>
public class TitleButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private float selectedScale = 1.08f;

    [Header("カーソルが重なったときの色(上下のグラデーション)")]
    [SerializeField] private Color topColor = new Color(0.55f, 1f, 0.35f);
    [SerializeField] private Color bottomColor = new Color(0.05f, 0.75f, 0.55f);
    [SerializeField] private float fadeTime = 0.25f;   // 色が変わりきるまでの秒数

    private bool hovered;
    private Button button;
    private Image image;
    private Material material;
    private float blend;

    private void Awake()
    {
        image = GetComponent<Image>();
        button = GetComponent<Button>();

        // 紫の部分だけを塗り替えるシェーダー。ボタンごとに別のマテリアルにする
        Shader shader = Resources.Load<Shader>("TitleButtonRecolor");
        if (shader != null) image.material = material = new Material(shader);
        else Debug.LogWarning("TitleButtonRecolor.shader が Resources フォルダにありません。");
    }

    public void OnPointerEnter(PointerEventData e) => hovered = true;
    public void OnPointerExit(PointerEventData e) => hovered = false;

    private void OnDisable()
    {
        hovered = false;
        transform.localScale = Vector3.one;
        blend = 0f;
        if (material != null) material.SetFloat("_Blend", 0f);
    }

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    private void Update()
    {
        bool active = hovered && button.IsInteractable();

        // 設定画面で timeScale が 0 になっても動くように unscaled を使う
        Vector3 target = Vector3.one * (active ? selectedScale : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, target, Time.unscaledDeltaTime * 12f);

        if (material != null)
        {
            blend = Mathf.MoveTowards(blend, active ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(fadeTime, 0.01f));
            material.SetColor("_TopColor", topColor);
            material.SetColor("_BottomColor", bottomColor);
            material.SetFloat("_Blend", Mathf.SmoothStep(0f, 1f, blend));
        }
    }
}