using UnityEngine;

public class HpTrailGauge
{
    private const float Epsilon = 0.0005f;

    private readonly float fillSeconds;
    private readonly float trailDelay;
    private readonly float trailSeconds;

    private float fillSpeed;
    private float holdTimer;
    private float trailSpeed;
    private bool trailActive;

    public float Target { get; private set; }
    public float Fill { get; private set; }
    // 常にFill以上
    public float Trail { get; private set; }

    public bool FillMoving => Mathf.Abs(Fill - Target) > Epsilon;
    public bool TrailMoving => Trail > Fill + Epsilon;

    public HpTrailGauge(float fillSeconds, float trailDelay, float trailSeconds)
    {
        this.fillSeconds = fillSeconds;
        this.trailDelay = trailDelay;
        this.trailSeconds = trailSeconds;
    }

    public void Reset(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        Target = ratio;
        Fill = ratio;
        Trail = ratio;
        holdTimer = 0f;
        trailActive = false;
        fillSpeed = 0f;
    }

    public void SetTarget(float ratio)
    {
        ratio = Mathf.Clamp01(ratio);
        if (Mathf.Abs(ratio - Target) <= 0.00001f) return;

        // 連続ヒット中はトレイルの追従開始を遅延させ続ける
        if (ratio < Target)
        {
            holdTimer = trailDelay;
            trailActive = false;
        }

        Target = ratio;

        if (fillSeconds <= 0.011f)
        {
            Fill = ratio;
            if (Trail < Fill) Trail = Fill;
        }
        else
        {
            fillSpeed = Mathf.Abs(Fill - ratio) / fillSeconds;
        }
    }

    public void Tick(float deltaTime)
    {
        if (!Mathf.Approximately(Fill, Target))
        {
            Fill = Mathf.MoveTowards(Fill, Target, fillSpeed * deltaTime);
        }

        if (Trail < Fill)
        {
            Trail = Fill;
            trailActive = false;
            return;
        }

        if (Trail <= Fill) return;

        if (holdTimer > 0f)
        {
            holdTimer -= deltaTime;
            return;
        }

        if (!trailActive)
        {
            trailActive = true;
            trailSpeed = (Trail - Fill) / Mathf.Max(0.01f, trailSeconds);
        }

        Trail = Mathf.MoveTowards(Trail, Fill, trailSpeed * deltaTime);
        if (Trail <= Fill) trailActive = false;
    }
}

public static class HpBarSprites
{
    private static Sprite white;

    public static Sprite White()
    {
        if (white == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            // ピボットは左端中央(0, 0.5)
            white = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
        }
        return white;
    }
}