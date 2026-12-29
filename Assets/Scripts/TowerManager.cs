using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class TowerManager : MonoBehaviour
{
    private const float PerfectFitHorizontalTolerance = 0.025f;
    private static bool startRunAfterSceneReload;
    private static readonly int[][] ContrastingColorChoices =
    {
        new[] { 1, 2, 5 },
        new[] { 0, 3, 4 },
        new[] { 0, 3, 5 },
        new[] { 1, 2, 4 },
        new[] { 1, 3, 5 },
        new[] { 0, 2, 4 },
    };

    [Header("Blocos")]
    public GameObject blockPrefab;
    public Transform spawnPoint;
    public Color[] blockColors =
    {
        new Color(1.00f, 0.84f, 0.04f), // Amarelo vivo
        new Color(0.48f, 0.17f, 1.00f), // Roxo complementar
        new Color(0.00f, 0.70f, 0.85f), // Azul ciano
        new Color(1.00f, 0.35f, 0.12f), // Laranja complementar
        new Color(0.00f, 0.78f, 0.33f), // Verde vivo
        new Color(1.00f, 0.18f, 0.58f), // Magenta complementar
    };

    [Header("Ícones da interface")]
    public Sprite clockIcon;

    [Header("Janelas dos blocos")]
    public Sprite[] windowModels;

    [Header("Cenário")]
    public Sprite[] cloudSprites;
    public Sprite airplaneSprite;

    [Header("Badges")]
    [Tooltip(
        "A posição de cada sprite corresponde ao índice da conquista na tela; expanda o array para adicionar mais."
    )]
    public Sprite[] achievementBadges;

    [Tooltip("Imagem mostrada em todas as conquistas ainda bloqueadas.")]
    public Sprite unknownAchievementBadge;

    [Header("Áudio")]
    public AudioClip mainSong;
    public AudioClip blockPlacedSound;
    public AudioClip perfectPlacementSound;
    public AudioClip gameOverMusic;

    [Header("Próximo bloco")]
    public float nextBlockSpawnDelay = 0.10f;
    public float spawnPointSettleTolerance = 0.1f;

    private GameObject currentBlock;
    private bool waitingForNextBlock = false;

    private int landedBlocks = 0;
    private int perfectStreak = 0;
    private int bestPerfectStreakThisRun = 0;
    private int perfectPlacementsThisRun;
    private Transform lastLandedBlock;
    private float nextBlockSpawnTime;
    private int previousColorIndex = -1;
    private int nextWindowModelIndex;
    private readonly List<Rigidbody2D> landedBodies = new List<Rigidbody2D>();

    private bool gameOver = false;
    private bool gamePaused;
    private GameOverUI gameOverUI;
    private GameHUD gameHUD;
    private TowerPresentation towerPresentation;
    private CloudBackground cloudBackground;
    private SkyProgression skyProgression;
    private MilestoneAnnouncer milestoneAnnouncer;
    private StarFieldBackground starFieldBackground;
    private float gameStartTime;
    private MainMenuUI mainMenuUI;
    private MenuBackdrop menuBackdrop;
    private AudioSource musicSource;
    private AudioSource soundEffectsSource;
    private bool waitForMouseReleaseAfterResume;
    private float inputBlockedUntil;
    private bool releaseRequested;

    void Awake()
    {
        gameOverUI = GetComponent<GameOverUI>();
        if (gameOverUI == null)
            gameOverUI = gameObject.AddComponent<GameOverUI>();

        gameHUD = GetComponent<GameHUD>();
        if (gameHUD == null)
            gameHUD = gameObject.AddComponent<GameHUD>();

        gameHUD.SetClockIcon(clockIcon);
        gameOverUI.SetClockIcon(clockIcon);

        SpriteRenderer blockRenderer =
            blockPrefab != null ? blockPrefab.GetComponent<SpriteRenderer>() : null;
        Sprite blockSprite = blockRenderer != null ? blockRenderer.sprite : null;
        gameHUD.SetBlockIcon(blockSprite);
        gameOverUI.SetBlockIcon(blockSprite);
        gameOverUI.SetAchievementBadges(achievementBadges, unknownAchievementBadge);
        mainMenuUI = GetComponent<MainMenuUI>();
        if (mainMenuUI == null)
            mainMenuUI = gameObject.AddComponent<MainMenuUI>();
        mainMenuUI.Initialize(this, achievementBadges, unknownAchievementBadge);
        gameOverUI.SetActions(RestartGame, ShowMainMenu, ResumeGame);
        gameHUD.SetPauseAction(PauseGame);
        gameHUD.Hide();

        AudioSource[] audioSources = GetComponents<AudioSource>();
        musicSource =
            audioSources.Length > 0 ? audioSources[0] : gameObject.AddComponent<AudioSource>();
        soundEffectsSource =
            audioSources.Length > 1 ? audioSources[1] : gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.38f;
        musicSource.clip = mainSong;
        soundEffectsSource.playOnAwake = false;
        soundEffectsSource.loop = false;
        soundEffectsSource.spatialBlend = 0f;
        soundEffectsSource.volume = 0.9f;

        towerPresentation = GetComponent<TowerPresentation>();
        if (towerPresentation == null)
            towerPresentation = gameObject.AddComponent<TowerPresentation>();

        cloudBackground = GetComponent<CloudBackground>();
        if (cloudBackground == null)
            cloudBackground = gameObject.AddComponent<CloudBackground>();
        cloudBackground.Initialize(cloudSprites, towerPresentation.cameraTransform);
        cloudBackground.SetAirplaneSprite(airplaneSprite);
        menuBackdrop = GetComponent<MenuBackdrop>();
        if (menuBackdrop == null)
            menuBackdrop = gameObject.AddComponent<MenuBackdrop>();
        menuBackdrop.Initialize(blockPrefab, blockColors, windowModels);

        skyProgression = GetComponent<SkyProgression>();
        if (skyProgression == null)
            skyProgression = gameObject.AddComponent<SkyProgression>();
        skyProgression.Initialize(towerPresentation.cameraTransform);

        milestoneAnnouncer = GetComponent<MilestoneAnnouncer>();
        if (milestoneAnnouncer == null)
            milestoneAnnouncer = gameObject.AddComponent<MilestoneAnnouncer>();

        starFieldBackground = GetComponent<StarFieldBackground>();
        if (starFieldBackground == null)
            starFieldBackground = gameObject.AddComponent<StarFieldBackground>();
        starFieldBackground.Initialize(towerPresentation.cameraTransform);
    }

    // Inicialização e atualização do jogo
    void Start()
    {
        if (mainSong != null)
            musicSource.Play();
        if (startRunAfterSceneReload)
        {
            startRunAfterSceneReload = false;
            StartGame();
            return;
        }
        mainMenuUI.Show();
        menuBackdrop.SetVisible(true);
        cloudBackground.SetMenuMode(true);
        SetCableVisible(false);
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        gameOver = false;
        gamePaused = false;
        landedBlocks = 0;
        perfectStreak = 0;
        bestPerfectStreakThisRun = 0;
        perfectPlacementsThisRun = 0;
        landedBodies.Clear();
        lastLandedBlock = null;
        milestoneAnnouncer.ResetRun();
        gameOverUI.Hide();
        gameHUD.Show();
        mainMenuUI.Hide();
        menuBackdrop.SetVisible(false);
        cloudBackground.SetMenuMode(false);
        SetCableVisible(true);
        gameStartTime = Time.time;
        int gamesPlayed = PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0) + 1;
        PlayerPrefs.SetInt("TowerUp_GamesPlayed", gamesPlayed);
        if (gamesPlayed >= 10)
            MilestoneAnnouncer.Unlock(14);
        PlayerPrefs.Save();
        BlockInput();
        SpawnBlock();
    }

    private void SetCableVisible(bool isVisible)
    {
        if (towerPresentation != null && towerPresentation.cableRig != null)
            towerPresentation.cableRig.gameObject.SetActive(isVisible);
    }

    public void ShowMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnGUI()
    {
        GUI.depth = 10;

        Event e = Event.current;
        if (
            e.type == EventType.MouseDown
            && e.button == 0
            && !gameOver
            && !gamePaused
            && !mainMenuUI.IsVisible
            && !waitForMouseReleaseAfterResume
        )
        {
            releaseRequested = true;
        }
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        startRunAfterSceneReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void PauseGame()
    {
        if (gameOver || gamePaused || mainMenuUI.IsVisible)
            return;
        gamePaused = true;
        gameHUD.Hide();
        gameOverUI.ShowPaused(Time.time - gameStartTime, landedBlocks, perfectPlacementsThisRun);
        Time.timeScale = 0f;
    }

    private void BlockInput()
    {
        waitForMouseReleaseAfterResume = true;
        inputBlockedUntil = Time.unscaledTime + 0.3f;
    }

    private void ResumeGame()
    {
        if (!gamePaused)
            return;
        BlockInput();
        gamePaused = false;
        Time.timeScale = 1f;
        gameOverUI.Hide();
        gameHUD.Show();
    }

    void Update()
    {
        if (gameOver || gamePaused)
            return;

        if (mainMenuUI.IsVisible)
        {
            cloudBackground.UpdateClouds(20);
            return;
        }

        if (waitForMouseReleaseAfterResume)
        {
            bool pressed = Mouse.current != null && Mouse.current.leftButton.isPressed;
            if (!pressed && Time.unscaledTime >= inputBlockedUntil)
                waitForMouseReleaseAfterResume = false;
        }
        else if (currentBlock != null && releaseRequested)
        {
            ReleaseBlock();
        }
        releaseRequested = false;

        towerPresentation.UpdatePresentation(landedBlocks, lastLandedBlock);
        cloudBackground.UpdateClouds(landedBlocks);
        skyProgression.UpdateSky(landedBlocks);
        if (milestoneAnnouncer.UpdateProgress(landedBlocks))
            milestoneAnnouncer.SetDisplayPosition(
                towerPresentation.cameraTransform,
                GetMilestoneDisplayPosition()
            );
        starFieldBackground.UpdateProgress(landedBlocks);
        gameHUD.SetProgress(Time.time - gameStartTime, landedBlocks, perfectStreak);
        TrySpawnNextBlock();

        if (currentBlock != null)
        {
            Rigidbody2D rb = currentBlock.GetComponent<Rigidbody2D>();

            if (rb.bodyType == RigidbodyType2D.Kinematic)
            {
                rb.MovePosition(spawnPoint.position);
            }
        }
    }

    private Vector3 GetMilestoneDisplayPosition()
    {
        Collider2D landedCollider =
            lastLandedBlock != null ? lastLandedBlock.GetComponent<Collider2D>() : null;
        float towerTopY =
            landedCollider != null ? landedCollider.bounds.max.y : spawnPoint.position.y;

        SpriteRenderer prefabRenderer =
            blockPrefab != null ? blockPrefab.GetComponent<SpriteRenderer>() : null;
        float hangingBlockHalfHeight =
            prefabRenderer != null ? prefabRenderer.bounds.extents.y : 0f;
        float hangingBlockBottomY = spawnPoint.position.y - hangingBlockHalfHeight;
        float centerY = (towerTopY + hangingBlockBottomY) * 0.5f;
        float centerX =
            lastLandedBlock != null
                ? (lastLandedBlock.position.x + spawnPoint.position.x) * 0.5f
                : spawnPoint.position.x;

        return new Vector3(centerX, centerY, 0f);
    }

    // Criação e liberação de blocos
    void SpawnBlock()
    {
        currentBlock = Instantiate(blockPrefab, spawnPoint.position, Quaternion.identity);
        ApplyNextBlockColor(currentBlock);

        Rigidbody2D rb = currentBlock.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        Block block = currentBlock.GetComponent<Block>();

        if (block != null)
        {
            block.SetFollowTarget(spawnPoint);

            if (windowModels != null && windowModels.Length > 0)
            {
                block.AddWindowPair(windowModels[nextWindowModelIndex]);
                nextWindowModelIndex = (nextWindowModelIndex + 1) % windowModels.Length;
            }
        }
    }

    private void ApplyNextBlockColor(GameObject block)
    {
        if (blockColors == null || blockColors.Length == 0)
            return;

        int colorIndex;
        if (previousColorIndex >= 0 && blockColors.Length >= 6 && previousColorIndex < 6)
        {
            int[] choices = ContrastingColorChoices[previousColorIndex];
            colorIndex = choices[Random.Range(0, choices.Length)];
        }
        else if (previousColorIndex >= 0 && blockColors.Length > 1)
        {
            colorIndex = Random.Range(0, blockColors.Length - 1);
            if (colorIndex >= previousColorIndex)
                colorIndex++;
        }
        else
        {
            colorIndex = Random.Range(0, blockColors.Length);
        }

        SpriteRenderer spriteRenderer = block.GetComponent<SpriteRenderer>();
        if (spriteRenderer != null)
            spriteRenderer.color = blockColors[colorIndex];

        previousColorIndex = colorIndex;
    }

    void ReleaseBlock()
    {
        Rigidbody2D rb = currentBlock.GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;

        Block block = currentBlock.GetComponent<Block>();

        if (block != null)
        {
            block.Release();
        }

        currentBlock = null;
    }

    public void BlockLanded(Transform landedBlock)
    {
        if (gameOver)
            return;

        Rigidbody2D landedBody = landedBlock.GetComponent<Rigidbody2D>();
        if (landedBody != null && !landedBodies.Contains(landedBody))
            landedBodies.Add(landedBody);

        bool isPerfectFit =
            lastLandedBlock != null && TryPlayPerfectFitEffect(lastLandedBlock, landedBlock);
        if (isPerfectFit)
        {
            PlaySoundEffect(perfectPlacementSound, 0.9f);
            perfectPlacementsThisRun++;
            perfectStreak++;
            bestPerfectStreakThisRun = Mathf.Max(bestPerfectStreakThisRun, perfectStreak);
            StabilizePerfectTower();
            MilestoneAnnouncer.RecordPerfect(perfectStreak);
        }
        else
        {
            PlaySoundEffect(blockPlacedSound, 0.75f);
            perfectStreak = 0;
        }

        landedBlocks++;
        for (int i = 0; i < MilestoneAnnouncer.Count; i++)
            if (landedBlocks >= MilestoneAnnouncer.GetFloor(i))
                MilestoneAnnouncer.Unlock(i);
        lastLandedBlock = landedBlock;

        if (waitingForNextBlock)
            return;

        waitingForNextBlock = true;
        nextBlockSpawnTime = Time.time + (landedBlocks == 1 ? 0f : nextBlockSpawnDelay);
    }

    private void PlaySoundEffect(AudioClip clip, float volume)
    {
        if (clip != null && soundEffectsSource != null)
        {
            soundEffectsSource.Stop();
            soundEffectsSource.clip = clip;
            soundEffectsSource.volume = volume;
            soundEffectsSource.Play();
        }
    }

    private void StabilizePerfectTower()
    {
        if (!IsTowerBalancedOverBase())
            return;

        for (int i = 0; i < landedBodies.Count; i++)
        {
            Rigidbody2D body = landedBodies[i];
            if (body == null)
                continue;

            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    private bool IsTowerBalancedOverBase()
    {
        if (landedBodies.Count == 0 || landedBodies[0] == null)
            return false;

        Collider2D baseCollider = landedBodies[0].GetComponent<Collider2D>();
        if (baseCollider == null)
            return false;

        float totalMass = 0f;
        float weightedCenterX = 0f;
        for (int i = 0; i < landedBodies.Count; i++)
        {
            Rigidbody2D body = landedBodies[i];
            if (body == null)
                continue;

            float mass = Mathf.Max(body.mass, 0.001f);
            totalMass += mass;
            weightedCenterX += body.worldCenterOfMass.x * mass;
        }

        if (totalMass <= 0f)
            return false;

        float centerOfMassX = weightedCenterX / totalMass;
        Bounds supportBounds = baseCollider.bounds;
        float safetyMargin = supportBounds.extents.x * 0.2f;
        return centerOfMassX >= supportBounds.min.x + safetyMargin
            && centerOfMassX <= supportBounds.max.x - safetyMargin;
    }

    private bool TryPlayPerfectFitEffect(Transform lowerBlock, Transform upperBlock)
    {
        if (
            Mathf.Abs(upperBlock.position.x - lowerBlock.position.x) > PerfectFitHorizontalTolerance
        )
            return false;

        float relativeRotation = Mathf.Abs(
            Mathf.DeltaAngle(lowerBlock.eulerAngles.z, upperBlock.eulerAngles.z)
        );
        if (relativeRotation > 1.5f)
            return false;

        Collider2D lowerCollider = lowerBlock.GetComponent<Collider2D>();
        Collider2D upperCollider = upperBlock.GetComponent<Collider2D>();
        if (lowerCollider == null || upperCollider == null)
            return false;

        float seamY = (lowerCollider.bounds.max.y + upperCollider.bounds.min.y) * 0.5f;
        float effectWidth = Mathf.Min(lowerCollider.bounds.size.x, upperCollider.bounds.size.x);
        SpriteRenderer spriteRenderer = upperBlock.GetComponent<SpriteRenderer>();
        int sortingLayerId = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
        int sortingOrder = spriteRenderer != null ? spriteRenderer.sortingOrder + 2 : 2;
        Vector3 effectPosition = new Vector3(
            (lowerBlock.position.x + upperBlock.position.x) * 0.5f,
            seamY,
            upperBlock.position.z - 0.02f
        );

        PerfectFitEffect.Play(effectPosition, effectWidth, sortingLayerId, sortingOrder);
        return true;
    }

    void TrySpawnNextBlock()
    {
        if (!waitingForNextBlock || Time.time < nextBlockSpawnTime)
            return;

        if (landedBlocks == 1)
        {
            waitingForNextBlock = false;
            SpawnBlock();
            return;
        }

        if (!towerPresentation.IsSpawnPointAtTarget(lastLandedBlock, spawnPointSettleTolerance))
            return;

        waitingForNextBlock = false;
        SpawnBlock();
    }

    public void TriggerGameOver()
    {
        if (gameOver)
            return;

        FinishGameOver();

        if (currentBlock != null)
        {
            Rigidbody2D rb = currentBlock.GetComponent<Rigidbody2D>();

            if (rb != null)
            {
                rb.AddTorque(8f, ForceMode2D.Impulse);
            }

            currentBlock = null;
        }
    }

    private void FinishGameOver()
    {
        Time.timeScale = 1f;
        gamePaused = false;
        gameOver = true;
        musicSource.Pause();
        waitingForNextBlock = false;
        milestoneAnnouncer.Hide();

        float elapsedTime = Time.time - gameStartTime;
        float previousBestTime = PlayerPrefs.GetFloat("TowerUp_BestTime", 0f);
        int previousBestBlocks = PlayerPrefs.GetInt("TowerUp_BestBlocks", 0);
        int previousBestPerfectStreak = PlayerPrefs.GetInt("TowerUp_BestPerfectStreak", 0);

        PlayerPrefs.SetFloat("TowerUp_BestTime", Mathf.Max(previousBestTime, elapsedTime));
        PlayerPrefs.SetInt("TowerUp_BestBlocks", Mathf.Max(previousBestBlocks, landedBlocks));
        PlayerPrefs.SetInt(
            "TowerUp_BestPerfectStreak",
            Mathf.Max(previousBestPerfectStreak, bestPerfectStreakThisRun)
        );
        gameOverUI.Show(
            elapsedTime,
            landedBlocks,
            bestPerfectStreakThisRun,
            previousBestTime,
            previousBestBlocks,
            previousBestPerfectStreak,
            MilestoneAnnouncer.GetNextAchievement(landedBlocks, bestPerfectStreakThisRun),
            MilestoneAnnouncer.GetLatestAchievementForRun(
                landedBlocks,
                bestPerfectStreakThisRun,
                PlayerPrefs.GetInt("TowerUp_GamesPlayed", 0)
            )
        );
        PlaySoundEffect(gameOverMusic, 0.9f);
        gameHUD.Hide();
        PlayerPrefs.Save();

        Debug.Log("GAME OVER!");
    }
}
