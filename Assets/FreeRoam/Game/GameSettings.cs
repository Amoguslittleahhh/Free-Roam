using UnityEngine;

// The player's options, kept between sessions (PlayerPrefs). Change a value, then call Save(): it stores everything and applies it.
public static class GameSettings
{
    public enum Quality { Auto, Low, Medium, High, Ultra }
    public static Quality Graphics;
    public static int RenderScale;            // percent of the screen's resolution, 0 = chosen by the quality level
    public static int FpsCap; public static bool VSync, FrameGen;   // FrameGen: a calculated picture between every two real ones, on screens of 100 Hz and more, with vertical sync
    public static float Fov, Sens, AimSens, Volume, UiScale, MapZoom;
    public static bool SprintToggle, AimToggle, InvertY, RadarTurns, Mph, ShowFps, Crosshair;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Load()
    {
        Graphics = (Quality)Mathf.Clamp(PlayerPrefs.GetInt("fr.quality", 0), 0, 4); RenderScale = PlayerPrefs.GetInt("fr.scale", 0);
        FpsCap = PlayerPrefs.GetInt("fr.cap", 0); VSync = PlayerPrefs.GetInt("fr.vsync", 1) == 1; FrameGen = PlayerPrefs.GetInt("fr.gen", 1) == 1;
        Fov = Mathf.Clamp(PlayerPrefs.GetFloat("fr.fov", 60f), 50f, 85f); Sens = Mathf.Clamp(PlayerPrefs.GetFloat("fr.sens", 1f), 0.2f, 3f); AimSens = Mathf.Clamp(PlayerPrefs.GetFloat("fr.aimsens", 0.7f), 0.2f, 1.5f);
        Volume = Mathf.Clamp01(PlayerPrefs.GetFloat("fr.volume", 1f)); UiScale = Mathf.Clamp(PlayerPrefs.GetFloat("fr.ui", 1f), 0.7f, 1.3f); MapZoom = Mathf.Clamp(PlayerPrefs.GetFloat("fr.radar", 1f), 0.6f, 1.6f);
        InvertY = PlayerPrefs.GetInt("fr.invert", 0) == 1; RadarTurns = PlayerPrefs.GetInt("fr.turn", 1) == 1; Mph = PlayerPrefs.GetInt("fr.mph", 0) == 1;
        SprintToggle = PlayerPrefs.GetInt("fr.sprint", 0) == 1; AimToggle = PlayerPrefs.GetInt("fr.aimkey", 0) == 1; ShowFps = PlayerPrefs.GetInt("fr.fps", 1) == 1; Crosshair = PlayerPrefs.GetInt("fr.cross", 1) == 1;
    }

    public static void Save()
    {
        void B(string k, bool v) => PlayerPrefs.SetInt(k, v ? 1 : 0);
        PlayerPrefs.SetInt("fr.quality", (int)Graphics); PlayerPrefs.SetInt("fr.scale", RenderScale); PlayerPrefs.SetInt("fr.cap", FpsCap);
        PlayerPrefs.SetFloat("fr.fov", Fov); PlayerPrefs.SetFloat("fr.sens", Sens); PlayerPrefs.SetFloat("fr.aimsens", AimSens); PlayerPrefs.SetFloat("fr.volume", Volume); PlayerPrefs.SetFloat("fr.ui", UiScale); PlayerPrefs.SetFloat("fr.radar", MapZoom);
        B("fr.vsync", VSync); B("fr.sprint", SprintToggle); B("fr.aimkey", AimToggle); B("fr.gen", FrameGen); B("fr.invert", InvertY); B("fr.turn", RadarTurns); B("fr.mph", Mph); B("fr.fps", ShowFps); B("fr.cross", Crosshair);
        PlayerPrefs.Save(); Apply();
    }

    public static void Reset()
    {
        foreach (var k in new[] { "quality", "scale", "cap", "vsync", "gen", "fov", "sens", "aimsens", "volume", "ui", "radar", "sprint", "aimkey", "invert", "turn", "mph", "fps", "cross" }) PlayerPrefs.DeleteKey("fr." + k);
        Load(); Save();
    }

    // test runs make no sound (the benchmark, and play in an Editor without a window), unless started with -sound
    static bool Silent => (Application.isBatchMode || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-perfbench") >= 0) && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-sound") < 0;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Hush() { if (Silent) AudioListener.volume = 0f; }

    public static void Apply()
    {
        AudioListener.volume = Silent ? 0f : Volume;
        Pace.Apply();
        GraphicsTier.ApplyQuality();
        Hud.ApplySettings();
    }

    public static float Speed(float kmh) => Mph ? kmh * 0.621371f : kmh;
    public static string SpeedUnit => Mph ? "mph" : "km/h";
    public static string Distance(float m) => Mph ? (m < 160f ? (m * 3.28084f).ToString("0") + " ft" : (m / 1609.34f).ToString("0.0") + " mi") : m < 1000f ? m.ToString("0") + " m" : (m / 1000f).ToString("0.0") + " km";
}
