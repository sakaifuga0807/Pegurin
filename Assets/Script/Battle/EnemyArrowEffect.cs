using System.Collections;
using UnityEngine;

//弓の敵の矢。Beat.EnemyAttackに登録して、射程の長い敵が攻撃するとき、矢を飛ばす。
public class EnemyArrowEffect : MonoBehaviour
{
    [Header("つなぐもの（空ならシーンから探す）")]
    [Tooltip("矢の絵（arrowのSprite）")]
    [SerializeField] private Sprite arrowSprite;
    [SerializeField] private EnemyLaneView enemyLaneView;
    [SerializeField] private PlayerView playerView;

    [Header("演出の設定")]
    [Tooltip("この射程以上の敵が攻撃するときだけ矢を飛ばす（アーチャーは4、ゴブリンキングは2）")]
    [SerializeField] private int minRangeForArrow = 3;
    [Tooltip("攻撃の動きが始まってから、矢を出すまでの秒数")]
    [SerializeField] private float launchDelaySeconds = 0.15f;
    [Tooltip("矢が飛ぶ秒数")]
    [SerializeField] private float flightSeconds = 0.3f;
    [SerializeField] private float arrowScale = 1f;
    [Tooltip("矢の向きがずれて見えるときに、角度を足す（反対向きなら180）")]
    [SerializeField] private float angleOffset = 0f;
    [SerializeField] private int sortingOrder = 15;
    [Tooltip("敵のカードの位置からの、矢を出すずれ")]
    [SerializeField] private Vector3 startOffset = new Vector3(0f, 0.5f, 0f);
    [Tooltip("プレイヤーの位置からの、狙うずれ（胴体の高さ）")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.5f, 0f);

    private GameObject activeArrow;

    private void Start()
    {
        if (enemyLaneView == null) enemyLaneView = FindFirstObjectByType<EnemyLaneView>();
        if (playerView == null) playerView = FindFirstObjectByType<PlayerView>();

        var director = BattleDirector.Instance;
        director.Register(Beat.EnemyAttack, OnEnemyAttack);
        director.Cancelled += OnCancelled;
    }

    private void OnDestroy()
    {
        var director = BattleDirector.Existing;
        if (director == null) return;
        director.Unregister(Beat.EnemyAttack, OnEnemyAttack);
        director.Cancelled -= OnCancelled;
    }

    private IEnumerator OnEnemyAttack(object data)
    {
        if (arrowSprite == null || enemyLaneView == null || playerView == null) yield break;
        if (!(data is EnemyActionBeat beat) || beat.Enemy == null) yield break;
        if (beat.Enemy.Data.Range < minRangeForArrow) yield break;

        Vector3 cardPos;
        if (!enemyLaneView.TryGetCardPosition(beat.Enemy, out cardPos)) yield break;

        var director = BattleDirector.Instance;
        int generation = director.Generation;

        //攻撃の動きが始まってから、少し待って出す。
        yield return director.Wait(launchDelaySeconds);
        if (director.Generation != generation) yield break;

        Vector3 start = cardPos + startOffset;
        Vector3 end = playerView.transform.position + targetOffset;
        Vector3 direction = end - start;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + angleOffset;

        var arrow = new GameObject("EnemyArrow");
        arrow.transform.position = start;
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        arrow.transform.localScale = Vector3.one * arrowScale;
        var spriteRenderer = arrow.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = arrowSprite;
        spriteRenderer.sortingOrder = sortingOrder;
        activeArrow = arrow;

        //届くまで飛ばす。
        float t = 0f;
        while (t < flightSeconds)
        {
            if (arrow == null) yield break;
            t += Time.deltaTime;
            arrow.transform.position = Vector3.Lerp(start, end, Mathf.Clamp01(t / flightSeconds));
            yield return null;
        }

        if (arrow != null) Destroy(arrow);
        activeArrow = null;
    }

    //やり直しなどで演出が止められたとき、飛んでいる矢を消す。
    private void OnCancelled()
    {
        if (activeArrow != null) Destroy(activeArrow);
        activeArrow = null;
    }
}