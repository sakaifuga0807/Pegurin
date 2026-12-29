using UnityEngine;

//画面の揺れ。どこらからでも、CameraShake.Play(強さ,秒)で呼べる。
//強さの目安。弱0.05/中0.15/強0.3
public class CameraShake:MonoBehaviour
{
    public static CameraShake Instance{get; private set;}

    [Tooltip("すべての揺れの強さにかける倍率。揺れが弱いと感じたら上げる")]
    [SerializeField] private float strengthScale=3f;

    private Vector3 basePosition;
    private float strength;
    private float duration;
    private float remaining;
    private bool shaking;
    private float rumble;
    private float rumbleExpireTime;

    private void Awake()
    {
        Instance=this;
        basePosition=transform.localPosition;
    }

    private void OnDestroy()
    {
        if(Instance==this) Instance=null;
    }
    
    //カメラがシーンになくても、エラーにならない。
    public static void Play(float power,float seconds)
    {
        if(Instance!=null) Instance.Shake(power,seconds);
    }
    public static void SetRumble(float power)
    {
        if (Instance == null) return;
        Instance.rumble = power;
        Instance.rumbleExpireTime = Time.time + 0.2f;
    }

    private void Shake(float power,float seconds)
    {
        //今の揺れより弱い揺れは無視する。
        float currentPower=remaining>0f?strength*(remaining/duration):0f;
        if(power<currentPower) return;

        strength=power;
        duration=Mathf.Max(0.01f,seconds);
        remaining=duration;
    }

    private void LateUpdate()
    {
        //呼び続けられなくなったら、振動を止める。
        if (Time.time > rumbleExpireTime) rumble = 0f;

        //ドンという一発の揺れ（だんだん弱まる）。
        float burst = 0f;
        if (remaining > 0f)
        {
            remaining -= Time.deltaTime;
            burst = strength * Mathf.Clamp01(remaining / duration);
        }

        float total = (burst + rumble) * strengthScale;
        if (total <= 0f)
        {
            if (shaking)
            {
                transform.localPosition = basePosition;
                shaking = false;
            }
            return;
        }

        Vector2 offset = Random.insideUnitCircle * total;
        offset.y *= 0.5f;   //横に細かく震える
        transform.localPosition = basePosition + new Vector3(offset.x, offset.y, 0f);
        shaking = true;
    }
    [ContextMenu("テスト:弱い揺れ")] private void TestWeak() { Shake(0.15f, 0.2f); }
    [ContextMenu("テスト:中くらいの揺れ")] private void TestMid() { Shake(0.4f, 0.35f); }
    [ContextMenu("テスト:強い揺れ")] private void TestStrong() { Shake(3f, 0.6f); }
}