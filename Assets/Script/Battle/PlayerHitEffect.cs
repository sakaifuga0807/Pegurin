using System.Collections;
using UnityEngine;

//プレイヤーが敵の攻撃を受けた時の演出。Beat.PlayerHitに登録して画面を赤くする。
//ダメージが大きいほど強くなる。
public class PlayerHitEffect:MonoBehaviour
{
    [Header("つなぐもの")]
    [Tooltip("画面を一瞬赤くする板")]
    [SerializeField] private SpriteRenderer flashOverlay;

    [Header("演出の設定")]
    [Tooltip("このダメージ量以上で最大の強さになる")]
    [SerializeField] private float maxDamage=36f;
    [SerializeField] private float minShakePower=0.3f;
    [SerializeField] private float maxShakePower=1.0f;
    [SerializeField] private float shakeSeconds=0.4f;
    [Range(0f,1f)] [SerializeField] private float minFlashAlpha=0.15f;
    [Range(0f,1f)] [SerializeField] private float maxFlashAlpha=0.5f;
    [SerializeField] private float flashSeconds=0.3f;
    [Tooltip("演出全体の長さ")]
    [SerializeField] private float holdSeconds=0.5f;

    private void Start()
    {
        SetFlash(0f);

        var director=BattleDirector.Instance;
        director.Register(Beat.PlayerHit,OnPlayerHit);
        director.Cancelled+=OnCancelled;
    }

    private void OnDestroy()
    {
        var director=BattleDirector.Existing;
        if(director==null) return;
        director.Unregister(Beat.PlayerHit,OnPlayerHit);
        director.Cancelled-=OnCancelled;
    }

    private IEnumerator OnPlayerHit(object data)
    {
        if(data is PlayerHitBeat beat&&beat.Damage>0)
        {
            Hit(beat.Damage);
        }
        yield return BattleDirector.Instance.Wait(holdSeconds);
    }

    //ダメージに応じた強さで、揺らして赤くする。
    private void Hit(int damage)
    {
        float strength=Mathf.Clamp01(damage/Mathf.Max(1f,maxDamage));
        CameraShake.Play(Mathf.Lerp(minShakePower,maxShakePower,strength),shakeSeconds);
        StartCoroutine(FlashRoutine(Mathf.Lerp(minFlashAlpha,maxFlashAlpha,strength)));
    }

    private IEnumerator FlashRoutine(float startAlpha)
    {
        if(flashOverlay==null) yield break;

        float t=0f;
        while(t<flashSeconds)
        {
            t+=Time.deltaTime;
            SetFlash(Mathf.Lerp(startAlpha,0f,Mathf.Clamp01(t/flashSeconds)));
            yield return null;
        }
        SetFlash(0f);
    }

    private void SetFlash(float alpha)
    {
        if(flashOverlay==null) return;
        Color c=new Color(0.9f,0.1f,0.1f,alpha);
        flashOverlay.color=c;
    }

    //やり直しなどで演出が止められたとき、赤いままにならないようにする。
    private void OnCancelled(){SetFlash(0f);}
    [ContextMenu("テスト:弱い被弾（6）")] private void TestLight() { Hit(6); }
    [ContextMenu("テスト:強い被弾（36）")] private void TestHeavy() { Hit(36); }
}