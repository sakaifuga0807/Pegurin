using System.Collections;
using UnityEngine;
using Spine.Unity;


//プレイヤー（ナイト）の見た目。SpineのSkeletonAnimationを操作する。
public class PlayerView : MonoBehaviour
{
    [Header("つなぐもの(空ならBattleContextから取る)")]
    [SerializeField] private Player player;
    [SerializeField] private BattleStateMachine stateMachine;
    [SerializeField] private RunManager runManager;
    [Tooltip("空なら、このオブジェクトのSkeletonAnimationを使う")]
    [SerializeField] private SkeletonAnimation skeletonAnimation;

    [Header("Spineのアニメーション名")]
    [SerializeField] private string idleAnimation = "idle";
    [SerializeField] private string attackAnimation = "jump2";
    [SerializeField] private string hitAnimation = "down";
    [SerializeField] private string dieAnimation = "die2";
    [SerializeField] private string victoryAnimation = "jump";

    [Header("動きの設定")]
    [Tooltip("攻撃・ダメージの動きの後に待機状態に戻るまでの秒数")]
    [SerializeField] private float returnToIdleSeconds = 0.5f;

    [Tooltip("攻撃の動きを見せてから、ダメージを与えるまでの待ち時間")]
    [SerializeField] private float impactDelaySeconds = 0.3f;

    [Header("走る演出")]
    [Tooltip("弾みの高さ(ワールド単位)")]
    [SerializeField] private float bounceHeight = 0.1f;
    [Tooltip("1秒当たりの弾む回数")]
    [SerializeField] private float bounceSpeed = 4f;

    [Header("飛び道具")]
    [Tooltip("飛ばすプレハブ。空なら飛ばさず待ち時間だけ")]
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("出す位置。空ならプレイヤーの位置の少し下")]
    [SerializeField] private Transform projectileOrigin;
    [SerializeField] private Vector3 originOffset = new Vector3(0f, 0.5f, 0f);
    [Tooltip("敵のカードの原点からの狙う位置のずれ。胴体の高さに合わせる")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.5f, 0f);
    [Tooltip("回転が始まってから、飛び道具を出すまでの秒数")]
    [SerializeField] private float launchDelaySeconds = 0.15f;
    [Tooltip("飛ぶ時間")]
    [SerializeField] private float flightSeconds = 0.5f;
    [Tooltip("届いてから消すまでの秒数")]
    [SerializeField] private float destroyAfterArriveSeconds = 0.5f;
    [Tooltip("空なら、シーンから探す")]
    [SerializeField] private EnemyLaneView enemyLaneView;

    [Header("確認用")]
    [SerializeField] private bool logStates = false;

    private int lastHp = -1;
    private bool dead;
    private Coroutine returnRoutine;

    private Coroutine runRoutine;
    private Vector3 runBasePosition;
    private float runSpeedScale=1f;
    private float runHeightScale=1f;
    private GameObject activeProjectile;

    private void Awake()
    {
        if (skeletonAnimation == null) skeletonAnimation = GetComponentInChildren<SkeletonAnimation>();
    }

    private void Start()
    {
        var context = BattleContext.Current;
        if (context != null)
        {
            if (player == null) player = context.Player;
            if (stateMachine == null) stateMachine = context.BattleStateMachine;
            if (runManager == null) runManager = context.RunManager;
        }

        if (enemyLaneView == null)
        {
            enemyLaneView = FindFirstObjectByType<EnemyLaneView>();
        }

        if (skeletonAnimation == null)
        {
            Debug.LogWarning("PlayerView:SkeletonAnimationがないです。");
            return;
        }

        if (player != null) { player.OnHpChanged += OnHpChanged; player.OnDied += OnDied; }
        var director = BattleDirector.Instance;
        director.Register(Beat.PlayerAttack, OnPlayerAttackBeat);
        director.Cancelled += OnDirectorCancelled;
        if (runManager != null)
        {
            runManager.OnRunStarted += OnReset;
            runManager.OnReturnedToTitle += OnReset;
            runManager.OnRunCleared += OnCleared;
        }
        PlayLoop(idleAnimation);
    }

    private void OnDestroy()
    {
        if (player != null) { player.OnHpChanged -= OnHpChanged; player.OnDied -= OnDied; }
        var director = BattleDirector.Existing;
        if (director != null)
        {
            director.Unregister(Beat.PlayerAttack, OnPlayerAttackBeat);
            director.Cancelled -= OnDirectorCancelled;
        }

        if (runManager != null)
        {
            runManager.OnRunStarted -= OnReset;
            runManager.OnReturnedToTitle -= OnReset;
            runManager.OnRunCleared -= OnCleared;
        }
    }

    //HPが減った時。
    private void OnHpChanged(int current, int max)
    {
        int previous = lastHp;
        lastHp = current;

        if (previous < 0) return;
        if (current <= 0) return;
        if (current < previous) PlayOneShot(hitAnimation);
    }

    private void OnDied()
    {
        EndRun();
        dead = true;
        StopReturn();
        PlayLoop(dieAnimation);
    }

    //プレイヤーの攻撃の節目。動きを再生して、飛び道具が手前の敵へ届くまで待つ。
    private IEnumerator OnPlayerAttackBeat(object data)
    {
        PlayOneShot(attackAnimation);

        var director = BattleDirector.Instance;
        int generation = director.Generation;

        //飛び道具がない、または狙う先が取れないときは、待つだけ。
        Vector3 targetPos = default;
        bool canFly = projectilePrefab != null
        && data is HitEnemyBeat beat
        && enemyLaneView != null
        && enemyLaneView.TryGetCardPosition(beat.Target, out targetPos);
        if (!canFly)
        {
            yield return director.Wait(impactDelaySeconds);
            yield break;
        }

        //回転が始まってから、少し待って出す。
        yield return director.Wait(launchDelaySeconds);
        if (director.Generation != generation) yield break;

        Vector3 start = projectileOrigin != null
        ? projectileOrigin.position
        : transform.position + originOffset;
        Vector3 end = targetPos + targetOffset;

        //敵の方向を向けて出す。
        Vector3 direction = end - start;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var instance = Instantiate(projectilePrefab, start, Quaternion.Euler(0f, 0f, angle));
        activeProjectile = instance;

        //届くまで飛ばす。
        float elapsed = 0f;
        while (elapsed < flightSeconds)
        {
            if (instance == null) yield break;
            elapsed += Time.deltaTime;
            instance.transform.position = Vector3.Lerp(start, end, Mathf.Clamp01(elapsed / flightSeconds));
            yield return null;
        }

        //届いたら、少し後に消す。ここで節目が終わり、敵にダメージが入る。
        if (instance != null)
        {
            instance.transform.position = end;
            Destroy(instance, destroyAfterArriveSeconds);
        }
        activeProjectile = null;
    }

    //やり直し、タイトルへ戻るなどで演出が止められたときに、飛んでいる最中のものを消す。
    private void OnDirectorCancelled()
    {
        EndRun();
        if (activeProjectile != null)
        {
            Destroy(activeProjectile);
        }
        activeProjectile = null;
    }

    private void OnCleared()
    {
        EndRun();
        StopReturn();
        PlayLoop(victoryAnimation);
    }

    //ラン開始、タイトルへ戻った時に待機状態に戻す。
    private void OnReset()
    {
        EndRun();
        dead = false;
        lastHp = -1;
        StopReturn();
        PlayLoop(idleAnimation);
    }

    //一回だけ再生して、少ししたら待機状態に戻す。
    private void PlayOneShot(string animName)
    {
        if (dead || string.IsNullOrEmpty(animName)) return;

        PlayAnimation(animName, false);
        StopReturn();
        returnRoutine = StartCoroutine(ReturnToIdleRoutine());
    }

    //待機に戻らない動き（待機、やられ、勝利）。
    private void PlayLoop(string animName)
    {
        if (string.IsNullOrEmpty(animName)) return;
        PlayAnimation(animName, true);
    }

    private IEnumerator ReturnToIdleRoutine()
    {
        yield return new WaitForSeconds(returnToIdleSeconds);
        returnRoutine = null;
        if (!dead) PlayLoop(idleAnimation);
    }

    private void StopReturn()
    {
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }
    }

    //走る演出の開始。体を弾ませる。
    public void BeginRun(float speedScale=1f,float heightScale=1f)
    {
        if (dead) return;
        runSpeedScale=speedScale;
        runHeightScale=heightScale;
        StopReturn();
        EndRun();
        runBasePosition = transform.localPosition;
        PlayLoop(idleAnimation);
        runRoutine = StartCoroutine(BounceRoutine());
    }

    //走る演出の終了。位置をもとに戻して待機に戻す。
    public void EndRun()
    {
        if (runRoutine == null) return;
        StopCoroutine(runRoutine);
        runRoutine = null;
        transform.localPosition = runBasePosition;
        if (!dead) PlayLoop(idleAnimation);
    }

    private IEnumerator BounceRoutine()
    {
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime * bounceSpeed*runSpeedScale;
            float y = Mathf.Abs(Mathf.Sin(t * Mathf.PI)) * bounceHeight*runHeightScale;
            transform.localPosition = runBasePosition + new Vector3(0f, y, 0f);
            yield return null;
        }
    }

    //Animatorの状態を、名前で再生する。
    private void PlayAnimation(string animName, bool loop)
    {
        if (skeletonAnimation == null || string.IsNullOrEmpty(animName)) return;

        skeletonAnimation.AnimationState.SetAnimation(0, animName, loop);
        if (logStates) Debug.Log($"[Player Animation]{animName}(Loop:{loop})");
    }

    //確認用。
    [ContextMenu("テスト:待機")] private void TestIdle() { dead = false; PlayLoop(idleAnimation); }
    [ContextMenu("テスト:攻撃")] private void TestAttack() { PlayOneShot(attackAnimation); }
    [ContextMenu("テスト:ダメージ")] private void TestHit() { PlayOneShot(hitAnimation); }
    [ContextMenu("テスト:やられ")] private void TesDie() { OnDied(); }
    [ContextMenu("テスト:勝利")] private void TestVictory() { OnCleared(); }
    [ContextMenu("テスト:走る開始")] private void TestRunBegin() { BeginRun(); }
    [ContextMenu("テスト:走る終了")] private void TestRunEnd() { EndRun(); }
}