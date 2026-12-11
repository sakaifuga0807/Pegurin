using TMPro;
using UnityEngine;

public class PlayerHPText : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Player player;
    [SerializeField] private Transform playerTransform;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private Canvas targetCanvas;

    [Header("位置調整")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.3f, 0f);

    private int lastHp = -1;
    private int lastMaxHp = -1;

    private void Start()
    {
        if (player != null && playerTransform != null)
        {
            UpdateHpPosition();
            UpdateHpText();
        }
    }

    public void SetPlayer(Player target, Transform targetTransform)
    {
        player = target;
        playerTransform = targetTransform;
        lastHp = -1;

        bool hasTarget = player != null && playerTransform != null;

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
        if (player == null || playerTransform == null || targetCanvas == null || hpText == null)
            return;

        if (player.CurrentHp <= 0)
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
        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 worldPosition = playerTransform.position + offset;

        // ワールド座標からスクリーン座標へ変換
        Vector3 screenPosition = cam.WorldToScreenPoint(worldPosition);

        // スクリーン座標からCanvas内の座標へ変換
        Camera uiCamera = targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            targetCanvas.transform as RectTransform,
            screenPosition,
            uiCamera,
            out Vector2 localPosition
        );

        // Canvas内のTextMeshPro本体を移動させる
        hpText.rectTransform.localPosition = localPosition;
    }

    private void UpdateHpText()
    {
        if (hpText == null || player == null)
            return;

        if (player.CurrentHp != lastHp || player.MaxHp != lastMaxHp)
        {
            lastHp = player.CurrentHp;
            lastMaxHp = player.MaxHp;
            hpText.text = $"{lastHp} / {lastMaxHp}";
        }
    }
}