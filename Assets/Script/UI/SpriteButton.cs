using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

//普通を押せるボタンにする。
//マウスが絵の上にある場合は玉の発射をできないようにする。
[RequireComponent(typeof(Collider2D))]
public class SpriteButton : MonoBehaviour
{
    [Tooltip("押されたときに呼ぶもの")]
    [SerializeField] private UnityEvent onClick;
    [Tooltip("マウスが乗った時の大きさの倍率。1なら変えない")]
    [SerializeField] private float hoverScale = 1.1f;
    [SerializeField] private float scaleSpeed = 12f;
    [Header("確認用")]
    [SerializeField] private bool logClicks = false;

    private Collider2D area;
    private Camera cam;
    private Vector3 baseScale;
    private bool hovering;

    private void Awake()
    {
        area = GetComponent<Collider2D>();
        baseScale = transform.localScale;
    }

    private void Update()
    {
        if (cam == null) cam = Camera.main;
        SetHovering(cam != null && IsMouseOver());

        //大きさを滑らかに変える。
        Vector3 target = baseScale * (hovering ? hoverScale : 1f);
        transform.localScale = Vector3.Lerp(transform.localScale, target,
        Mathf.Clamp01(Time.unscaledDeltaTime * scaleSpeed));

        if (hovering && Input.GetMouseButtonDown(0))
        {
            if (logClicks) Debug.Log($"[SpriteButton]クリック:{name}");
            onClick?.Invoke();
        }
    }

    //マウスが絵の上にあるか。画面にUIパネルなどがあれば押せない。
    private bool IsMouseOver()
    {
        var eventSystem = EventSystem.current;
        if (eventSystem != null && eventSystem.IsPointerOverGameObject()) return false;

        Vector3 world = cam.ScreenToWorldPoint(Input.mousePosition);
        return area.OverlapPoint(world);
    }

    //乗っている間は、玉の発射を止める。
    private void SetHovering(bool value)
    {
        if (hovering == value) return;
        hovering = value;
        InputGuard.SetBlocked(this, value);
    }

    private void Osable()
    {
        SetHovering(false);
        transform.localScale = baseScale;
    }
}