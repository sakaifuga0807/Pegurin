using UnityEngine;

/*
 * 召喚。
 * 空きマスがなければ召喚をせずに通常攻撃をする。
 */

[CreateAssetMenu(fileName = "SummonAction", menuName = "Game/EnemyAction/Summon")]
public class SummonAction : EnemyAction
{
    [Tooltip("召喚する敵")]
    [SerializeField] private EnemyData summonTarget;

    //召喚できるか。
    private bool CanSummon(Enemy self, EnemyLane lane)
    {
        return lane.FindEmptyCellInFrontOf(self) != 0;
    }

    public override EnemyIntent GetIntent(Enemy self, EnemyLane lane)
    {
        if (!CanSummon(self, lane))
        {
            //満員で召喚できなかったら通常攻撃。
            return new EnemyIntent(EnemyIntentType.Attack, self.NormalAttackDamage);
        }
        return new EnemyIntent(EnemyIntentType.Summon);
    }

    public override int Execute(Enemy self, EnemyLane lane)
    {
        if (!CanSummon(self, lane))
        {
            //召喚せずに攻撃。
            return self.NormalAttackDamage;
        }

        if (summonTarget == null)
        {
            Debug.LogError("SummonActionのSummon Targetが未設定です。");
            return 0;
        }
        return 0;
    }

    //演出の後に召喚する。
    public override void AfterBeat(Enemy self, EnemyLane lane)
    {
        if (summonTarget == null || !CanSummon(self, lane)) return;
        lane.Spawn(summonTarget, lane.FindEmptyCellInFrontOf(self));
    }

    //射程外でも、前に空きマスがあれば召喚できる。
    public override bool CanActOutOfRange(Enemy self, EnemyLane lane)
    {
        return CanSummon(self, lane);
    }
}
