using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class CloudBackground : MonoBehaviour
{
    private const int MaximumClouds = 2;
    private const int AirTrafficUnlockBlock = 125;
    private const int StartAtBlock = 10;
    private const int FrequentAtBlock = 20;
    private const float FirstSpawnDelayMin = 1f;
    private const float FirstSpawnDelayMax = 3f;
    private const float SlowSpawnInterval = 16f;
    private const float FrequentSpawnInterval = 9f;
    private const int CloudSortingOrder = -10;
    private const float CloudDepth = 5f;
    private const float CloudAlpha = 0.82f;
    private const float MinimumCloudWidth = 1.25f;
    private const float MaximumCloudWidth = 2.65f;
    private static readonly float[] CloudLaneOffsets = { -2.3f, -1.15f, 0f, 1.15f, 2.3f };

    private readonly List<CloudInstance> clouds = new List<CloudInstance>();
    private Sprite[] cloudSprites;
    private Camera targetCamera;
    private float nextSpawnTime;
    private float sceneDirection;
    private bool hasReachedCloudAltitude;
    private int previousSpriteIndex = -1;
    private int spawnedCloudCount;
    private bool menuMode;
    private Sprite airplaneSprite;
    private readonly List<CloudInstance> airplanes = new List<CloudInstance>();
    private float nextAirplaneTime;

    public void SetAirplaneSprite(Sprite sprite) { airplaneSprite = sprite; }

    public void SetMenuMode(bool enabled)
    {
        menuMode = enabled;
        hasReachedCloudAltitude = false;
        if (enabled) nextSpawnTime = Time.time + 0.15f;
        else DeactivateAllClouds();
    }

    private sealed class CloudInstance
    {
        public GameObject gameObject;
        public SpriteRenderer renderer;
        public float direction;
        public float speed;
        public float verticalOffset;
    }

    public void Initialize(Sprite[] sprites, Camera cameraToFollow)
    {
        cloudSprites = sprites;
        targetCamera = cameraToFollow;
        sceneDirection = Random.value < 0.5f ? -1f : 1f;
    }

    public void UpdateClouds(int landedBlocks)
    {
        if (targetCamera == null || cloudSprites == null || cloudSprites.Length == 0)
            return;

        if (landedBlocks < StartAtBlock)
        {
            hasReachedCloudAltitude = false;
            DeactivateAllClouds();
            return;
        }

        if (!hasReachedCloudAltitude)
        {
            hasReachedCloudAltitude = true;
            nextSpawnTime = Time.time + Random.Range(FirstSpawnDelayMin, FirstSpawnDelayMax);
        }

        MoveClouds();
        UpdateAirplanes(landedBlocks);

        if (Time.time >= nextSpawnTime)
        {
            if (TrySpawnCloud(landedBlocks))
            {
                float progress = Mathf.InverseLerp(StartAtBlock, FrequentAtBlock, landedBlocks);
                float interval = menuMode ? 3.5f : Mathf.Lerp(SlowSpawnInterval, FrequentSpawnInterval, progress);
                nextSpawnTime = Time.time + Random.Range(interval * 0.8f, interval * 1.2f);
            }
            else
            {
                nextSpawnTime = Time.time + 2f;
            }
        }
    }

    private void UpdateAirplanes(int landedBlocks)
    {
        if (airplaneSprite == null || landedBlocks < AirTrafficUnlockBlock)
        {
            for (int i = 0; i < airplanes.Count; i++) airplanes[i].gameObject.SetActive(false);
            return;
        }

        float halfViewWidth = targetCamera.orthographicSize * targetCamera.aspect;
        float cameraY = targetCamera.transform.position.y;
        for (int i = 0; i < airplanes.Count; i++)
        {
            CloudInstance plane = airplanes[i];
            if (!plane.gameObject.activeSelf) continue;
            Vector3 position = plane.gameObject.transform.position;
            position.x += plane.direction * plane.speed * Time.deltaTime;
            position.y = cameraY + plane.verticalOffset;
            plane.gameObject.transform.position = position;
            if ((plane.direction > 0f && position.x > halfViewWidth + 1f) || (plane.direction < 0f && position.x < -halfViewWidth - 1f))
                plane.gameObject.SetActive(false);
        }

        if (Time.time < nextAirplaneTime) return;
        CloudInstance available = null;
        for (int i = 0; i < airplanes.Count; i++) if (!airplanes[i].gameObject.activeSelf) { available = airplanes[i]; break; }
        if (available == null && airplanes.Count < 3)
        {
            var planeObject = new GameObject("Background Airplane");
            planeObject.transform.SetParent(transform, false);
            available = new CloudInstance { gameObject = planeObject, renderer = planeObject.AddComponent<SpriteRenderer>() };
            available.renderer.sortingOrder = CloudSortingOrder - 1;
            airplanes.Add(available);
        }
        if (available != null)
        {
            available.renderer.sprite = airplaneSprite;
            float scale = 0.85f / Mathf.Max(airplaneSprite.bounds.size.x, 0.01f);
            available.gameObject.transform.localScale = new Vector3(scale, scale, 1f);
            available.direction = Random.value < 0.5f ? -1f : 1f;
            available.renderer.flipX = available.direction < 0f;
            available.speed = Random.Range(0.65f, 1.05f);
            available.verticalOffset = Random.Range(-1.9f, 1.9f);
            available.gameObject.transform.position = new Vector3(available.direction > 0f ? -halfViewWidth - 1f : halfViewWidth + 1f, cameraY + available.verticalOffset, CloudDepth + 0.2f);
            available.gameObject.SetActive(true);
        }
        nextAirplaneTime = Time.time + Random.Range(5f, 9f);
    }

    private void MoveClouds()
    {
        float halfViewWidth = targetCamera.orthographicSize * targetCamera.aspect;
        float cameraY = targetCamera.transform.position.y;

        for (int i = 0; i < clouds.Count; i++)
        {
            CloudInstance cloud = clouds[i];
            if (!cloud.gameObject.activeSelf)
                continue;

            Transform cloudTransform = cloud.gameObject.transform;
            Vector3 position = cloudTransform.position;
            position.x += cloud.direction * cloud.speed * Time.deltaTime;
            position.y = cameraY + cloud.verticalOffset;
            cloudTransform.position = position;

            float halfCloudWidth = cloud.renderer.bounds.extents.x;
            if ((cloud.direction > 0f && position.x - halfCloudWidth > halfViewWidth + 0.5f)
                || (cloud.direction < 0f && position.x + halfCloudWidth < -halfViewWidth - 0.5f))
            {
                cloud.gameObject.SetActive(false);
            }
        }
    }

    private bool TrySpawnCloud(int landedBlocks)
    {
        CloudInstance cloud = GetAvailableCloud();
        if (cloud == null)
            return false;

        int spriteIndex = GetNextSpriteIndex();
        Sprite sprite = cloudSprites[spriteIndex];
        if (sprite == null || sprite.bounds.size.x <= 0f)
            return false;

        bool distantIntroCloud = spawnedCloudCount < 2;
        cloud.renderer.sprite = sprite;
        float targetWidth = distantIntroCloud
            ? Random.Range(1.1f, 1.55f)
            : Random.Range(MinimumCloudWidth, MaximumCloudWidth);
        float scale = targetWidth / sprite.bounds.size.x;
        cloud.gameObject.transform.localScale = new Vector3(scale, scale, 1f);
        cloud.renderer.color = new Color(1f, 1f, 1f, distantIntroCloud ? 0.68f : CloudAlpha);
        int cloudIndex = Mathf.Max(0, clouds.IndexOf(cloud));
        int laneIndex = cloudIndex == 0 ? 0 : CloudLaneOffsets.Length - 1;
        cloud.direction = sceneDirection;
        cloud.speed = menuMode ? Random.Range(0.55f, 0.85f) : Random.Range(0.25f, 0.45f);
        cloud.verticalOffset = CloudLaneOffsets[laneIndex] + Random.Range(-0.12f, 0.12f);

        float halfViewWidth = targetCamera.orthographicSize * targetCamera.aspect;
        float halfCloudWidth = targetWidth * 0.5f;
        float startX = menuMode
            ? Random.Range(-halfViewWidth + halfCloudWidth, halfViewWidth - halfCloudWidth)
            : cloud.direction > 0f
                ? -halfViewWidth - halfCloudWidth - 0.5f
                : halfViewWidth + halfCloudWidth + 0.5f;
        cloud.gameObject.transform.position = new Vector3(
            startX,
            targetCamera.transform.position.y + cloud.verticalOffset,
            CloudDepth
        );
        cloud.gameObject.SetActive(true);
        spawnedCloudCount++;
        return true;
    }

    private CloudInstance GetAvailableCloud()
    {
        for (int i = 0; i < clouds.Count; i++)
        {
            if (!clouds[i].gameObject.activeSelf)
                return clouds[i];
        }

        if (clouds.Count >= MaximumClouds)
            return null;

        var cloudObject = new GameObject("Background Cloud");
        cloudObject.transform.SetParent(transform, false);
        var cloud = new CloudInstance
        {
            gameObject = cloudObject,
            renderer = cloudObject.AddComponent<SpriteRenderer>()
        };
        cloud.renderer.sortingOrder = CloudSortingOrder;
        cloudObject.SetActive(false);
        clouds.Add(cloud);
        return cloud;
    }

    private int GetNextSpriteIndex()
    {
        if (cloudSprites.Length <= 1)
            return 0;

        int offset = Random.Range(1, cloudSprites.Length);
        previousSpriteIndex = (previousSpriteIndex + offset) % cloudSprites.Length;
        return previousSpriteIndex;
    }

    private void DeactivateAllClouds()
    {
        for (int i = 0; i < clouds.Count; i++)
            clouds[i].gameObject.SetActive(false);
    }
}
