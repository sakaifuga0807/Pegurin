using System.Collections;
using UnityEngine;

//ステージクリアの演出。Beat.StageClearに登録して、紙吹雪を再生する。
public class StageClearEffect:MonoBehaviour
{
    [Header("つなぐもの")]
    [Tooltip("紙吹雪のパーティクル")]
    [SerializeField] private ParticleSystem confetti;

    [Header("演出の設定")]
    [Tooltip("クリア演出で待つ秒数")]
    [SerializeField] private float holdSeconds=1.5f;

    private void Start()
    {
        BattleDirector.Instance.Register(Beat.StageClear,OnStageClear);
    }

    private void OnDestroy()
    {
        var director=BattleDirector.Existing;
        if(director!=null) director.Unregister(Beat.StageClear,OnStageClear);
    }

    private IEnumerator OnStageClear(object data)
    {
        if(confetti!=null)
        {
            confetti.Clear();
            confetti.Play();
        }
        yield return BattleDirector.Instance.Wait(holdSeconds);
    }
}