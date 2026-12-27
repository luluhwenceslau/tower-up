using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameOverUI : MonoBehaviour
{
    private bool isVisible;
    private bool isPausedScreen;
    private float finalTime;
    private int finalBlocks;
    private int finalPerfectStreak;
    private float previousBestTime;
    private int previousBestBlocks;
    private int previousBestPerfectStreak;
    private Sprite clockIcon;
    private Sprite blockIcon;
    private Sprite[] achievementBadges;
    private Sprite unknownAchievementBadge;
    private GUIStyle titleStyle;
    private GUIStyle outlineStyle;
    private GUIStyle resultStyle;
    private GUIStyle recordStyle;
    private GUIStyle achievementStyle;
    private GUIStyle lockedStyle;
    private GUIStyle dividerStyle;
    private GUIStyle metricStarStyle;
    private Texture2D restartButtonTexture;
    private Texture2D restartArrowTexture;
    private Texture2D homeIconTexture;
    private Texture2D playIconTexture;
    private Texture2D progressCircleTexture;
    private Texture2D panelTexture;
    private Texture2D recordTrophyTexture;
    private int nextAchievement = -1;
    private int currentAchievement = -1;
    private Action menuAction;
    private Action restartAction;
    private Action resumeAction;
    private static readonly Color[] TitleColors =
    {
        new Color(1f, 0.48f, 0.50f),
        new Color(1f, 0.69f, 0.42f),
        new Color(1f, 0.83f, 0.43f),
        new Color(0.56f, 0.83f, 0.62f),
        new Color(0.46f, 0.76f, 0.96f),
        new Color(0.63f, 0.63f, 0.96f),
        new Color(0.82f, 0.59f, 0.94f),
        new Color(1f, 0.55f, 0.72f),
    };

    public void SetClockIcon(Sprite icon)
    {
        clockIcon = icon;
    }

    public void SetBlockIcon(Sprite icon)
    {
        blockIcon = icon;
    }

    public void SetAchievementBadges(Sprite[] badges, Sprite unknownBadge)
    {
        achievementBadges = badges;
        unknownAchievementBadge = unknownBadge;
    }

    public void SetActions(Action onRestart, Action onMenu, Action onResume)
    {
        restartAction = onRestart;
        menuAction = onMenu;
        resumeAction = onResume;
    }

    public void Hide()
    {
        isVisible = false;
    }

    public void Show(
        float elapsedTime,
        int blocks,
        int perfectStreak,
        float bestTime,
        int bestBlocks,
        int bestPerfectStreak,
        int nextAchievementIndex,
        int currentAchievementIndex
    )
    {
        isVisible = true;
        isPausedScreen = false;
        finalTime = elapsedTime;
        finalBlocks = blocks;
        finalPerfectStreak = perfectStreak;
        previousBestTime = bestTime;
        previousBestBlocks = bestBlocks;
        previousBestPerfectStreak = bestPerfectStreak;
        nextAchievement = nextAchievementIndex;
        currentAchievement = currentAchievementIndex;
    }

    public void ShowPaused(float elapsedTime, int blocks, int perfectStreak)
    {
        isVisible = true;
        isPausedScreen = true;
        finalTime = elapsedTime;
        finalBlocks = blocks;
        finalPerfectStreak = perfectStreak;
    }

    private void OnGUI()
    {
        if (!isVisible)
            return;

        EnsureStyles();

        float panelWidth = Mathf.Min(Screen.width * 0.94f, 980f);
        float panelHeight = Mathf.Min(Screen.height * 0.98f, 1160f);
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight
        );
        GUI.DrawTexture(panel, panelTexture, ScaleMode.StretchToFill, true);

        float padding = GetPanelPadding(panelWidth);
        float gap = Mathf.Clamp(panelHeight * 0.012f, 6f, 14f);
        float verticalPadding = isPausedScreen ? panelHeight * 0.12f : padding;
        float bottom = panel.yMax - verticalPadding;
        float y = panel.y + verticalPadding;
        float titleHeight = isPausedScreen
            ? Mathf.Clamp(panelHeight * 0.15f, 78f, 124f)
            : Mathf.Clamp(panelHeight * 0.13f, 62f, 108f);
        titleStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(panelWidth / 9.2f, 44f, 78f));
        outlineStyle.fontSize = titleStyle.fontSize;
        DrawColorfulTitle(isPausedScreen ? "PAUSED" : "GAME OVER", y, titleHeight);
        y += titleHeight + gap;

        float metricsHeight = panelWidth * (isPausedScreen ? 0.19f : 0.21f);
        if (isPausedScreen)
            y = panel.y + (panel.height - metricsHeight) * 0.5f;
        string[] metricLabels = { "TIME", "BLOCKS", "PERFECT STREAK" };
        DrawMetricColumns(
            metricLabels,
            new[] { FormatTime(finalTime), finalBlocks.ToString(), finalPerfectStreak.ToString() },
            y,
            metricsHeight,
            resultStyle,
            48f
        );
        y += metricsHeight + gap * 0.55f;
        if (!isPausedScreen)
        {
            float dividerHeight = 22f;
            DrawRecordDivider(y, dividerHeight);
            y += dividerHeight + gap * 0.45f;

            float recordsHeight = panelWidth * 0.16f;
            DrawMetricColumns(
                metricLabels,
                new[]
                {
                    previousBestTime > 0f ? FormatTime(previousBestTime) : "--:--",
                    previousBestBlocks > 0 ? previousBestBlocks.ToString() : "--",
                    previousBestPerfectStreak > 0 ? previousBestPerfectStreak.ToString() : "--",
                },
                y,
                recordsHeight,
                recordStyle,
                40f
            );
            y += recordsHeight + gap;
        }

        float gridWidth = panelWidth - padding * 2f;
        float buttonGap = Mathf.Clamp(panelWidth * 0.025f, 14f, 24f);
        float restartSize = isPausedScreen
            ? Mathf.Clamp((panelWidth - padding * 2f - buttonGap * 2f) / 3f, 58f, 106f)
            : Mathf.Clamp(panelWidth * 0.13f, 64f, 112f);
        float restartY = bottom - restartSize;
        if (!isPausedScreen)
        {
            Rect nextRect = new Rect(
                panel.x + padding,
                y,
                gridWidth,
                Mathf.Max(80f, restartY - y - gap)
            );
            DrawNextAchievement(nextRect);
        }
        int buttonCount = isPausedScreen ? 3 : 2;
        float buttonGroupWidth = restartSize * buttonCount + buttonGap * (buttonCount - 1);
        float buttonGroupX = panel.center.x - buttonGroupWidth * 0.5f;
        DrawHomeButton(buttonGroupX, restartY, restartSize);
        if (isPausedScreen)
        {
            DrawResumeButton(buttonGroupX + restartSize + buttonGap, restartY, restartSize);
            DrawRestartButton(buttonGroupX + (restartSize + buttonGap) * 2f, restartY, restartSize);
        }
        else
            DrawRestartButton(buttonGroupX + restartSize + buttonGap, restartY, restartSize);
    }

    private void DrawNextAchievement(Rect rect)
    {
        float h = rect.height;
        Color muted = new Color(0.65f, 0.72f, 0.82f);
        Rect Line(float top, float height) =>
            new Rect(rect.x, rect.y + h * top, rect.width, h * height);

        DrawText(
            Line(0f, 0.10f),
            currentAchievement >= 0 ? "CURRENT RECORD" : "ACHIEVEMENT",
            h * 0.075f,
            muted
        );
        if (currentAchievement >= 0)
            DrawText(
                Line(0.11f, 0.18f),
                MilestoneAnnouncer.GetAchievementName(currentAchievement),
                h * 0.15f,
                new Color(1f, 0.82f, 0.36f)
            );

        if (nextAchievement < 0)
        {
            DrawText(Line(0.55f, 0.20f), "ALL ACHIEVEMENTS UNLOCKED!", h * 0.09f, Color.white);
            return;
        }

        DrawText(Line(0.40f, 0.10f), "NEXT ACHIEVEMENT", h * 0.075f, muted);

        Sprite badge = unknownAchievementBadge;
        if (
            MilestoneAnnouncer.IsUnlocked(nextAchievement)
            && achievementBadges != null
            && nextAchievement < achievementBadges.Length
            && achievementBadges[nextAchievement] != null
        )
            badge = achievementBadges[nextAchievement];

        float size = h * 0.17f;
        float badgeY = rect.y + h * 0.53f;
        if (badge != null)
            GameHUD.DrawSpriteIcon(badge, new Rect(rect.center.x - size - 4f, badgeY, size, size));
        DrawText(
            new Rect(rect.center.x + 4f, badgeY, size * 1.5f, size),
            "??",
            h * 0.11f,
            Color.white
        );

        Rect bar = new Rect(
            rect.x + 20f,
            rect.y + h * 0.78f,
            rect.width - 40f,
            Mathf.Max(8f, h * 0.045f)
        );
        DrawPill(bar, new Color(0.04f, 0.07f, 0.12f, 1f));
        float progress = MilestoneAnnouncer.GetProgress(
            nextAchievement,
            finalBlocks,
            finalPerfectStreak
        );
        if (progress > 0f)
            DrawPill(new Rect(bar.x, bar.y, bar.width * progress, bar.height), Color.white);

        DrawText(
            Line(0.86f, 0.12f),
            MilestoneAnnouncer.GetCompactProgressText(
                nextAchievement,
                finalBlocks,
                finalPerfectStreak
            ),
            h * 0.085f,
            Color.white
        );
    }

    private void DrawText(Rect rect, string text, float size, Color color)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.Max(9, Mathf.RoundToInt(size)),
            wordWrap = false,
            clipping = TextClipping.Overflow,
            padding = new RectOffset(),
        };
        s.normal.textColor = s.hover.textColor = color;
        float width = s.CalcSize(new GUIContent(text)).x;
        if (width > rect.width)
            s.fontSize = Mathf.FloorToInt(s.fontSize * rect.width / width);
        GUI.Label(rect, text, s);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
            return;

        int titleSize = Mathf.Clamp(Screen.width / 9, 48, 120);
        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = titleSize,
            fontStyle = FontStyle.Bold,
            padding = new RectOffset(0, 0, 0, 0),
            normal = { textColor = Color.white },
        };
        outlineStyle = new GUIStyle(titleStyle);
        resultStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = 48,
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white },
        };
        recordStyle = new GUIStyle(resultStyle)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 40,
            fontStyle = FontStyle.Bold,
        };
        dividerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 30,
            fontStyle = FontStyle.Bold,
            normal = { textColor = new Color(1f, 0.82f, 0.36f) },
        };
        metricStarStyle = new GUIStyle(dividerStyle)
        {
            fontSize = 36,
            normal = { textColor = new Color(1f, 0.82f, 0.36f) },
        };
        restartButtonTexture = CreateCartoonButtonTexture();
        restartArrowTexture = CreateRestartArrowTexture();
        homeIconTexture = CreateHomeIconTexture();
        playIconTexture = CreatePlayIconTexture();
        progressCircleTexture = CreateProgressCircleTexture();
        recordTrophyTexture = CreateRecordTrophyTexture(64);
        achievementStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 23,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            normal = { textColor = Color.white },
        };
        lockedStyle = new GUIStyle(achievementStyle) { fontSize = 25 };
        panelTexture = CreatePanelTexture();
    }

    private void DrawColorfulTitle(string text, float y, float height)
    {
        float totalWidth = 0f;
        for (int i = 0; i < text.Length; i++)
            totalWidth += titleStyle.CalcSize(new GUIContent(text[i].ToString())).x;

        float x = (Screen.width - totalWidth) * 0.5f;
        for (int i = 0; i < text.Length; i++)
        {
            string character = text[i].ToString();
            float width = titleStyle.CalcSize(new GUIContent(character)).x;
            Rect rect = new Rect(x, y, width, height);

            outlineStyle.normal.textColor = Color.black;
            outlineStyle.hover.textColor = Color.black;
            outlineStyle.active.textColor = Color.black;
            outlineStyle.focused.textColor = Color.black;
            for (int offsetX = -2; offsetX <= 2; offsetX++)
            for (int offsetY = -2; offsetY <= 2; offsetY++)
            {
                if (offsetX != 0 || offsetY != 0)
                    GUI.Label(
                        new Rect(x + offsetX, y + offsetY, width, height),
                        character,
                        outlineStyle
                    );
            }

            Color letterColor = TitleColors[i % TitleColors.Length];
            titleStyle.normal.textColor = letterColor;
            titleStyle.hover.textColor = letterColor;
            titleStyle.active.textColor = letterColor;
            titleStyle.focused.textColor = letterColor;
            GUI.Label(rect, character, titleStyle);
            x += width;
        }
    }

    private void DrawMetricColumns(
        string[] labels,
        string[] values,
        float y,
        float rowHeight,
        GUIStyle style,
        float iconSize
    )
    {
        Rect panel = GetPanelRect();
        float w = panel.width;
        float side = w * 0.08f;
        float columnWidth = (w - side * 2f) / 3f;
        float valueSize = w * (style == recordStyle ? 0.06f : 0.075f);
        float icon = w * 0.058f;

        for (int i = 0; i < 3; i++)
        {
            float x = panel.x + side + columnWidth * i;
            Rect iconRect = new Rect(x + (columnWidth - icon) * 0.5f, y, icon, icon);
            if (i == 0)
                GameHUD.DrawSpriteIcon(clockIcon, iconRect);
            else if (i == 1)
                DrawBlockGridIcon(iconRect);
            else
                DrawText(iconRect, "★", icon, new Color(1f, 0.82f, 0.36f));

            DrawText(
                new Rect(x, y + icon, columnWidth, w * 0.04f),
                labels[i],
                w * 0.028f,
                new Color(0.65f, 0.72f, 0.82f)
            );
            DrawText(
                new Rect(x, y + icon + w * 0.04f, columnWidth, w * 0.09f),
                values[i],
                valueSize,
                Color.white
            );
        }
    }

    private Rect GetPanelRect()
    {
        float width = Mathf.Min(Screen.width * 0.9f, 980f);
        float height = Mathf.Min(Screen.height * 0.96f, 1120f);
        return new Rect(
            (Screen.width - width) * 0.5f,
            (Screen.height - height) * 0.5f,
            width,
            height
        );
    }

    private static float GetPanelPadding(float panelWidth)
    {
        return Mathf.Clamp(panelWidth * 0.055f, 18f, 58f);
    }

    private static Texture2D CreatePanelTexture()
    {
        const int size = 128;
        var pixels = new Color32[size * size];
        const float radius = 18f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Abs(x - 63.5f) - (63.5f - radius);
            float dy = Mathf.Abs(y - 63.5f) - (63.5f - radius);
            float distance =
                Mathf.Sqrt(
                    Mathf.Max(dx, 0f) * Mathf.Max(dx, 0f) + Mathf.Max(dy, 0f) * Mathf.Max(dy, 0f)
                )
                + Mathf.Min(Mathf.Max(dx, dy), 0f)
                - radius;
            Color color =
                distance > 0f ? new Color(0, 0, 0, 0)
                : distance > -5f ? new Color(0.28f, 0.17f, 0.12f, 0.98f)
                : distance > -9f ? new Color(0.93f, 0.76f, 0.49f, 0.98f)
                : new Color(0.035f, 0.065f, 0.10f, 0.88f);
            pixels[y * size + x] = color;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void DrawRecordDivider(float y, float height)
    {
        const float lineWidth = 300f;
        const float starGap = 28f;
        const float lineHeight = 2f;
        float center = Screen.width * 0.5f;
        float lineY = y + height * 0.5f - lineHeight * 0.5f;
        float halfWidth = Mathf.Min(lineWidth, Screen.width * 0.7f) * 0.5f;
        Color previousColor = GUI.color;
        GUI.color = new Color(1f, 0.82f, 0.36f, 0.8f);
        GUI.DrawTexture(
            new Rect(center - halfWidth, lineY, halfWidth - starGap, lineHeight),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(center + starGap, lineY, halfWidth - starGap, lineHeight),
            Texture2D.whiteTexture
        );
        GUI.color = previousColor;
        float trophySize = Mathf.Min(height * 1.9f, 64f);
        GUI.color = new Color(1f, 0.82f, 0.36f, 1f);
        GUI.DrawTexture(
            new Rect(
                center - trophySize * 0.5f,
                y + (height - trophySize) * 0.5f,
                trophySize,
                trophySize
            ),
            recordTrophyTexture,
            ScaleMode.ScaleToFit,
            true
        );
        GUI.color = previousColor;
    }

    private static void DrawBlockGridIcon(Rect rect)
    {
        float gap = Mathf.Max(1f, rect.width * 0.09f);
        float tileSize = (Mathf.Min(rect.width, rect.height) - gap) * 0.5f;
        float totalSize = tileSize * 2f + gap;
        float left = rect.center.x - totalSize * 0.5f;
        float top = rect.center.y - totalSize * 0.5f;
        GUI.color = new Color(0.96f, 0.95f, 0.88f, 1f);
        GUI.DrawTexture(new Rect(left, top, tileSize, tileSize), Texture2D.whiteTexture);
        GUI.DrawTexture(
            new Rect(left + tileSize + gap, top, tileSize, tileSize),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(left, top + tileSize + gap, tileSize, tileSize),
            Texture2D.whiteTexture
        );
        GUI.DrawTexture(
            new Rect(left + tileSize + gap, top + tileSize + gap, tileSize, tileSize),
            Texture2D.whiteTexture
        );
        GUI.color = Color.white;
    }

    private static Texture2D CreateRecordTrophyTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
        };
        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool cup =
                y >= 12
                && y <= 35
                && x >= 17
                && x <= 47
                && Mathf.Abs(x - 32) <= 8 + (35 - y) * 0.22f;
            bool leftHandle =
                x >= 8 && x <= 20 && y >= 16 && y <= 31 && (x <= 12 || y <= 19 || y >= 28);
            bool rightHandle =
                x >= 44 && x <= 56 && y >= 16 && y <= 31 && (x >= 52 || y <= 19 || y >= 28);
            bool stem = x >= 28 && x <= 36 && y >= 34 && y <= 45;
            bool pedestal = x >= 20 && x <= 44 && y >= 45 && y <= 52;
            if (cup || leftHandle || rightHandle || stem || pedestal)
                pixels[(size - 1 - y) * size + x] = Color.white;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void DrawRestartButton(float x, float y, float size)
    {
        Rect buttonRect = new Rect(x, y, size, size);
        bool hovered = buttonRect.Contains(Event.current.mousePosition);
        bool clicked = GUI.Button(buttonRect, GUIContent.none, GUIStyle.none);
        bool pressed =
            Event.current.type == EventType.MouseDown
            && buttonRect.Contains(Event.current.mousePosition);
        Rect drawRect = pressed
            ? new Rect(buttonRect.x, buttonRect.y + 3f, size, size)
            : buttonRect;
        Color previousColor = GUI.color;

        GUI.color = new Color(0.18f, 0.12f, 0.09f, 0.45f);
        GUI.DrawTexture(new Rect(drawRect.x, drawRect.y + 7f, size, size), restartButtonTexture);
        GUI.color = hovered ? new Color(1.12f, 1.12f, 1.12f, 1f) : Color.white;
        GUI.DrawTexture(drawRect, restartButtonTexture);
        GUI.color = previousColor;

        GUI.DrawTexture(
            Inset(drawRect, size * 0.22f),
            restartArrowTexture,
            ScaleMode.ScaleToFit,
            true
        );

        if (clicked)
            restartAction?.Invoke();
    }

    private void DrawHomeButton(float x, float y, float size)
    {
        Rect buttonRect = new Rect(x, y, size, size);
        bool hovered = buttonRect.Contains(Event.current.mousePosition);
        bool clicked = GUI.Button(buttonRect, GUIContent.none, GUIStyle.none);
        bool pressed =
            Event.current.type == EventType.MouseDown
            && buttonRect.Contains(Event.current.mousePosition);
        Rect drawRect = pressed
            ? new Rect(buttonRect.x, buttonRect.y + 3f, size, size)
            : buttonRect;
        Color previousColor = GUI.color;
        GUI.color = new Color(0.18f, 0.12f, 0.09f, 0.45f);
        GUI.DrawTexture(new Rect(drawRect.x, drawRect.y + 7f, size, size), restartButtonTexture);
        GUI.color = hovered ? new Color(1.12f, 1.12f, 1.12f, 1f) : Color.white;
        GUI.DrawTexture(drawRect, restartButtonTexture);
        GUI.color = previousColor;
        GUI.DrawTexture(Inset(drawRect, size * 0.22f), homeIconTexture, ScaleMode.ScaleToFit, true);
        if (clicked)
            menuAction?.Invoke();
    }

    private void DrawResumeButton(float x, float y, float size)
    {
        Rect buttonRect = new Rect(x, y, size, size);
        bool hovered = buttonRect.Contains(Event.current.mousePosition);
        bool clicked = GUI.Button(buttonRect, GUIContent.none, GUIStyle.none);
        bool pressed =
            Event.current.type == EventType.MouseDown
            && buttonRect.Contains(Event.current.mousePosition);
        Rect drawRect = pressed
            ? new Rect(buttonRect.x, buttonRect.y + 3f, size, size)
            : buttonRect;
        Color previousColor = GUI.color;
        GUI.color = new Color(0.18f, 0.12f, 0.09f, 0.45f);
        GUI.DrawTexture(new Rect(drawRect.x, drawRect.y + 7f, size, size), restartButtonTexture);
        GUI.color = hovered ? new Color(1.12f, 1.12f, 1.12f, 1f) : Color.white;
        GUI.DrawTexture(drawRect, restartButtonTexture);
        GUI.color = previousColor;
        GUI.DrawTexture(Inset(drawRect, size * 0.22f), playIconTexture, ScaleMode.ScaleToFit, true);
        if (clicked)
            resumeAction?.Invoke();
    }

    private static Rect Inset(Rect rect, float amount)
    {
        return new Rect(
            rect.x + amount,
            rect.y + amount,
            rect.width - amount * 2f,
            rect.height - amount * 2f
        );
    }

    private static Texture2D CreateCartoonButtonTexture()
    {
        const int size = 128;
        const float cornerRadius = 24f;
        Color32[] pixels = new Color32[size * size];
        Color32 transparent = new Color32(0, 0, 0, 0);
        Color32 outline = new Color32(73, 43, 29, 255);
        Color32 innerFrame = new Color32(245, 218, 174, 255);
        Color32 topFill = new Color32(218, 157, 105, 255);
        Color32 bottomFill = new Color32(162, 96, 61, 255);

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float dx = Mathf.Abs(x - (size - 1) * 0.5f) - (size * 0.5f - cornerRadius);
            float dy = Mathf.Abs(y - (size - 1) * 0.5f) - (size * 0.5f - cornerRadius);
            float outsideX = Mathf.Max(dx, 0f);
            float outsideY = Mathf.Max(dy, 0f);
            float distance =
                Mathf.Sqrt(outsideX * outsideX + outsideY * outsideY)
                + Mathf.Min(Mathf.Max(dx, dy), 0f)
                - cornerRadius;

            Color32 pixel = transparent;
            if (distance <= 0f)
            {
                if (distance > -10f)
                    pixel = outline;
                else if (distance > -18f)
                    pixel = innerFrame;
                else
                {
                    float verticalBlend = 1f - (float)y / (size - 1);
                    pixel = Color32.Lerp(topFill, bottomFill, verticalBlend);
                }
            }

            pixels[y * size + x] = pixel;
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Texture2D CreateRestartArrowTexture()
    {
        const int size = 128;
        const float center = 64f;
        const float radius = 38f;
        const float strokeRadius = 5f;
        const float startAngle = 40f;
        const float endAngle = 310f;
        var pixels = new Color32[size * size];
        Color32 clear = new Color32(255, 255, 255, 0);
        Color32 white = new Color32(255, 255, 255, 255);
        Vector2 centerPoint = new Vector2(center, center);
        float startRadians = startAngle * Mathf.Deg2Rad;
        float endRadians = endAngle * Mathf.Deg2Rad;
        Vector2 startPoint =
            centerPoint + new Vector2(Mathf.Cos(startRadians), Mathf.Sin(startRadians)) * radius;
        Vector2 endPoint =
            centerPoint + new Vector2(Mathf.Cos(endRadians), Mathf.Sin(endRadians)) * radius;
        Vector2 tangent = new Vector2(-Mathf.Sin(endRadians), Mathf.Cos(endRadians));
        Vector2 radial = new Vector2(Mathf.Cos(endRadians), Mathf.Sin(endRadians));
        Vector2 arrowTip = endPoint + tangent * 15f;
        Vector2 arrowBase = endPoint - tangent * 9f;
        Vector2 arrowSideA = arrowBase + radial * 12f;
        Vector2 arrowSideB = arrowBase - radial * 12f;

        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
            Vector2 fromCenter = point - centerPoint;
            float angle = Mathf.Atan2(fromCenter.y, fromCenter.x) * Mathf.Rad2Deg;
            if (angle < 0f)
                angle += 360f;

            bool onArc = angle >= startAngle && angle <= endAngle;
            bool onStroke = onArc && Mathf.Abs(fromCenter.magnitude - radius) <= strokeRadius;
            bool onRoundedCap =
                Vector2.Distance(point, startPoint) <= strokeRadius
                || Vector2.Distance(point, endPoint) <= strokeRadius;
            bool onArrowHead = IsInsideTriangle(point, arrowTip, arrowSideA, arrowSideB);
            bool onRoundedArrowHead =
                Vector2.Distance(point, arrowTip) <= 2.5f
                || Vector2.Distance(point, arrowSideA) <= 2.5f
                || Vector2.Distance(point, arrowSideB) <= 2.5f;
            pixels[y * size + x] =
                onStroke || onRoundedCap || onArrowHead || onRoundedArrowHead ? white : clear;
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Texture2D CreateHomeIconTexture()
    {
        const int size = 64;
        var pixels = new Color32[size * size];
        Color32 white = new Color32(255, 255, 255, 255);
        Vector2 a = new Vector2(7f, 30f);
        Vector2 b = new Vector2(32f, 8f);
        Vector2 c = new Vector2(57f, 30f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            bool roof = IsInsideTriangle(new Vector2(x, y), a, b, c);
            bool house = x >= 14 && x <= 50 && y >= 27 && y <= 56;
            bool doorway = x >= 27 && x <= 37 && y >= 41 && y <= 56;
            if ((roof || house) && !doorway)
                pixels[(size - 1 - y) * size + x] = white;
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static Texture2D CreatePlayIconTexture()
    {
        const int size = 64;
        var pixels = new Color32[size * size];
        Color32 white = new Color32(255, 255, 255, 255);
        Vector2 a = new Vector2(19f, 10f);
        Vector2 b = new Vector2(19f, 54f);
        Vector2 c = new Vector2(54f, 32f);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            if (IsInsideTriangle(new Vector2(x, y), a, b, c))
                pixels[(size - 1 - y) * size + x] = white;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private void DrawPill(Rect rect, Color color)
    {
        if (rect.width <= 0f || rect.height <= 0f || progressCircleTexture == null)
            return;
        Color previous = GUI.color;
        GUI.color = color;
        float diameter = Mathf.Min(rect.height, rect.width);
        if (rect.width <= rect.height)
        {
            GUI.DrawTexture(
                new Rect(
                    rect.center.x - diameter * 0.5f,
                    rect.center.y - diameter * 0.5f,
                    diameter,
                    diameter
                ),
                progressCircleTexture
            );
        }
        else
        {
            GUI.DrawTexture(
                new Rect(rect.x + diameter * 0.5f, rect.y, rect.width - diameter, rect.height),
                Texture2D.whiteTexture
            );
            GUI.DrawTexture(new Rect(rect.x, rect.y, diameter, diameter), progressCircleTexture);
            GUI.DrawTexture(
                new Rect(rect.xMax - diameter, rect.y, diameter, diameter),
                progressCircleTexture
            );
        }
        GUI.color = previous;
    }

    private static Texture2D CreateProgressCircleTexture()
    {
        const int size = 64;
        var pixels = new Color32[size * size];
        Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radius = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float distance = Vector2.Distance(new Vector2(x, y), center);
            float alpha = Mathf.Clamp01(radius + 0.75f - distance);
            pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    private static bool IsInsideTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
    {
        float first = Cross(b - a, point - a);
        float second = Cross(c - b, point - b);
        float third = Cross(a - c, point - c);
        return (first >= 0f && second >= 0f && third >= 0f)
            || (first <= 0f && second <= 0f && third <= 0f);
    }

    private static float Cross(Vector2 a, Vector2 b)
    {
        return a.x * b.y - a.y * b.x;
    }

    private void OnDestroy()
    {
        if (restartButtonTexture != null)
            Destroy(restartButtonTexture);
        if (restartArrowTexture != null)
            Destroy(restartArrowTexture);
        if (homeIconTexture != null)
            Destroy(homeIconTexture);
        if (playIconTexture != null)
            Destroy(playIconTexture);
        if (progressCircleTexture != null)
            Destroy(progressCircleTexture);
        if (panelTexture != null)
            Destroy(panelTexture);
        if (recordTrophyTexture != null)
            Destroy(recordTrophyTexture);
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int hours = totalSeconds / 3600;
        int minutes = totalSeconds % 3600 / 60;
        int remainingSeconds = totalSeconds % 60;

        return hours > 0
            ? string.Format("{0:00}:{1:00}:{2:00}", hours, minutes, remainingSeconds)
            : string.Format("{0:00}:{1:00}", minutes, remainingSeconds);
    }
}

//TODO: TELA DE PAUSE VOLTA SOLTANDO O BLOCO
//TODO: CORRIGIR BORDA PIXELADA DA TELA GAME OVER
//TODO: TELA DE RECORDES CONFUSA - INSERIR LEGENDAS
//TODO: CORRIGIR TAMANHO DOS ITENS DENTRO DA TELA GAME OVER
//TODO: TELA DE CONQUISTAS COM ÍCONES ERRADOS E AJUSTAR TAMANHO
//TODO: TROCAR ÍCONE DE BLOCO
//TODO: NUVENS APENAS APÓS MARCO "ABOVE THE CLOUDS!"