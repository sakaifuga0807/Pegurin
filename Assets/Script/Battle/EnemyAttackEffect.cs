using System.Collections;
using UnityEngine;

//敵の攻撃が当たる瞬間の火花。Beat.EnemyAttackに登録して、プレイヤーの位置で散らす。
public class EnemyAttackEffect : MonoBehaviour
{
    [Header("つなぐもの（空ならシーンから探す）")]
    [Tooltip("火花のParticle System")]
    [SerializeField] private ParticleSystem spark;
    [SerializeField] private PlayerView playerView;

    [Header("演出の設定")]
    [Tooltip("近接の攻撃が当たるまでの秒数（攻撃の動きが始まってから）")]
    [SerializeField] private float meleeImpactDelay = 0.2f;
    [Tooltip("矢の攻撃が当たるまでの秒数（EnemyArrowEffectの、出るまで＋飛ぶ秒数と合わせる）")]
    [SerializeField] private float rangedImpactDelay = 0.45f;
    [Tooltip("この射程以上の敵は、矢の攻撃として扱う（EnemyArrowEffectと同じ値）")]
    [SerializeField] private int minRangeForArrow = 3;
    [SerializeField] private int lightCount = 10;
    [SerializeField] private int heavyCount = 30;
    [Tooltip("プレイヤーの位置からの、火花を出すずれ（胴体の高さ）")]
    [SerializeField] private Vector3 impactOffset = new Vector3(0f, 0.5f, 0f);

    private void Start()
    {
        if (playerView == null) playerView = FindFirstObjectByType<PlayerView>();

        BattleDirector.Instance.Register(Beat.EnemyAttack, OnEnemyAttack);
    }

    private void OnDestroy()
    {
        var director = BattleDirector.Existing;
        if (director != null) director.Unregister(Beat.EnemyAttack, OnEnemyAttack);
    }

    private IEnumerator OnEnemyAttack(object data)
    {
        if (spark == null || playerView == null) yield break;
        if (!(data is EnemyActionBeat beat) || beat.Enemy == null) yield break;

        bool ranged = beat.Enemy.Data.Range >= minRangeForArrow;
        bool heavy = beat.Intent.Type == EnemyIntentType.HeavyAttack;

        var director = BattleDirector.Instance;
        int generation = director.Generation;

        yield return director.Wait(ranged ? rangedImpactDelay : meleeImpactDelay);
        if (director.Generation != generation) yield break;

        spark.transform.position = playerView.transform.position + impactOffset;
        spark.Emit(heavy ? heavyCount : lightCount);
    }

    [ContextMenu("テスト:弱い火花")] private void TestLight() { Test(lightCount); }
    [ContextMenu("テスト:強い火花")] private void TestHeavy() { Test(heavyCount); }

    private void Test(int count)
    {
        if (spark == null || playerView == null) return;
        spark.transform.position = playerView.transform.position + impactOffset;
        spark.Emit(count);
    }
}