using UnityEngine;

//ゲームの設定(音量など)の保存と読み込み。PlayerPrefsに入れるので、次に起動したときも残る。
public static class GameSettings
{
    private const string MasterKey = "settings.volume.master";
    private const string BgmKey = "settings.volume.bgm";
    private const string SeKey = "settings.volume.se";

    //保存した音量を読む。保存がなければ、渡した値(初期値)のまま。
    public static void LoadVolumes(ref float master, ref float bgm, ref float se)
    {
        master = Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, master));
        bgm = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmKey, bgm));
        se = Mathf.Clamp01(PlayerPrefs.GetFloat(SeKey, se));
    }

    public static void SaveVolumes(float master, float bgm, float se)
    {
        PlayerPrefs.SetFloat(MasterKey, master);
        PlayerPrefs.SetFloat(BgmKey, bgm);
        PlayerPrefs.SetFloat(SeKey, se);
        PlayerPrefs.Save();
    }

    //保存した音量を消す(初期値に戻す)。
    public static void ClearVolumes()
    {
        PlayerPrefs.DeleteKey(MasterKey);
        PlayerPrefs.DeleteKey(BgmKey);
        PlayerPrefs.DeleteKey(SeKey);
    }
}