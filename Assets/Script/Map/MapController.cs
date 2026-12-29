using System.Collections;
using UnityEngine;

//ステージ間の走る演出。Beat.MapTransitionに登録して、終わるまでRunManagerが待つ。
//次がボスのときは、時間を長く、背景を速く、画面を暗く、小さく揺らし続ける。
public class MapController : MonoBehaviour
{
    [Header("つなぐもの（空ならシーンから探す）")]
    [SerializeField] private PlayerView playerView;
    [SerializeField] private BackgroundScroller backgroundScroller;
    [SerializeField] private RunManager runManager;
    [Tooltip("ボス前に画面を暗くする黒い板。空なら暗くしない")]
    [SerializeField] private SpriteRenderer dimOverlay;

    [Header("通常の演出")]
    [Tooltip("走る秒数")]
    [SerializeField] private float runSeconds = 2f;
    [Tooltip("始まってから、クリックでスキップできるようになるまでの秒数（二重クリック対策）")]
    [SerializeField] private float skipLockSeconds = 0.3f;
    [Tooltip("終わる何秒前から背景を止め始めるか")]
    [SerializeField] private float stopLeadSeconds = 0.4f;

    [Header("次がボスのときの演出")]
    [SerializeField] private float bossRunSeconds = 3.5f;
    [Tooltip("背景の流れる速さの倍率")]
    [SerializeField] private float bossScrollScale = 1.6f;
    [Tooltip("体の弾みの速さの倍率")]
    [SerializeField] private float bossBounceScale = 1.4f;
    [Tooltip("画面を暗くする最大の濃さ（0〜1）")]
    [Range(0f, 1f)] [SerializeField] private float bossDimAlpha = 0.55f;
    [Tooltip("走っている間の揺れの強さ")]
    [SerializeField] private float rumblePower = 0.15f;
    [Tooltip("揺れを出す間隔（秒）")]
    [SerializeField] private float rumbleInterval = 0.25f;
    [Tooltip("走り終わったあと、暗さが戻るまでの秒数")]
    [SerializeField] private float dimFadeOutSeconds = 0.8f;

    private void Start()
    {
        if (playerView == null) playerView = FindFirstObjectByType<PlayerView>();
        if (backgroundScroller == null) backgroundScroller = FindFirstObjectByType<BackgroundScroller>();
        if (runManager == null) runManager = FindFirstObjectByType<RunManager>();
        SetDim(0f);
        BattleDirector.Instance.Register(Beat.MapTransition, OnMapTransition);
    }

    private void OnDestroy()
    {
        var director = BattleDirector.Existing;
        if (director != null) director.Unregister(Beat.MapTransition, OnMapTransition);
    }

    //マップ演出の節目。終わったら戻る。RunManagerは、戻ってから次のステージを始める。
    private IEnumerator OnMapTransition(object data)
    {
        //次がボスかどうか（今クリアしたステージの、次の番号を調べる）
        bool nextIsBoss = runManager != null
            && data is StageBeat beat
            && runManager.IsBossStageAt(beat.StageIndex + 1);

        float seconds = nextIsBoss ? bossRunSeconds : runSeconds;

        if (playerView != null) playerView.BeginRun(nextIsBoss ? bossBounceScale : 1f);
        if (backgroundScroller != null)
        {
            backgroundScroller.SetSpeedScale(nextIsBoss ? bossScrollScale : 1f);
            backgroundScroller.StartScroll();
        }

        bool stopping = false;
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;

            //クリックでスキップ。
            if (elapsed >= skipLockSeconds && Input.GetMouseButtonDown(0)) break;

            if (nextIsBoss)
            {
                float ramp = Mathf.Clamp01(elapsed / seconds);
                SetDim(ramp * bossDimAlpha);
                CameraShake.SetRumble(rumblePower * ramp);
            }

            //終わりの少し前から、背景を止め始める。
            if (!stopping && elapsed >= seconds - stopLeadSeconds)
            {
                stopping = true;
                if (backgroundScroller != null) backgroundScroller.StopScroll();
            }

            yield return null;
        }

        if (backgroundScroller != null)
        {
            backgroundScroller.StopScroll();
            backgroundScroller.SetSpeedScale(1f);
        }
        if (playerView != null) playerView.EndRun();

        //暗さは、ボスの警告演出のあいだに、ゆっくり戻す。待たない。
        if (nextIsBoss) StartCoroutine(FadeDimOut());
    }

    private IEnumerator FadeDimOut()
    {
        float start = dimOverlay != null ? dimOverlay.color.a : 0f;
        float t = 0f;
        while (t < dimFadeOutSeconds)
        {
            t += Time.deltaTime;
            SetDim(Mathf.Lerp(start, 0f, Mathf.Clamp01(t / dimFadeOutSeconds)));
            yield return null;
        }
        SetDim(0f);
    }

    private void SetDim(float alpha)
    {
        if (dimOverlay == null) return;
        Color c = Color.black;
        c.a = alpha;
        dimOverlay.color = c;
    }
}