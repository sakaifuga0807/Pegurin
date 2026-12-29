using System;
using TMPro;
using UnityEngine;

//敵のHPバーの見た目の設定。EnemyLaneViewのInspectorで調整する。
[Serializable]
public class EnemyHPBarStyle
{
    [Header("画像(空なら単色の四角で代用)")]
    [Tooltip("HPの中身。")]
    public Sprite fillSprite;
    [Tooltip("HPバーの背景。")]
    public Sprite backgroundSprite;
    [Tooltip("減った分を見せる、後ろのバーの画像。空なら単色の四角。色は下のTrail Colorが付く。")]
    public Sprite trailSprite;
    [Tooltip("バー全体にかぶせる枠の画像。数字以外では一番手前に描く。")]
    public Sprite frameSprite;
    public Color fillColor = Color.white;
    public Color backgroundColor = Color.white;
    public Color frameColor = Color.white;
    [Tooltip("減った分を見せる、後ろのバーの色。")]
    public Color trailColor = new Color(1f, 0.8f, 0.2f, 1f);
    [Tooltip("画像が空のときに使う色")]
    public Color fallbackFillColor = new Color(0.85f, 0.1f, 0.15f, 1f);
    [Tooltip("画像が空のときに使う色")]
    public Color fallbackBackgroundColor = new Color(0.05f, 0.05f, 0.05f, 0.85f);

    [Header("大きさ")]
    [Tooltip("HPが満タンのときの、中身の幅。")]
    public float barWidth = 1.4f;
    [Tooltip("中身の高さ。下のKeep Fill AspectがONで、Fill Spriteがあるときは使われない。")]
    public float barHeight = 0.16f;
    [Tooltip("ONなら、Fill Spriteの縦横比のまま、幅に合わせて高さを決める。")]
    public bool keepFillAspect = true;
    [Tooltip("背景を中身より外側にはみ出させる幅。画像に余白があるときは、マイナスにして合わせる。")]
    public float backgroundPadding = 0.03f;
    [Tooltip("枠を中身より外側にはみ出させる幅。")]
    public float framePadding = 0.03f;
    [Tooltip("ONなら、全部の画像を9スライスで伸ばす。角の丸みなどが潰れない。画像のSprite Editorで枠の設定が必要。画像のMesh TypeはFull Rect推奨。")]
    public bool useNineSlice = false;

    [Header("位置")]
    [Tooltip("ONなら、敵モデルの頭の上に自動で置く。この時EnemyDataのHpBarOffsetYは使わない。")]
    public bool autoHeight = true;
    [Tooltip("自動配置のとき、頭の上からどれだけ離すか。")]
    public float marginAboveHead = 0.15f;
    [Tooltip("自動配置がOFFのとき、敵の原点からの高さ。EnemyDataのHpBarOffsetYが足される。")]
    public float fixedHeight = 1f;
    [Tooltip("横方向の微調整。")]
    public float offsetX = 0f;
    [Tooltip("縦方向の微調整。")]
    public float extraOffsetY = 0f;

    [Header("表示順")]
    public int sortingOrder = 20;

    [Header("HPの数字")]
    public bool showText = true;
    public float fontSize = 3f;
    public Color textColor = Color.white;
    [Tooltip("バーの上端から、数字の中心までの距離。")]
    public float textOffsetY = 0.22f;

    [Header("ゲージの動き")]
    [Tooltip("手前のバーが、実際のHPまで減るのにかかる秒数。0で即時。")]
    public float fillSeconds = 0.08f;
    [Tooltip("手前のバーが減ってから、後ろのバーが動き出すまでの待ち。")]
    public float trailDelaySeconds = 0.35f;
    [Tooltip("後ろのバーが、手前のバーに追いつくまでの秒数。")]
    public float trailDrainSeconds = 0.5f;
    [Tooltip("ONなら、後ろのバーが追いつくまで次の演出に進まない。OFFなら、手前のバーが動き終わった時点で進む。")]
    public bool waitForTrail = true;
}

//敵1体ぶんのHPバー。EnemyLaneViewが敵のカードの子として作る。
public class EnemyHPBar : MonoBehaviour
{
    private Enemy enemy;
    private EnemyHPBarStyle style;
    private HpTrailGauge gauge;

    private SpriteRenderer backgroundRenderer;
    private SpriteRenderer trailRenderer;
    private SpriteRenderer fillRenderer;
    private SpriteRenderer frameRenderer;
    private TextMeshPro text;

    private Sprite fillSprite;
    private Sprite trailSprite;
    private bool fillSliced;
    private bool trailSliced;
    private float barWidth;
    private float barHeight;

    private int lastShownHp = -1;
    private int lastMaxHp = -1;
    private bool visible = true;

    //ゲージがまだ動いている最中か。演出の待ちに使う。
    public bool IsDraining
    {
        get
        {
            if (enemy == null || !visible) return false;

            //ダメージを受けた直後でも、正しく動いている扱いにする。
            gauge.SetTarget(TargetRatio());
            return gauge.FillMoving || (style.waitForTrail && gauge.TrailMoving);
        }
    }

    //敵のカードの子としてHPバーを作る。
    public static EnemyHPBar Create(Transform card, Enemy enemy, EnemyHPBarStyle style)
    {
        if (card == null || enemy == null || style == null) return null;

        //位置を決める。敵モデルの見た目の範囲から、頭の上を探す。
        Vector3 cardPos = card.position;
        float centerX = cardPos.x;
        float top = cardPos.y + style.fixedHeight + enemy.Data.HpBarOffsetY;

        if (style.autoHeight)
        {
            bool found = false;
            Bounds bounds = default;
            foreach (var r in card.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (!found) { bounds = r.bounds; found = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (found)
            {
                centerX = bounds.center.x;
                top = bounds.max.y + style.marginAboveHead;
            }
        }

        var go = new GameObject("HPBar_" + enemy.Data.EnemyName);
        var bar = go.AddComponent<EnemyHPBar>();

        //親の拡大率の影響を打ち消して、ここから下はワールドの大きさで考える。
        go.transform.SetParent(card, false);
        Vector3 ps = card.lossyScale;
        go.transform.localScale = new Vector3(
            Mathf.Abs(ps.x) > 0.0001f ? 1f / ps.x : 1f,
            Mathf.Abs(ps.y) > 0.0001f ? 1f / ps.y : 1f,
            Mathf.Abs(ps.z) > 0.0001f ? 1f / ps.z : 1f);

        //原点は「バーの左端・縦の中心」。
        float left = centerX - style.barWidth * 0.5f + style.offsetX;
        go.transform.position = new Vector3(left, top + style.extraOffsetY, cardPos.z);

        bar.Init(enemy, style);
        return bar;
    }

    private void Init(Enemy target, EnemyHPBarStyle barStyle)
    {
        enemy = target;
        style = barStyle;

        gauge = new HpTrailGauge(style.fillSeconds, style.trailDelaySeconds, style.trailDrainSeconds);
        gauge.Reset(TargetRatio());

        //中身の大きさを決める。画像の縦横比のままにするなら、幅から高さを出す。
        barWidth = style.barWidth;
        barHeight = style.barHeight;
        if (style.keepFillAspect && style.fillSprite != null)
        {
            Bounds fb = style.fillSprite.bounds;
            if (fb.size.x > 0.0001f && fb.size.y > 0.0001f)
                barHeight = barWidth * fb.size.y / fb.size.x;
        }

        //背景。いちばん奥。
        Sprite bgSprite = style.backgroundSprite != null ? style.backgroundSprite : HpBarSprites.White();
        Color bgColor = style.backgroundSprite != null ? style.backgroundColor : style.fallbackBackgroundColor;
        backgroundRenderer = CreateSprite("Background", bgSprite, bgColor, style.sortingOrder - 2);
        PlaceSprite(backgroundRenderer, bgSprite, style.useNineSlice && style.backgroundSprite != null,
            -style.backgroundPadding,
            barWidth + style.backgroundPadding * 2f,
            barHeight + style.backgroundPadding * 2f);

        //後ろのバー。
        trailSprite = style.trailSprite != null ? style.trailSprite : HpBarSprites.White();
        trailSliced = style.useNineSlice && style.trailSprite != null;
        trailRenderer = CreateSprite("Trail", trailSprite, style.trailColor, style.sortingOrder - 1);

        //手前のバー。
        fillSprite = style.fillSprite != null ? style.fillSprite : HpBarSprites.White();
        fillSliced = style.useNineSlice && style.fillSprite != null;
        Color fillColor = style.fillSprite != null ? style.fillColor : style.fallbackFillColor;
        fillRenderer = CreateSprite("Fill", fillSprite, fillColor, style.sortingOrder);

        //枠。バーの上にかぶせる。
        if (style.frameSprite != null)
        {
            frameRenderer = CreateSprite("Frame", style.frameSprite, style.frameColor, style.sortingOrder + 1);
            PlaceSprite(frameRenderer, style.frameSprite, style.useNineSlice,
                -style.framePadding,
                barWidth + style.framePadding * 2f,
                barHeight + style.framePadding * 2f);
        }

        //数字。
        if (style.showText)
        {
            var textObject = new GameObject("HPText");
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = new Vector3(
                barWidth * 0.5f,
                barHeight * 0.5f + Mathf.Max(style.backgroundPadding, style.frameSprite != null ? style.framePadding : 0f) + style.textOffsetY,
                0f);

            text = textObject.AddComponent<TextMeshPro>();
            text.fontSize = style.fontSize;
            text.alignment = TextAlignmentOptions.Center;
            text.color = style.textColor;
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(0, 0, 0, 255);
            text.sortingOrder = style.sortingOrder + 2;
            text.rectTransform.sizeDelta = new Vector2(4f, 1f);
        }

        Apply();
    }

    private void Update()
    {
        if (enemy == null)
        {
            Destroy(gameObject);
            return;
        }

        gauge.SetTarget(TargetRatio());
        gauge.Tick(Time.deltaTime);

        //倒れて、両方のバーが空になったら隠す。
        bool shouldShow = !(enemy.IsDead && gauge.Fill <= 0.001f && gauge.Trail <= 0.001f);
        if (shouldShow != visible)
        {
            visible = shouldShow;
            backgroundRenderer.enabled = visible;
            trailRenderer.enabled = visible;
            fillRenderer.enabled = visible;
            if (frameRenderer != null) frameRenderer.enabled = visible;
            if (text != null) text.enabled = visible;
        }

        Apply();
    }

    private float TargetRatio()
    {
        int max = enemy.Data.MaxHp;
        if (max <= 0) return 0f;
        return Mathf.Clamp01((float)enemy.CurrentHp / max);
    }

    //今の状態を、見た目に反映する。
    private void Apply()
    {
        if (!visible) return;

        PlaceBar(trailRenderer, trailSprite, trailSliced, gauge.Trail);
        PlaceBar(fillRenderer, fillSprite, fillSliced, gauge.Fill);

        if (text != null)
        {
            int max = enemy.Data.MaxHp;
            int shownHp = Mathf.RoundToInt(gauge.Fill * max);
            if (shownHp != lastShownHp || max != lastMaxHp)
            {
                lastShownHp = shownHp;
                lastMaxHp = max;
                text.SetText("{0} / {1}", shownHp, max);
            }
        }
    }

    //バーの左端を固定したまま、割合に合わせて横だけ縮める。
    private void PlaceBar(SpriteRenderer renderer, Sprite sprite, bool sliced, float ratio)
    {
        PlaceSprite(renderer, sprite, sliced, 0f, barWidth * ratio, barHeight);
        renderer.enabled = ratio > 0.0005f;
    }

    private SpriteRenderer CreateSprite(string objectName, Sprite sprite, Color color, int order)
    {
        var go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    //画像を、左端がleftX・縦中央になるように、指定の大きさに合わせる。画像のpivotがどこでも崩れない。
    private static void PlaceSprite(SpriteRenderer renderer, Sprite sprite, bool sliced, float leftX, float width, float height)
    {
        Transform t = renderer.transform;

        if (sliced)
        {
            //9スライス。拡大縮小ではなく、サイズで伸ばすので、角が潰れない。
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = new Vector2(width, height);
            Vector2 pivot = new Vector2(
                sprite.pivot.x / Mathf.Max(0.0001f, sprite.rect.width),
                sprite.pivot.y / Mathf.Max(0.0001f, sprite.rect.height));
            t.localScale = Vector3.one;
            t.localPosition = new Vector3(leftX + pivot.x * width, (pivot.y - 0.5f) * height, 0f);
            return;
        }

        //通常。拡大縮小で、指定の大きさに合わせる。
        Bounds b = sprite.bounds;
        float sx = width / Mathf.Max(0.0001f, b.size.x);
        float sy = height / Mathf.Max(0.0001f, b.size.y);
        t.localScale = new Vector3(sx, sy, 1f);
        t.localPosition = new Vector3(leftX - b.min.x * sx, -b.center.y * sy, 0f);
    }
}
