using System.Collections;
using UnityEngine;

//ボスの登場演出
public class BossEntranceEffect:MonoBehaviour
{
    [Header("つなぐもの")]
    [SerializeField] private EnemyLaneView enemyLaneView;
    [Tooltip("画面を一瞬白くする板。からならフラッシュしない")]
    [SerializeField] private SpriteRenderer flashOverlay;

    [Header("演出の設定")]
    [Tooltip("警告が終わってからの間")]
    [SerializeField] private float preDelaySeconds=0.2f;
    [Tooltip("ボスが大きくなる量")]
    [SerializeField] private float punchScale=0.35f;
    [SerializeField] private float punchUpSeconds=0.12f;
    [SerializeField] private float punchDownSeconds=0.35f;
    [SerializeField] private float shakePower=0.8f;
    [SerializeField] private float shakeSeconds=0.6f;
    [Range(0f,1f)] [SerializeField] private float flashAlpha=0.8f;
    [SerializeField] private float flashSeconds=0.35f;
    [Tooltip("止まって見せる時間")]
    [SerializeField] private float holdSeconds=0.4f;
    [Tooltip("干す以外のステージの待ち時間")]
    [SerializeField] private float normalIntroSeconds=0.8f;

    private void Start()
    {
        if(enemyLaneView==null) enemyLaneView=FindFirstObjectByType<EnemyLaneView>();
        SetFlash(0f);
        
        var director=BattleDirector.Instance;
        director.Register(Beat.StageIntro,OnStageIntro);
        director.Cancelled +=OnCancelled;
    }

    private void OnDestroy()
    {
        var director = BattleDirector.Existing;
        if(director==null) return;
        director.Unregister(Beat.StageIntro,OnStageIntro);
        director.Cancelled-=OnCancelled;
    }

    private IEnumerator OnStageIntro(object data)
    {
        var director=BattleDirector.Instance;

        //ボス以外のステージは、普通に待つだけ。
        if(!(data is StageBeat beat)|| !beat.Stage.isBoss)
        {
            yield return director.Wait(normalIntroSeconds);
            yield break;
        }
        yield return director.Wait(preDelaySeconds);

        Transform card=FindBossCard(beat.Stage);
        CameraShake.Play(shakePower,shakeSeconds);
        StartCoroutine(FlashRoutine());
        if(card!=null)  yield return PunchRoutine(card);

        yield return director.Wait(holdSeconds);
    }

    private Transform FindBossCard(StageConfig stage)
    {
        var context=BattleContext.Current;
        if(enemyLaneView==null||context==null||stage==null) return null;

        foreach(var enemy in context.EnemyLane.GetEnemiesFrontToBack())
        {
            if(enemy.Data==stage.bossData) return enemyLaneView.GetCardTransform(enemy);
        }
        return null;
    }

    //ボスのカードを大きくして、滑らかに戻す。
    private IEnumerator PunchRoutine(Transform card)
    {
        Vector3 baseScale=card.localScale;

        float t=0f;
        while(t<punchUpSeconds)
        {
            if(card==null) yield break;
            t+=Time.deltaTime;
            card.localScale=baseScale*(1f+punchScale*Mathf.Clamp01(t/punchUpSeconds));
            yield return null;
        }

        t=0f;
        while(t<punchDownSeconds)
        {
            if(card==null) yield break;
            t+=Time.deltaTime;
            float k=Mathf.Clamp01(t/punchDownSeconds);
            k=k*k*(3f-2f*k);
            card.localScale=baseScale*(1f+punchScale*(1f-k));
            yield return null;
        }

        if(card!=null) card.localScale=baseScale;
    }

    private IEnumerator FlashRoutine()
    {
        if(flashOverlay==null) yield break;

        float t=0f;
        while(t<flashSeconds)
        {
            t+=Time.deltaTime;
            SetFlash(Mathf.Lerp(flashAlpha,0f,Mathf.Clamp01(t/flashSeconds)));
            yield return null;
        }
        SetFlash(0f);
    }
    
    private void SetFlash(float alpha)
    {
        if(flashOverlay==null) return;
        Color c=Color.white;
        c.a=alpha;
        flashOverlay.color=c;
    }

    //やり直しなどで演出が止められたときに、白いままにならないようにする。
    private void OnCancelled(){SetFlash(0f);}
}