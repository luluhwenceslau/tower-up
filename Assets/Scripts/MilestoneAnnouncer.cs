using UnityEngine;

[DisallowMultipleComponent]
public class MilestoneAnnouncer : MonoBehaviour
{
    private static readonly int[] Floors = { 5, 12, 20, 30, 45, 60, 80, 105, 130, 160, 200 };

    // Primeiro as conquistas de andares (mesma ordem de Floors), depois as especiais.
    private static readonly string[] Names =
    {
        "FIRST STEPS!", "VERTICAL VILLAGE!", "ABOVE THE CLOUDS!", "BEYOND THE SKYLINE!",
        "TOUCHING THE SKY!", "AIR TRAFFIC!", "CITY OF STARS!", "EDGE OF THE ATMOSPHERE!",
        "SPACE REACHED!", "COSMIC ARCHITECT!", "BEYOND INFINITY!",
        "TO INFINITY", "PERFECT PLACEMENT", "ON A ROLL", "PERSISTENT BUILDER", "TOWER LEGEND"
    };

    // Dados das especiais, na mesma ordem.
    private static readonly int[] SpecialTargets = { 200, 1, 5, 10, 300 };
    private static readonly string[] SpecialKeys =
        { "ToInfinity", "PerfectPlacement", "OnARoll", "PersistentBuilder", "TowerLegend" };
    private static readonly string[] SpecialDescriptions =
    {
        "REACH SPACE FOR THE FIRST TIME", "MAKE YOUR FIRST PERFECT PLACEMENT",
        "MAKE 5 PERFECT PLACEMENTS IN A ROW", "PLAY 10 GAMES", "REACH 300 FLOORS"
    };
    private static readonly string[] SpecialTargetTexts =
        { "REACH SPACE", "1 PERFECT", "5 PERFECTS", "10 GAMES", "300 FLOORS" };

    private const string Key = "TowerUp_Achievement_";
    private const string BestBlocksKey = "TowerUp_BestBlocks";
    private const string BestStreakKey = "TowerUp_BestPerfectStreak";
    private const string GamesKey = "TowerUp_GamesPlayed";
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

    public static int Count => Floors.Length;
    public static int AchievementCount => Names.Length;
    public static int GetFloor(int index) => Floors[index];
    public static string GetMessage(int index) => Names[index];
    public static string GetAchievementName(int index) => Names[index];
    public static bool IsFloorAchievement(int index) => index >= 0 && index < Floors.Length;

    public static string GetAchievementDescription(int index) =>
        IsFloorAchievement(index) ? "REACH " + Floors[index] + " FLOORS" : SpecialDescriptions[index - Floors.Length];

    public static string GetTargetText(int index) =>
        IsFloorAchievement(index) ? Floors[index] + " FLOORS" : SpecialTargetTexts[index - Floors.Length];

    private static int Target(int index) =>
        IsFloorAchievement(index) ? Floors[index] : SpecialTargets[index - Floors.Length];

    private static string GetKey(int index) =>
        IsFloorAchievement(index) ? Key + Floors[index] : Key + SpecialKeys[index - Floors.Length];

    public static bool IsUnlocked(int index) =>
        index >= 0 && index < AchievementCount && PlayerPrefs.GetInt(GetKey(index), 0) != 0;

    private static int Value(int index, int floors, int streak)
    {
        switch (index)
        {
            case PerfectPlacementIndex: return IsUnlocked(index) ? 1 : 0;
            case OnARollIndex: return PlayerPrefs.GetInt(BestStreakKey, streak);
            case PersistentBuilderIndex: return PlayerPrefs.GetInt(GamesKey, 0);
            default: return PlayerPrefs.GetInt(BestBlocksKey, floors);
        }
    }

    private static int CappedValue(int index, int floors, int streak) =>
        Mathf.Min(Value(index, floors, streak), Target(index));

    public static float GetProgress(int index, int floors, int streak) =>
        Mathf.Clamp01((float)Value(index, floors, streak) / Target(index));

    public static string GetCompactProgressText(int index, int floors, int streak) =>
        CappedValue(index, floors, streak) + " / " + Target(index);

    public static string GetProgressText(int index, int floors, int streak)
    {
        string unit = index == PersistentBuilderIndex ? " games"
            : index == PerfectPlacementIndex || index == OnARollIndex ? "" : " floors";
        return GetCompactProgressText(index, floors, streak) + unit;
    }

    public static string GetCurrentProgressText(int index, int floors, int streak)
    {
        bool done = index == PerfectPlacementIndex || index == OnARollIndex || index == PersistentBuilderIndex;
        return CappedValue(index, floors, streak) + (done ? " DONE" : " REACHED");
    }

    public static void Unlock(int index)
    {
        if (index < 0 || index >= AchievementCount || IsUnlocked(index)) return;
        PlayerPrefs.SetInt(GetKey(index), 1);
        PlayerPrefs.Save();
    }

    public static void RecordPerfect(int streak)
    {
        Unlock(PerfectPlacementIndex);
        if (streak >= 5) Unlock(OnARollIndex);
    }

    public static int GetNextAchievement(int floors, int streak)
    {
        int bestHeight = Mathf.Max(PlayerPrefs.GetInt(BestBlocksKey, 0), floors);
        for (int i = 0; i < Floors.Length; i++)
            if (bestHeight >= Floors[i]) Unlock(i);
        if (bestHeight >= 200) Unlock(ToInfinityIndex);
        if (bestHeight >= 300) Unlock(TowerLegendIndex);
        if (PlayerPrefs.GetInt(BestStreakKey, streak) >= 5) Unlock(OnARollIndex);
        if (PlayerPrefs.GetInt(GamesKey, 0) >= 10) Unlock(PersistentBuilderIndex);

        for (int i = 0; i < AchievementCount; i++)
            if (!IsUnlocked(i)) return i;
        return -1;
    }

    public static int GetLatestAchievementForRun(int floors, int perfectStreak, int gamesPlayed)
    {
        int bestHeight = Mathf.Max(floors, PlayerPrefs.GetInt(BestBlocksKey, 0));
        if (bestHeight >= 300) return TowerLegendIndex;
        if (bestHeight >= 200) return ToInfinityIndex;
        for (int i = Floors.Length - 1; i >= 0; i--)
            if (bestHeight >= Floors[i]) return i;
        if (gamesPlayed == 10) return PersistentBuilderIndex;
        if (perfectStreak >= 5) return OnARollIndex;
        return perfectStreak > 0 ? PerfectPlacementIndex : -1;
    }

    public bool UpdateProgress(int landedBlocks)
    {
        if (isVisible || nextMilestoneIndex >= Floors.Length || landedBlocks < Floors[nextMilestoneIndex])
            return false;

        int index = nextMilestoneIndex++;
        Unlock(index);
        if (Floors[index] >= 200) Unlock(ToInfinityIndex);
        activeMessage = Names[index];
        shownAt = Time.unscaledTime;
        isVisible = true;
        return true;
    }

    public void ResetRun() { nextMilestoneIndex = 0; isVisible = false; }
    public void Hide() => isVisible = false;

    public void SetDisplayPosition(Camera camera, Vector3 worldPosition)
    {
        if (camera == null) return;
        Vector3 screen = camera.WorldToScreenPoint(worldPosition);
        messageScreenPosition = new Vector2(screen.x, Screen.height - screen.y);
    }

    private void Awake() => messageScreenPosition = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

    private void OnGUI()
    {
        if (!isVisible) return;
        float elapsed = Time.unscaledTime - shownAt;
        if (elapsed >= MessageDuration) { isVisible = false; return; }

        if (messageStyle == null)
            messageStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        messageStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(Screen.width / 22f, 28f, 52f));

        float fadeIn = Mathf.SmoothStep(0f, 1f, elapsed / FadeInDuration);
        float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, (elapsed - FadeOutStart) / (MessageDuration - FadeOutStart));
        float alpha = Mathf.Min(fadeIn, fadeOut);
        Rect rect = new Rect(12f, Mathf.Clamp(messageScreenPosition.y - 55f, 8f, Screen.height - 118f), Screen.width - 24f, 110f);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, alpha * 0.8f);
        GUI.Label(new Rect(rect.x + 3f, rect.y + 3f, rect.width, rect.height), activeMessage, messageStyle);
        GUI.color = new Color(1f, 1f, 1f, alpha);
        GUI.Label(rect, activeMessage, messageStyle);
        GUI.color = old;
    }
}