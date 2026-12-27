using UnityEngine;

[DisallowMultipleComponent]
public class SkyProgression : MonoBehaviour
{
    private const float BlendSpeed = 0.8f;   // velocidade da transição
    private const float ScreenSpan = 35f;    // blocos de "céu" visíveis de baixo a cima
    private const int Steps = 64;

    private static readonly float[] Heights = { 0, 30, 50, 65, 80, 100, 125, 160, 200 };
    private static readonly Color[] Colors =
    {
        new Color(0.68f, 0.87f, 0.98f), // azul claro
        new Color(0.40f, 0.69f, 0.94f), // azul do dia
        new Color(0.70f, 0.66f, 0.94f), // lilás
        new Color(1.00f, 0.66f, 0.55f), // pêssego
        new Color(0.86f, 0.40f, 0.62f), // rosa
        new Color(0.44f, 0.25f, 0.62f), // violeta
        new Color(0.16f, 0.17f, 0.48f), // azul noite
        new Color(0.05f, 0.07f, 0.24f), // céu estrelado
        new Color(0.01f, 0.01f, 0.05f)  // espaço
    };

    private Camera targetCamera;
    private Transform sky;
    private Texture2D texture;
    private float targetHeight;
    private float currentHeight;

    public void Initialize(Camera cameraToTint)
    {
        targetCamera = cameraToTint;
        targetHeight = currentHeight = 0f;
        if (sky != null) return;

        texture = new Texture2D(1, Steps, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        var renderer = new GameObject("SkyGradient").AddComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(texture, new Rect(0, 0, 1, Steps), new Vector2(0.5f, 0.5f), 1f);
        renderer.sortingOrder = -32000;
        sky = renderer.transform;
        sky.SetParent(targetCamera.transform, false);
        Paint();
    }

    public void UpdateSky(int landedBlocks)
    {
        targetHeight = landedBlocks;
    }

    private void LateUpdate()
    {
        if (sky == null) return;

        float blend = 1f - Mathf.Exp(-BlendSpeed * Time.deltaTime);
        currentHeight = Mathf.Lerp(currentHeight, targetHeight, blend);
        Paint();

        float height = targetCamera.orthographicSize * 2f;
        sky.localPosition = new Vector3(0f, 0f, targetCamera.farClipPlane * 0.9f);
        sky.localScale = new Vector3(height * targetCamera.aspect, height / Steps, 1f);
    }

    private void Paint()
    {
        for (int y = 0; y < Steps; y++)
            texture.SetPixel(0, y, Sample(currentHeight + ScreenSpan * y / (Steps - 1)));
        texture.Apply();
    }

    private static Color Sample(float height)
    {
        for (int i = 1; i < Heights.Length; i++)
            if (height <= Heights[i])
                return Color.Lerp(Colors[i - 1], Colors[i], Mathf.InverseLerp(Heights[i - 1], Heights[i], height));
        return Colors[Colors.Length - 1];
    }
}