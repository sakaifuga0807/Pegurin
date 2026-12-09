using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RefreshBlastEffect : MonoBehaviour
{
    public static RefreshBlastEffect Instance { get; private set; }

    [Header("表示する範囲(プレイヤーや敵がいる場所)")]
    [Tooltip("戦闘エリアの背景(BackGraund)を入れる。この背景の範囲の中だけに、エフェクトが出る。")]
    [SerializeField] private SpriteRenderer areaSource;
    [Tooltip("上が空のときに使う範囲の大きさ。このオブジェクトの位置が中心になる。Sceneビューの黄色い枠で確認できる。")]
    [SerializeField] private Vector2 fallbackAreaSize = new Vector2(10f, 3f);

    [Header("広がる輪っか")]
    [Tooltip("輪っかの中心。空なら、プレイヤー。プレイヤーも無ければ、範囲の中央。")]
    [SerializeField] private Transform origin;
    [SerializeField] private Color ringColor = new Color32(255, 110, 80, 255);
    [SerializeField] private float ringDuration = 0.6f;
    [SerializeField] private int ringCount = 2;
    [SerializeField] private float ringInterval = 0.12f;
    [Tooltip("輪っかの太さ(半径に対する割合)。起動時に画像を作るので、プレイ中は変えられない。")]
    [SerializeField, Range(0.02f, 0.5f)] private float ringThickness = 0.08f;
    [SerializeField] private AnimationCurve expandCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("エリア全体のフラッシュ")]
    [SerializeField] private Color flashColor = new Color(1f, 0.35f, 0.25f, 1f);
    [SerializeField, Range(0f, 1f)] private float flashPeakAlpha = 0.45f;
    [SerializeField] private float flashDuration = 0.35f;

    [Header("敵の被弾演出")]
    [Tooltip("爆発でダメージを受けた敵に、通常の被弾演出(Beat.HitEnemy)を再生する。")]
    [SerializeField] private bool playEnemyHitReaction = true;
    [Tooltip("敵を1体ずつ、この秒数ずらして再生する。0なら全員が同時。")]
    [SerializeField] private float hitReactionStagger = 0.05f;
    [Tooltip("倒れた敵にも再生するか。倒れた敵は、爆発の瞬間にレーンと見た目から外されるため、オフが安全。")]
    [SerializeField] private bool playHitOnDefeated = false;

    [Header("描画の順番")]
    [Tooltip("大きいほど手前。キャラの後ろに隠れるときは、大きくする。")]
    [SerializeField] private int sortingOrder = 100;

    [Header("連続して発動したとき")]
    [Tooltip("この秒数より短い間隔で、続けて呼ばれたものは、見た目を出さない(ダメージは別に入る)")]
    [SerializeField] private float minInterval = 0.2f;

    private Sprite squareSprite;
    private Sprite ringSprite;
    private SpriteMask areaMask;
    private PlayerView playerView;
    private float lastPlayTime = -999f;

    public static void Play()
    {
        if (Instance != null) Instance.PlayInternal(false);
    }

    private void Awake()
    {
        Instance = this;
        squareSprite = CreateSquareSprite();
        ringSprite = CreateRingSprite(ringThickness);

        GameObject maskObj = new GameObject("RefreshBlastMask");
        maskObj.transform.SetParent(transform, false);
        areaMask = maskObj.AddComponent<SpriteMask>();
        areaMask.sprite = squareSprite;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void PlayInternal(bool ignoreInterval)
    {
        // 被弾演出は描画の間引き対象外とする
        if (playEnemyHitReaction) CaptureForHitReaction();

        if (!ignoreInterval && Time.time - lastPlayTime < minInterval) return;
        lastPlayTime = Time.time;

        GetArea(out Vector3 areaCenter, out Vector2 areaSize);
        areaMask.transform.position = areaCenter;
        areaMask.transform.localScale = new Vector3(areaSize.x, areaSize.y, 1f);

        Vector3 center = GetOrigin(areaCenter);
        float maxRadius = FarthestCornerDistance(center, areaCenter, areaSize);

        StartCoroutine(FlashRoutine(areaCenter, areaSize));
        for (int i = 0; i < ringCount; i++)
        {
            StartCoroutine(RingRoutine(center, maxRadius, i * ringInterval));
        }
    }

    // Play()はダメージ適用直前に呼ばれる前提のため、事前HPを記録する
    private void CaptureForHitReaction()
    {
        BattleContext context = BattleContext.Current;
        if (context == null || context.EnemyLane == null) return;

        List<KeyValuePair<Enemy, int>> snapshot = new List<KeyValuePair<Enemy, int>>();
        foreach (Enemy enemy in context.EnemyLane.GetEnemiesFrontToBack())
        {
            snapshot.Add(new KeyValuePair<Enemy, int>(enemy, enemy.CurrentHp));
        }
        StartCoroutine(HitReactionRoutine(snapshot));
    }

    private IEnumerator HitReactionRoutine(List<KeyValuePair<Enemy, int>> snapshot)
    {
        // ダメージ適用完了まで1フレーム待機
        yield return null;

        BattleDirector director = BattleDirector.Instance;
        int played = 0;

        foreach (KeyValuePair<Enemy, int> pair in snapshot)
        {
            Enemy enemy = pair.Key;
            int dealt = pair.Value - enemy.CurrentHp;
            if (dealt <= 0) continue;
            if (enemy.IsDead && !playHitOnDefeated) continue;

            director.Run(director.Play(Beat.HitEnemy, new HitEnemyBeat(enemy, dealt, enemy.IsDead)));
            played++;

            if (hitReactionStagger > 0f) yield return new WaitForSeconds(hitReactionStagger);
        }

        Debug.Log($"[RefreshBlast] 被弾演出(HitEnemy)を {played} 体に再生しました。");
    }

    private void GetArea(out Vector3 center, out Vector2 size)
    {
        if (areaSource != null)
        {
            Bounds b = areaSource.bounds;
            center = new Vector3(b.center.x, b.center.y, 0f);
            size = new Vector2(b.size.x, b.size.y);
        }
        else
        {
            center = new Vector3(transform.position.x, transform.position.y, 0f);
            size = fallbackAreaSize;
        }
    }

    private Vector3 GetOrigin(Vector3 areaCenter)
    {
        if (origin != null) return new Vector3(origin.position.x, origin.position.y, 0f);

        if (playerView == null) playerView = FindFirstObjectByType<PlayerView>();
        if (playerView != null) return new Vector3(playerView.transform.position.x, playerView.transform.position.y, 0f);

        return areaCenter;
    }

    private static float FarthestCornerDistance(Vector3 center, Vector3 areaCenter, Vector2 areaSize)
    {
        float far = 0f;
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector3 corner = areaCenter + new Vector3(sx * areaSize.x * 0.5f, sy * areaSize.y * 0.5f, 0f);
                far = Mathf.Max(far, Vector3.Distance(center, corner));
            }
        }
        return far;
    }

    private IEnumerator RingRoutine(Vector3 center, float maxRadius, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);

        GameObject go = new GameObject("RefreshBlastRing");
        go.transform.SetParent(transform, false);
        go.transform.position = center;

        SpriteRenderer sr = CreateRenderer(go, ringSprite, sortingOrder + 1);
        sr.color = ringColor;

        float elapsed = 0f;
        while (elapsed < ringDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / ringDuration);

            float radius = Mathf.Lerp(0f, maxRadius, expandCurve.Evaluate(t));
            // スプライト直径が1ユニットのため、直径＝スケールとなる
            go.transform.localScale = Vector3.one * (radius * 2f);

            Color c = ringColor;
            c.a = ringColor.a * (1f - t);
            sr.color = c;

            yield return null;
        }
        Destroy(go);
    }

    private IEnumerator FlashRoutine(Vector3 areaCenter, Vector2 areaSize)
    {
        GameObject go = new GameObject("RefreshBlastFlash");
        go.transform.SetParent(transform, false);
        go.transform.position = areaCenter;
        go.transform.localScale = new Vector3(areaSize.x, areaSize.y, 1f);

        SpriteRenderer sr = CreateRenderer(go, squareSprite, sortingOrder);

        float elapsed = 0f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / flashDuration);

            float a = t < 0.2f ? t / 0.2f : 1f - (t - 0.2f) / 0.8f;

            Color c = flashColor;
            c.a = flashPeakAlpha * a;
            sr.color = c;

            yield return null;
        }
        Destroy(go);
    }

    private SpriteRenderer CreateRenderer(GameObject go, Sprite sprite, int order)
    {
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        if (areaSource != null) sr.sortingLayerID = areaSource.sortingLayerID;
        sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
        return sr;
    }

    private static Sprite CreateSquareSprite()
    {
        const int size = 4;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[size * size];
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static Sprite CreateRingSprite(float thicknessRatio)
    {
        const int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        float center = (size - 1) * 0.5f;
        float outer = size * 0.5f - 1f;
        float inner = outer * (1f - thicknessRatio);

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - center) * (x - center) + (y - center) * (y - center));
                // 境界1px分のアンチエイリアス処理
                float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        tex.SetPixels32(pixels);
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private void OnDrawGizmosSelected()
    {
        GetArea(out Vector3 c, out Vector2 s);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(c, new Vector3(s.x, s.y, 0f));
    }

    [ContextMenu("テスト再生")]
    private void TestPlay()
    {
        PlayInternal(true);
    }
}
