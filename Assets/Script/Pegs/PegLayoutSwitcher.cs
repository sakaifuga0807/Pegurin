using System;
using System.Collections.Generic;
using UnityEngine;

//ステージの layout(StageConfig.layout)に合わせて、シーンに置いてあるペグの盤面を、アクティブ/非アクティブで切り替える。
//RunManager がステージを始めるたびに OnStageStarted を呼ぶので、それを受け取って、切り替える。
//
//【しくみ】
//・盤面は、シーンに置いたまま使う。ステージごとの位置の調整は、そのまま生きる。
//・ステージが始まったら、その layout の盤面だけをアクティブにして、ほかの盤面は非アクティブにする。
//・アクティブにした盤面は、属性を振り直して、全復活させる。
//・既存のスクリプト(BattleContext など)には、手を入れない。
public class PegLayoutSwitcher : MonoBehaviour
{
    //どの layout のとき、どの盤面(シーンにあるもの)を使うか。
    [Serializable]
    public struct BoardEntry
    {
        public PegLayoutType layout;
        public PegBoard board;      //シーンに置いてある盤面
    }

    [Header("参照")]
    [SerializeField] private RunManager runManager;     //ステージの開始を知らせてくれる

    [Header("layout と盤面の対応(シーンにある盤面を入れる)")]
    [SerializeField] private List<BoardEntry> boards = new List<BoardEntry>();

    private void OnEnable()
    {
        if (runManager == null)
        {
            Debug.LogWarning("[PegLayout] runManager が未設定のため、盤面を切り替えられません。");
            return;
        }
        runManager.OnStageStarted += HandleStageStarted;
    }

    private void OnDisable()
    {
        if (runManager != null) runManager.OnStageStarted -= HandleStageStarted;
    }

    private void HandleStageStarted(int stageIndex, StageConfig stage)
    {
        SwitchTo(stage.layout);
    }

    //指定した layout の盤面だけを、アクティブにする。
    public void SwitchTo(PegLayoutType layout)
    {
        PegBoard target = FindBoard(layout);
        if (target == null)
        {
            //対応する盤面が無いときは、今の盤面のまま続ける(ゲームを止めない)。
            Debug.LogWarning($"[PegLayout] layout「{layout}」に対応する盤面が、設定されていません。盤面は、そのままです。");
            return;
        }

        //ほかの盤面は、非アクティブにする。(同じ盤面を、複数の layout で使っていても、対象は消さない)
        foreach (BoardEntry entry in boards)
        {
            if (entry.board != null && entry.board != target) entry.board.gameObject.SetActive(false);
        }

        //対象の盤面を、アクティブにする。
        //(初めてアクティブになる盤面は、ここで Awake が走り、ペグの一覧が作られる)
        target.gameObject.SetActive(true);

        //属性を振り直して、全復活させる。
        target.AssignRandomEffectsToAllPegs();
        target.RefreshAllPegs();

        Debug.Log($"[PegLayout] 盤面を「{layout}」({target.name})に切り替えました。");
    }

    private PegBoard FindBoard(PegLayoutType layout)
    {
        foreach (BoardEntry entry in boards)
        {
            if (entry.layout == layout && entry.board != null) return entry.board;
        }
        return null;
    }
}