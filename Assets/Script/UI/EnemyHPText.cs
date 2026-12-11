
using TMPro;
using UnityEngine;

public class EnemyHPText : MonoBehaviour
{
    private Enemy enemy;
    private Transform enemyTransform;

    [Header("表示設定")]
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Canvas targetCanvas;

    [SerializeField]
    private Vector3 offset = new Vector3(0f, 1.3f, 0f);

    public void SetEnemy(Enemy target, Transform targetTransform)
    {
        enemy = target;
        enemyTransform = targetTransform;

        bool hasTarget = enemy != null && enemyTransform != null;

        if (hpText != null)
        {
            hpText.text = "";
            hpText.gameObject.SetActive(hasTarget);
        }

        gameObject.SetActive(hasTarget);

        if (hasTarget)
        {
            UpdateHpPosition();
            UpdateHpText();
        }
    }
    private void LateUpdate()
    {
    
        if (enemy == null || enemyTransform == null || targetCanvas == null || hpText == null)
            return;
        // 敵のHPが0以下なら表示を消す
        if (enemy.CurrentHp <= 0)
        {
            hpText.gameObject.SetActive(false);
            return;
        }

        hpText.gameObject.SetActive(true);

        UpdateHpPosition();
        UpdateHpText();
    }

    private void UpdateHpPosition()
    {
        Vector3 worldPosition = enemyTransform.position + offset;
        worldPosition.y += enemy.Data.HpBarOffsetY;

        // ワールド座標からスクリーン座標へ変換
        Vector3 screenPosition =
            Camera.main.WorldToScreenPoint(worldPosition);

        // スクリーン座標からCanvas内の座標へ変換
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            targetCanvas.transform as RectTransform,
            screenPosition,
            null,
            out Vector2 localPosition
        );

        // Canvas内のTextMeshPro本体を移動させる
        hpText.rectTransform.localPosition = localPosition;
    }

    private void UpdateHpText()
    {
        if (hpText == null || enemy == null || enemy.Data == null)
            return;

        hpText.text =
            $"{enemy.CurrentHp} / {enemy.Data.MaxHp}";
    }
}