using UnityEngine;

//背景を横に流す。同じ背景を2枚並べて、2枚目は左右反転にする（つなぎ目が目立たなくなる）。
public class BackgroundScroller : MonoBehaviour
{
    [Header("流す背景（同じ絵を2枚）")]
    [Tooltip("元の背景")]
    [SerializeField] private SpriteRenderer first;
    [Tooltip("位置と左右反転は、自動で設定される")]
    [SerializeField] private SpriteRenderer second;

    [Header("流し方")]
    [Tooltip("1秒に、背景の何枚分を流すか（0.6なら、約1.7秒で1枚分）")]
    [SerializeField] private float screensPerSecond = 0.6f;
    [Tooltip("動き出すとき、止まるときの、なめらかにする秒数")]
    [SerializeField] private float easeSeconds = 0.4f;

    private float width;
    private float originX;
    private float current;
    private bool scrolling;
    private float speedScale=1f;

    private void Awake()
    {
        width = first.bounds.size.x;
        originX = first.transform.position.x;

        second.flipX = !first.flipX;
        Vector3 p = first.transform.position;
        second.transform.position = new Vector3(p.x + width, p.y, p.z);
    }

    public void StartScroll() { scrolling = true; }
    public void StopScroll() { scrolling = false; }
    public void SetSpeedScale(float scale){speedScale=scale;}

    private void Update()
    {
        float target = scrolling ? 1f : 0f;
        float step = easeSeconds > 0f ? Time.deltaTime / easeSeconds : 1f;
        current = Mathf.MoveTowards(current, target, step);
        if (current <= 0f) return;

        float move = width * screensPerSecond * speedScale* current * Time.deltaTime;
        Move(first.transform, move);
        Move(second.transform, move);
    }

    private void Move(Transform t, float move)
    {
        Vector3 p = t.position;
        p.x -= move;
        //左へ1枚分はみ出したら、右の端へ回す。
        if (p.x <= originX - width) p.x += width * 2f;
        t.position = p;
    }

    [ContextMenu("テスト:流す開始")] private void TestStart() { StartScroll(); }
    [ContextMenu("テスト:流す終了")] private void TestStop() { StopScroll(); }
}