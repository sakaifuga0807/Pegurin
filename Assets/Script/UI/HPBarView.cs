using System.Collections;
using UnityEngine;

public class HPBarView : MonoBehaviour
{
    [SerializeField] private Player player;

    [Header("後ろのバー(減った分)")]
    [SerializeField] private Color trailColor = new Color(1f, 0.8f, 0.2f, 1f);
    [Tooltip("空なら単色の四角。")]
    [SerializeField] private Sprite trailSprite;

    [Header("ゲージの動き")]
    [Tooltip("手前のバーが、実際のHPまで減る(増える)のにかかる秒数。0で即時。")]
    [SerializeField] private float fillSeconds = 0.08f;
    [Tooltip("手前のバーが減ってから、後ろのバーが動き出すまでの待ち。")]
    [SerializeField] private float trailDelaySeconds = 0.35f;
    [Tooltip("後ろのバーが、手前のバーに追いつくまでの秒数。")]
    [SerializeField] private float trailDrainSeconds = 0.5f;
    [Tooltip("ONなら、後ろのバーが追いつくまで次の演出に進まない。")]
    [SerializeField] private bool waitForTrail = true;

    [Header("ゲージが動き終わったあとの待ち")]
    [Tooltip("被ダメージのあと、次に進むまでの間。")]
    [SerializeField] private float holdAfterHit = 0.2f;
    [Tooltip("ステージクリアの回復のあと、次に進むまでの間。")]
    [SerializeField] private float holdAfterHeal = 0.4f;

    private Vector3 originalScale;
    private SpriteRenderer fillRenderer;
    private Sprite fillSprite;

    private Transform trailTransform;
    private SpriteRenderer trailRenderer;
    private Sprite trailUsedSprite;

    private HpTrailGauge gauge;
    private bool initialized;

    //ゲージがまだ動いている最中か。
    public bool IsDraining =>
        initialized && (gauge.FillMoving || (waitForTrail && gauge.TrailMoving));

    private void Awake()
    {
        originalScale = transform.localScale;
        gauge = new HpTrailGauge(fillSeconds, trailDelaySeconds, trailDrainSeconds);

        fillRenderer = GetComponent<SpriteRenderer>();
        if (fillRenderer != null) fillSprite = fillRenderer.sprite;

        CreateTrail();
    }

    //後ろのバーを、このバーと同じ親・同じ位置に作る。
    private void CreateTrail()
    {
        if (fillRenderer == null || fillSprite == null) return;

        trailUsedSprite = trailSprite != null ? trailSprite : HpBarSprites.White();

        var go = new GameObject("HPTrail");
        go.layer = gameObject.layer;
        trailTransform = go.transform;
        trailTransform.SetParent(transform.parent, false);
        trailTransform.localRotation = transform.localRotation;

        trailRenderer = go.AddComponent<SpriteRenderer>();
        trailRenderer.sprite = trailUsedSprite;
        trailRenderer.color = trailColor;
        trailRenderer.sortingLayerID = fillRenderer.sortingLayerID;
        trailRenderer.sortingOrder = fillRenderer.sortingOrder - 1;
    }

    private void OnEnable()
    {
        //演出の節目に登録。登録している間は、ゲージが動き終わるまで待つ。
        var director = BattleDirector.Instance;
        director.Register(Beat.PlayerHit, OnPlayerHitBeat);
        director.Register(Beat.HealShown, OnHealShownBeat);

        if (trailRenderer != null) trailRenderer.enabled = true;

        if (player == null) return;

        player.OnHpChanged += OnHpChanged;

        //最初は、今のHPのまま表示する。(アニメーションなし)
        gauge.Reset(Ratio(player.CurrentHp, player.MaxHp));
        initialized = true;
        Apply();
    }

    private void OnDisable()
    {
        var director = BattleDirector.Existing;
        if (director != null)
        {
            director.Unregister(Beat.PlayerHit, OnPlayerHitBeat);
            director.Unregister(Beat.HealShown, OnHealShownBeat);
        }

        if (player != null)
            player.OnHpChanged -= OnHpChanged;

        //後ろのバーだけが残らないように。
        if (trailRenderer != null) trailRenderer.enabled = false;
    }

    private void OnDestroy()
    {
        if (trailTransform != null) Destroy(trailTransform.gameObject);
    }

    private void OnHpChanged(int currentHp, int maxHp)
    {
        if (maxHp <= 0) return;

        gauge.SetTarget(Ratio(currentHp, maxHp));
    }

    private static float Ratio(int currentHp, int maxHp)
    {
        if (maxHp <= 0) return 0f;
        return Mathf.Clamp01((float)currentHp / maxHp);
    }

    private void Update()
    {
        if (!initialized) return;

        if (gauge.FillMoving || gauge.TrailMoving)
        {
            gauge.Tick(Time.deltaTime);
            Apply();
        }
    }

    private void Apply()
    {
        //手前のバー。左端(pivot)を基準に、横だけ縮める。
        Vector3 scale = originalScale;
        scale.x = originalScale.x * gauge.Fill;
        transform.localScale = scale;

        if (trailTransform == null || fillSprite == null) return;

        //後ろのバー。手前のバーが「満タンのとき」の左端と高さに合わせて、横だけ縮める。
        Bounds b = fillSprite.bounds;
        float fullWidth = b.size.x * originalScale.x;
        float height = b.size.y * originalScale.y;
        Vector3 pos = transform.localPosition;
        float left = pos.x + b.min.x * originalScale.x;
        float centerY = pos.y + b.center.y * originalScale.y;

        Bounds tb = trailUsedSprite.bounds;
        float scaleX = fullWidth * gauge.Trail / Mathf.Max(0.0001f, tb.size.x);
        float scaleY = height / Mathf.Max(0.0001f, tb.size.y);

        trailTransform.localScale = new Vector3(scaleX, scaleY, 1f);
        trailTransform.localPosition = new Vector3(
            left - tb.min.x * scaleX,
            centerY - tb.center.y * scaleY,
            pos.z);
        trailRenderer.enabled = gauge.Trail > 0.0005f;
    }

    private IEnumerator OnPlayerHitBeat(object data)
    {
        yield return WaitDrainThenHold(holdAfterHit);
    }

    private IEnumerator OnHealShownBeat(object data)
    {
        yield return WaitDrainThenHold(holdAfterHeal);
    }

    private IEnumerator WaitDrainThenHold(float hold)
    {
        while (IsDraining) yield return null;
        yield return BattleDirector.Instance.Wait(hold);
    }
}