using UnityEngine;

/// <summary>
/// Ana menüdeki logo, mücevher taşları, Oyna butonu ve köşe karolarına
/// Time.unscaledTime tabanlı hafif, sıfır-GC yüzen/nefes alma animasyonu uygular.
/// </summary>
public class MainMenuFloatEffect : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private RectTransform logoBadgeRect;
    [SerializeField] private RectTransform[] floatingGems;
    [SerializeField] private RectTransform playButtonRect;
    [SerializeField] private RectTransform[] driftingCornerTiles;

    [Header("Mücevher Hareket Ayarları")]
    [SerializeField] private float bobAmplitude = 8f;
    [SerializeField] private float bobSpeed = 1.6f;
    [SerializeField] private float tiltDegrees = 3.0f;

    [Header("Oyna Butonu Nabız Ayarları")]
    [SerializeField] private float pulseMaxScale = 1.022f;
    [SerializeField] private float pulseSpeed = 2.0f;

    [Header("Logo Nefes Alma Ayarları")]
    [SerializeField] private float logoBobAmplitude = 0f;
    [SerializeField] private float logoBobSpeed = 1.2f;

    [Header("Köşe Karo Sürüklenme Ayarları")]
    [SerializeField] private float tileDriftSpeed = 0.75f;
    [SerializeField] private float tileDriftAmplitudeX = 0f;
    [SerializeField] private float tileDriftAmplitudeY = 0f;
    [SerializeField] private float tileDriftDegrees = 0f;

    private Vector2 logoBasePos;
    private Vector3 playButtonBaseScale = Vector3.one;

    private Vector2[] gemBasePositions;
    private Vector3[] gemBaseEulerAngles;

    private Vector2[] tileBasePositions;
    private Vector3[] tileBaseEulerAngles;

    private bool isCached;

    private void Awake()
    {
        CacheInitialStates();
    }

    private void OnEnable()
    {
        if (!isCached)
        {
            CacheInitialStates();
        }
    }

    private void Update()
    {
        float t = Time.unscaledTime;

        // Logo sabit veya isteğe bağlı çok hafif dikey nefes alma
        if (logoBadgeRect != null && logoBobAmplitude > 0.0001f)
        {
            float logoOffsetY = Mathf.Sin(t * logoBobSpeed) * logoBobAmplitude;
            logoBadgeRect.anchoredPosition = new Vector2(logoBasePos.x, logoBasePos.y + logoOffsetY);
        }

        // Üçlü mücevher: ana süzülen odak
        if (floatingGems != null && gemBasePositions != null && gemBaseEulerAngles != null)
        {
            int count = floatingGems.Length;
            for (int i = 0; i < count; i++)
            {
                RectTransform gem = floatingGems[i];
                if (gem == null)
                {
                    continue;
                }

                float phase = i * 1.15f;
                float bobY = Mathf.Sin(t * bobSpeed + phase) * bobAmplitude;
                float tiltZ = Mathf.Sin(t * (bobSpeed * 0.72f) + phase + 0.6f) * tiltDegrees;

                Vector2 basePos = gemBasePositions[i];
                gem.anchoredPosition = new Vector2(basePos.x, basePos.y + bobY);

                Vector3 baseEuler = gemBaseEulerAngles[i];
                gem.localEulerAngles = new Vector3(baseEuler.x, baseEuler.y, baseEuler.z + tiltZ);
            }
        }

        // Oyna butonu canlı ölçek nabzı (1.00 - pulseMaxScale)
        if (playButtonRect != null)
        {
            float normalizedWave = Mathf.Sin(t * pulseSpeed) * 0.5f + 0.5f;
            float scaleFactor = Mathf.Lerp(1.0f, pulseMaxScale, normalizedWave);
            playButtonRect.localScale = playButtonBaseScale * scaleFactor;
        }

        // Köşe karoları için hafif yüzen/sürüklenen hareket
        bool shouldDriftTiles = tileDriftAmplitudeX > 0.0001f || tileDriftAmplitudeY > 0.0001f || tileDriftDegrees > 0.0001f;
        if (shouldDriftTiles && driftingCornerTiles != null && tileBasePositions != null && tileBaseEulerAngles != null)
        {
            int tileCount = driftingCornerTiles.Length;
            for (int i = 0; i < tileCount; i++)
            {
                RectTransform tile = driftingCornerTiles[i];
                if (tile == null)
                {
                    continue;
                }

                float phase = i * 1.57f;
                float driftX = Mathf.Sin(t * tileDriftSpeed + phase) * tileDriftAmplitudeX;
                float driftY = Mathf.Cos(t * (tileDriftSpeed * 0.85f) + phase) * tileDriftAmplitudeY;
                float rotDrift = Mathf.Sin(t * (tileDriftSpeed * 0.6f) + phase + 0.8f) * tileDriftDegrees;

                Vector2 basePos = tileBasePositions[i];
                tile.anchoredPosition = new Vector2(basePos.x + driftX, basePos.y + driftY);

                Vector3 baseEuler = tileBaseEulerAngles[i];
                tile.localEulerAngles = new Vector3(baseEuler.x, baseEuler.y, baseEuler.z + rotDrift);
            }
        }
    }

    /// <summary>
    /// Referansları kod veya Editor kurulum aracı üzerinden atar ve başlangıç değerlerini önbelleğe alır.
    /// </summary>
    public void Initialize(RectTransform logo, RectTransform[] gems, RectTransform playBtn, RectTransform[] cornerTiles)
    {
        logoBadgeRect = logo;
        floatingGems = gems;
        playButtonRect = playBtn;
        driftingCornerTiles = cornerTiles;

        CacheInitialStates();
    }

    private void CacheInitialStates()
    {
        if (logoBadgeRect != null)
        {
            logoBasePos = logoBadgeRect.anchoredPosition;
        }

        if (playButtonRect != null)
        {
            playButtonBaseScale = playButtonRect.localScale;
        }

        if (floatingGems != null)
        {
            int count = floatingGems.Length;
            gemBasePositions = new Vector2[count];
            gemBaseEulerAngles = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                RectTransform gem = floatingGems[i];
                if (gem != null)
                {
                    gemBasePositions[i] = gem.anchoredPosition;
                    gemBaseEulerAngles[i] = gem.localEulerAngles;
                }
            }
        }
        else
        {
            gemBasePositions = null;
            gemBaseEulerAngles = null;
        }

        if (driftingCornerTiles != null)
        {
            int count = driftingCornerTiles.Length;
            tileBasePositions = new Vector2[count];
            tileBaseEulerAngles = new Vector3[count];

            for (int i = 0; i < count; i++)
            {
                RectTransform tile = driftingCornerTiles[i];
                if (tile != null)
                {
                    tileBasePositions[i] = tile.anchoredPosition;
                    tileBaseEulerAngles[i] = tile.localEulerAngles;
                }
            }
        }
        else
        {
            tileBasePositions = null;
            tileBaseEulerAngles = null;
        }

        isCached = true;
    }
}
