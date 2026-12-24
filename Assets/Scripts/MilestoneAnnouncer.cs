using UnityEngine;

[DisallowMultipleComponent]
public class MilestoneAnnouncer : MonoBehaviour
{
    private static readonly int[] Floors = { 10, 25, 50, 75, 100, 125, 150, 175, 200, 250, 300 };
    private static readonly string[] FloorNames =
    {
        "First Steps!", "Vertical Village!", "Above the Clouds!", "Beyond the Skyline!",
        "Touching the Sky!", "Air Traffic!", "City of Stars!", "Edge of the Atmosphere!",
        "Space Reached!", "Cosmic Architect!", "Beyond Infinity!"
    };
    // The floor milestones are also shown in the achievement list. The four named
    // achievements below them have separate progress and persistent unlock keys.
    private static readonly string[] AchievementNames =
    {
        "First Steps!", "Vertical Village!", "Above the Clouds!", "Beyond the Skyline!", "Touching the Sky!",
        "Air Traffic!", "City of Stars!", "Edge of the Atmosphere!", "Space Reached!", "Cosmic Architect!",
        "Beyond Infinity!", "To Infinity", "Perfect Placement", "On a Roll", "Persistent Builder", "Tower Legend"
    };
    private static readonly string[] AchievementDescriptions =
    {
        "Reach 10 floors", "Reach 25 floors", "Reach 50 floors", "Reach 75 floors", "Reach 100 floors",
        "Reach 125 floors", "Reach 150 floors", "Reach 175 floors", "Reach 200 floors", "Reach 250 floors",
        "Reach 300 floors", "Reach space for the first time", "Make your first perfect placement",
        "Make 5 perfect placements in a row", "Play 10 games", "Reach 300 floors"
    };
    private const string Key = "TowerUp_Achievement_";
    private const int ToInfinityIndex = 11;
    private const int PerfectPlacementIndex = 12;
    private const int OnARollIndex = 13;
    private const int PersistentBuilderIndex = 14;
    private const int TowerLegendIndex = 15;
    private const float MessageDuration = 3.2f;
    private const float FadeInDuration = 0.3f;
    private const float FadeOutStart = 2.55f;
    private int nextMilestoneIndex;
    private string activeMessage;
    private float shownAt;
    private bool isVisible;
    private GUIStyle messageStyle;
    private Vector2 messageScreenPosition;

    private void Awake() => messageScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

    public static int Count => Floors.Length;
    public static int AchievementCount => AchievementNames.Length;
    public static int GetFloor(int index) => Floors[index];
    public static string GetMessage(int index) => index >= 0 && index < FloorNames.Length ? FloorNames[index] : GetAchievementName(index);
    public static string GetAchievementName(int index) => AchievementNames[index];
    public static string GetAchievementDescription(int index) => AchievementDescriptions[index];

    private static string GetKey(int index)
    {
        if (index < Floors.Length) return Key + Floors[index];
        switch (index)
        {
            case ToInfinityIndex: return Key + "ToInfinity";
            case PerfectPlacementIndex: return Key + "PerfectPlacement";
            case OnARollIndex: return Key + "OnARoll";
            case PersistentBuilderIndex: return Key + "PersistentBuilder";
            case TowerLegendIndex: return Key + "TowerLegend";
            default: return Key + index;
        }
    }

    public static bool IsUnlocked(int index) => index >= 0 && index < AchievementCount && PlayerPrefs.GetInt(GetKey(index), 0) != 0;

    public static float GetProgress(int index, int floors, int streak)
    {
        if (index < Floors.Length)
            return Mathf.Clamp01((float)PlayerPrefs.GetInt("TowerUp_BestBlocks", floors) / Floors[index]);
        if (index == ToInfinityIndex) return Mathf.Clamp01((float)PlayerPrefs.GetInt("TowerUp_BestBlocks", floors) / 200f);
        if (index == PerfectPlacementIndex) return IsUnlocked(index) ? 1f : 0f;
        if (index == OnARollIndex) return Mathf.Clamp01((float)PlayerPrefs.GetInt("TowerUp_BestPerfectStreak", streak) / 5f);
        if (index == PersistentBuilderIndex) return Mathf.Clamp01(PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0) / 10f);
        return Mathf.Clamp01((float)PlayerPrefs.GetInt("TowerUp_BestBlocks", floors) / 300f);
    }

    public static string GetProgressText(int index, int floors, int streak)
    {
        if (index < Floors.Length) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), Floors[index]) + " / " + Floors[index] + " floors";
        if (index == ToInfinityIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), 200) + " / 200 floors";
        if (index == PerfectPlacementIndex) return IsUnlocked(index) ? "1 / 1" : "0 / 1";
        if (index == OnARollIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestPerfectStreak", streak), 5) + " / 5";
        if (index == PersistentBuilderIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0), 10) + " / 10 games";
        return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), 300) + " / 300 floors";
    }

    public static string GetCompactProgressText(int index, int floors, int streak)
    {
        if (index < Floors.Length) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), Floors[index]) + " / " + Floors[index];
        if (index == ToInfinityIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), 200) + " / 200";
        if (index == PerfectPlacementIndex) return IsUnlocked(index) ? "1 / 1" : "0 / 1";
        if (index == OnARollIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestPerfectStreak", streak), 5) + " / 5";
        if (index == PersistentBuilderIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0), 10) + " / 10";
        return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), 300) + " / 300";
    }

    public static string GetCurrentProgressText(int index, int floors, int streak)
    {
        if (index < Floors.Length) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), Floors[index]) + " REACHED";
        if (index == ToInfinityIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), 200) + " REACHED";
        if (index == PerfectPlacementIndex) return IsUnlocked(index) ? "1 DONE" : "0 DONE";
        if (index == OnARollIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestPerfectStreak", streak), 5) + " DONE";
        if (index == PersistentBuilderIndex) return Mathf.Min(PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0), 10) + " DONE";
        return Mathf.Min(PlayerPrefs.GetInt("TowerUp_BestBlocks", floors), 300) + " REACHED";
    }

    public static void Unlock(int index)
    {
        if (index < 0 || index >= AchievementCount) return;
        PlayerPrefs.SetInt(GetKey(index), 1);
        PlayerPrefs.Save();
    }

    public static void RecordPerfect(int streak)
    {
        Unlock(PerfectPlacementIndex);
        if (streak >= 5) Unlock(OnARollIndex);
    }

    public void ResetRun() { nextMilestoneIndex = 0; isVisible = false; }

    public static int GetNextAchievement(int floors, int streak)
    {
        int bestHeight = Mathf.Max(PlayerPrefs.GetInt("TowerUp_BestBlocks", 0), floors);
        for (int i = 0; i < Floors.Length; i++)
            if (bestHeight >= Floors[i]) Unlock(i);
        if (bestHeight >= 200) Unlock(ToInfinityIndex);
        if (bestHeight >= 300) Unlock(TowerLegendIndex);
        if (PlayerPrefs.GetInt("TowerUp_BestPerfectStreak", streak) >= 5) Unlock(OnARollIndex);
        if (PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0) >= 10) Unlock(PersistentBuilderIndex);
        for (int i = 0; i < AchievementCount; i++)
            if (!IsUnlocked(i)) return i;
        return -1;
    }

    public static int GetLatestAchievementForRun(int floors, int perfectStreak, int gamesPlayed)
    {
        int bestHeight = Mathf.Max(floors, PlayerPrefs.GetInt("TowerUp_BestBlocks", 0));
        int latest = -1;
        for (int i = 0; i < Floors.Length; i++)
            if (bestHeight >= Floors[i]) latest = i;
        if (bestHeight >= 200) latest = ToInfinityIndex;
        if (bestHeight >= 300) latest = TowerLegendIndex;
        if (latest >= 0) return latest;
        if (perfectStreak >= 5) latest = OnARollIndex;
        else if (perfectStreak > 0) latest = PerfectPlacementIndex;
        if (gamesPlayed == 10) latest = PersistentBuilderIndex;
        return latest;
    }

    public static bool IsFloorAchievement(int index) => index >= 0 && index < Floors.Length;
    public static string GetTargetText(int index)
    {
        if (IsFloorAchievement(index)) return Floors[index] + " FLOORS";
        if (index == ToInfinityIndex) return "REACH SPACE";
        if (index == OnARollIndex) return "5 PERFECTS";
        if (index == PersistentBuilderIndex) return "10 GAMES";
        if (index == TowerLegendIndex) return "300 FLOORS";
        return "1 PERFECT";
    }

    public void UpdateProgress(int landedBlocks)
    {
        if (isVisible) return;
        while (nextMilestoneIndex < Floors.Length && landedBlocks >= Floors[nextMilestoneIndex])
        {
            int index = nextMilestoneIndex++;
            Unlock(index);
            if (Floors[index] == 200) Unlock(ToInfinityIndex);
            if (Floors[index] == 300) Unlock(TowerLegendIndex);
            activeMessage = FloorNames[index];
            shownAt = Time.unscaledTime;
            isVisible = true;
            return;
        }
    }

    public void Hide() => isVisible = false;
    public void SetDisplayPosition(Camera camera, Vector3 worldPosition)
    {
        if (camera == null) return;
        Vector3 screen = camera.WorldToScreenPoint(worldPosition);
        messageScreenPosition = new Vector2(screen.x, Screen.height - screen.y);
    }

    private void OnGUI()
    {
        if (!isVisible) return;
        float elapsed = Time.unscaledTime - shownAt;
        if (elapsed >= MessageDuration) { isVisible = false; return; }
        if (messageStyle == null) messageStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / FadeInDuration));
        float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - FadeOutStart) / (MessageDuration - FadeOutStart)));
        float alpha = Mathf.Min(fadeIn, fadeOut);
        messageStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width / 22f, 28f, 52f));
        Rect rect = new Rect(12f, Mathf.Clamp(messageScreenPosition.y - 55f, 8f, Screen.height - 118f), Screen.width - 24f, 110f);
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
        GUI.Label(new Rect(rect.x + 3f, rect.y + 3f, rect.width, rect.height), activeMessage, messageStyle);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(rect, activeMessage, messageStyle);
        GUI.color = old;
    }
}
