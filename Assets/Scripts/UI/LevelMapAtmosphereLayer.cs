using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Seviye haritasında 2.5D derinlik sağlayan sıfır tahsisatlı (zero-GC) atmosfer yöneticisi.
/// - Katman 1 (Midground Silhouettes): %45 kaydırma paralaksı ile biyomlar arası yumuşak geçiş yapan silüet şeridi.
/// - Katman 3 (Foreground Atmosphere): %125 kaydırma paralaksı + biyoma özgü 18 parçacıklı ön plan atmosfer havuzu.
/// </summary>
public class LevelMapAtmosphereLayer : MonoBehaviour
{
    private const float MidgroundParallaxFactor = 0.45f;
    private const float MidgroundMaxShiftRatio = 0.105f;
    private const float MidgroundParallaxFreq = 0.00115f;
    private const float MidgroundTargetAlpha = 0.88f;

    private const float ForegroundParallaxFactor = 1.25f;
    private const int ParticleCount = 18;
    private const float ParticleWrapMargin = 48f;

    private static readonly Color Biome0DustGold = new Color(1.00f, 0.89f, 0.48f, 1f);
    private static readonly Color Biome0MintSparkle = new Color(0.56f, 0.96f, 0.80f, 1f);
    private static readonly Color Biome1SnowWhite = new Color(0.94f, 0.99f, 1.00f, 1f);
    private static readonly Color Biome1CyanFrost = new Color(0.54f, 0.91f, 1.00f, 1f);
    private static readonly Color WarmGoldAccent = new Color(1.00f, 0.87f, 0.46f, 1f);

    private struct AtmosphereParticle
    {
        public RectTransform rect;
        public Image image;
        public float x;
        public float y;
        public float size;
        public float baseSpeedY;
        public float driftX;
        public float phase;
        public float freq;
        public float baseAlpha;
        public float rotAngle;
        public float rotSpeed;
        public bool isAccentVariant;
    }

    private Sprite[] biomeMidgroundSprites;

    // Katman 1: Orta plan çapraz geçişli silüet bantları
    private RectTransform midgroundRoot;
    private Image midgroundA;
    private Image midgroundB;
    private RectTransform midgroundRectA;
    private RectTransform midgroundRectB;

    // Katman 3: Ön plan atmosfer parçacık havuzu
    private RectTransform foregroundRoot;
    private readonly AtmosphereParticle[] particles = new AtmosphereParticle[ParticleCount];
    private bool isInitialized;

    // Önbellekler (Update içinde sıfır tahsisat)
    private bool hasLastScroll;
    private float lastScrollBottom;
    private int lastLowerBiome = -1;
    private int lastUpperBiome = -1;
    private float lastSmoothT = -1f;
    private int lastParticleStyleBiome = -1;

    // Prosedürel hafif parçacık dokuları ve sprite'ları (OnDestroy'da temizlenir)
    private Texture2D softGlowTex;
    private Texture2D diamondSparkleTex;
    private Texture2D snowflakeTex;
    private Sprite softGlowSprite;
    private Sprite diamondSparkleSprite;
    private Sprite snowflakeSprite;

    private void OnDestroy()
    {
        if (softGlowSprite != null) Destroy(softGlowSprite);
        if (diamondSparkleSprite != null) Destroy(diamondSparkleSprite);
        if (snowflakeSprite != null) Destroy(snowflakeSprite);
        if (softGlowTex != null) Destroy(softGlowTex);
        if (diamondSparkleTex != null) Destroy(diamondSparkleTex);
        if (snowflakeTex != null) Destroy(snowflakeTex);
    }

    /// <summary>
    /// Katman 1 (orta plan silüetleri) ve Katman 3 (ön plan parçacıkları) hiyerarşisini kurar.
    /// </summary>
    public void Initialize(Transform midgroundParent, Transform foregroundParent, Sprite[] midgroundSprites)
    {
        biomeMidgroundSprites = midgroundSprites;
        EnsureParticleSprites();

        // Katman 1: Midground Silhouettes (BiomeWorldBackdrop ile ScrollView arasında)
        GameObject midObj = CreateUIObject("MidgroundSilhouetteLayer", midgroundParent);
        midgroundRoot = midObj.GetComponent<RectTransform>();
        StretchFull(midgroundRoot);

        midgroundA = CreateMidgroundBand("MidgroundBandA", midgroundRoot, out midgroundRectA);
        midgroundB = CreateMidgroundBand("MidgroundBandB", midgroundRoot, out midgroundRectB);

        // Katman 3: Foreground Biome Atmosphere (ScrollView üstünde, MapHudSafeArea altında)
        GameObject fgObj = CreateUIObject("ForegroundAtmosphereLayer", foregroundParent);
        foregroundRoot = fgObj.GetComponent<RectTransform>();
        StretchFull(foregroundRoot);

        BuildForegroundParticlePool();

        hasLastScroll = false;
        lastLowerBiome = -1;
        lastUpperBiome = -1;
        lastSmoothT = -1f;
        lastParticleStyleBiome = -1;
        isInitialized = true;
    }

    /// <summary>
    /// Orta plan silüet sprite dizisini günceller (eksik biyomlar için null güvenlidir).
    /// </summary>
    public void SetMidgroundSprites(Sprite[] sprites)
    {
        biomeMidgroundSprites = sprites;
        lastLowerBiome = -1;
        lastUpperBiome = -1;
        lastSmoothT = -1f;
    }

    /// <summary>
    /// Kaydırma pozisyonu ve sürekli biyom karışımına göre Katman 1 (%45) ve Katman 3 (%125) günceller.
    /// </summary>
    public void UpdateParallaxAndBiome(float currentBottom, float viewH, float smoothedBiomeBlend, float dt, bool force = false)
    {
        if (!isInitialized)
        {
            return;
        }

        float safeViewH = viewH > 10f ? viewH : 1920f;
        float safeViewW = (foregroundRoot != null && foregroundRoot.rect.width > 10f)
            ? foregroundRoot.rect.width
            : 1080f;

        int maxBiome = LevelProgressionData.BiomeCount - 1;
        float clamped = Mathf.Clamp(smoothedBiomeBlend, 0f, maxBiome);
        int lowerBiome = Mathf.FloorToInt(clamped);
        int upperBiome = Mathf.Min(maxBiome, lowerBiome + 1);
        float rawT = clamped - lowerBiome;
        // Çift yumuşatılmış S-eğrisi (smootherstep)
        float smoothT = rawT * rawT * rawT * (rawT * (rawT * 6f - 15f) + 10f);

        UpdateMidgroundLayer(currentBottom, safeViewH, lowerBiome, upperBiome, smoothT, force);

        float scrollDelta = 0f;
        if (!force && hasLastScroll)
        {
            scrollDelta = currentBottom - lastScrollBottom;
        }
        lastScrollBottom = currentBottom;
        hasLastScroll = true;

        float safeDt = force ? 0f : Mathf.Min(dt, 0.05f);
        UpdateForegroundParticles(safeViewW, safeViewH, lowerBiome, upperBiome, smoothT, scrollDelta, safeDt);
    }

    private void UpdateMidgroundLayer(
        float currentBottom,
        float viewH,
        int lowerBiome,
        int upperBiome,
        float smoothT,
        bool force)
    {
        // %45 paralaks: kaydırmaya bağlı yumuşak dikey derinlik salınımı
        float parallaxRad = currentBottom * MidgroundParallaxFactor * MidgroundParallaxFreq;
        float shiftY = -Mathf.Sin(parallaxRad) * (viewH * MidgroundMaxShiftRatio);
        Vector2 shiftPos = new Vector2(0f, shiftY);

        if (midgroundRectA != null)
        {
            midgroundRectA.anchoredPosition = shiftPos;
        }
        if (midgroundRectB != null)
        {
            midgroundRectB.anchoredPosition = shiftPos;
        }

        if (!force && lowerBiome == lastLowerBiome && upperBiome == lastUpperBiome && Mathf.Abs(smoothT - lastSmoothT) < 0.001f)
        {
            return;
        }

        lastLowerBiome = lowerBiome;
        lastUpperBiome = upperBiome;
        lastSmoothT = smoothT;

        Sprite lowerSprite = GetMidgroundSprite(lowerBiome);
        Sprite upperSprite = GetMidgroundSprite(upperBiome);

        // Şeffaf silüetler için karşılıklı erime (eksik biyom varsa temizce 0 alfaya söner)
        if (midgroundA != null)
        {
            if (midgroundA.sprite != lowerSprite)
            {
                midgroundA.sprite = lowerSprite;
            }

            float alphaA = (lowerSprite != null) ? (1f - smoothT) * MidgroundTargetAlpha : 0f;
            bool showA = alphaA > 0.003f;
            if (midgroundA.enabled != showA)
            {
                midgroundA.enabled = showA;
            }
            if (showA)
            {
                midgroundA.color = new Color(1f, 1f, 1f, alphaA);
            }
        }

        if (midgroundB != null)
        {
            if (midgroundB.sprite != upperSprite)
            {
                midgroundB.sprite = upperSprite;
            }

            float alphaB = (upperSprite != null && upperBiome != lowerBiome) ? smoothT * MidgroundTargetAlpha : 0f;
            bool showB = alphaB > 0.003f;
            if (midgroundB.enabled != showB)
            {
                midgroundB.enabled = showB;
            }
            if (showB)
            {
                midgroundB.color = new Color(1f, 1f, 1f, alphaB);
            }
        }
    }

    private void UpdateForegroundParticles(
        float viewW,
        float viewH,
        int lowerBiome,
        int upperBiome,
        float smoothT,
        float scrollDelta,
        float dt)
    {
        float halfW = viewW * 0.5f;
        float halfH = viewH * 0.5f;
        float boundW = halfW + ParticleWrapMargin;
        float boundH = halfH + ParticleWrapMargin;
        float spanW = boundW * 2f;
        float spanH = boundH * 2f;

        // Baskın biyoma göre parçacık şeklini (kar tanesi / toz / pırıltı) güncelle
        int dominantBiome = smoothT < 0.5f ? lowerBiome : upperBiome;
        if (dominantBiome != lastParticleStyleBiome)
        {
            lastParticleStyleBiome = dominantBiome;
            ApplyParticleSpritesForBiome(dominantBiome);
        }

        // Biyomlar arası renk ve yön geçişi
        GetBiomeParticleColors(lowerBiome, out Color lowerPrimary, out Color lowerAccent);
        GetBiomeParticleColors(upperBiome, out Color upperPrimary, out Color upperAccent);
        Color activePrimary = Color.Lerp(lowerPrimary, upperPrimary, smoothT);
        Color activeAccent = Color.Lerp(lowerAccent, upperAccent, smoothT);

        // Biyom 1 (Buzul Geçit) kar taneleri aşağı süzülür (-1), diğer biyomlar hafifçe yukarı (+1)
        float lowerDirY = (lowerBiome == 1) ? -1f : 1f;
        float upperDirY = (upperBiome == 1) ? -1f : 1f;
        float dirY = Mathf.Lerp(lowerDirY, upperDirY, smoothT);

        // Biyom 0 hafif diyagonal güneş esintisi, diğerlerinde yumuşak yatay salınım
        float lowerDiagX = (lowerBiome == 0) ? 14f : 0f;
        float upperDiagX = (upperBiome == 0) ? 14f : 0f;
        float diagDriftX = Mathf.Lerp(lowerDiagX, upperDiagX, smoothT);

        float scrollShiftY = scrollDelta * ForegroundParallaxFactor;
        float time = Time.unscaledTime;

        for (int i = 0; i < ParticleCount; i++)
        {
            AtmosphereParticle p = particles[i];
            if (p.rect == null || p.image == null)
            {
                continue;
            }

            // %125 ön plan derinlik paralaksı + biyoma özgü sakin ortam hareketi
            p.y -= scrollShiftY;
            p.y += dirY * p.baseSpeedY * dt;
            p.x += (diagDriftX + Mathf.Sin(time * p.freq + p.phase) * p.driftX) * dt;

            // Ekran sınırları içinde kesintisiz sarma (wrap)
            if (p.y < -boundH)
            {
                p.y = boundH - ((-boundH - p.y) % spanH);
            }
            else if (p.y > boundH)
            {
                p.y = -boundH + ((p.y - boundH) % spanH);
            }

            if (p.x < -boundW)
            {
                p.x = boundW - ((-boundW - p.x) % spanW);
            }
            else if (p.x > boundW)
            {
                p.x = -boundW + ((p.x - boundW) % spanW);
            }

            p.rect.anchoredPosition = new Vector2(p.x, p.y);

            if (p.rotSpeed != 0f)
            {
                p.rotAngle = (p.rotAngle + p.rotSpeed * dt) % 360f;
                p.rect.localRotation = Quaternion.Euler(0f, 0f, p.rotAngle);
            }

            float twinkle = 0.66f + 0.34f * Mathf.Sin(time * (p.freq * 1.35f) + p.phase);
            Color baseCol = p.isAccentVariant ? activeAccent : activePrimary;
            baseCol.a = p.baseAlpha * twinkle;
            p.image.color = baseCol;

            particles[i] = p;
        }
    }

    private void BuildForegroundParticlePool()
    {
        for (int i = 0; i < ParticleCount; i++)
        {
            GameObject pObj = CreateUIObject($"AtmoParticle_{i}", foregroundRoot);
            RectTransform rt = pObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);

            bool isAccent = (i % 3 == 0);
            float size = isAccent
                ? Mathf.Lerp(14f, 24f, ((i * 7) % 5) / 4f)
                : Mathf.Lerp(10f, 22f, ((i * 5) % 6) / 5f);
            rt.sizeDelta = new Vector2(size, size);

            // Deterministik ve dengeli başlangıç dağılımı
            float nx = (((i * 37 + 11) % 19) / 18f) * 2f - 1f;
            float ny = (((i * 53 + 7) % 17) / 16f) * 2f - 1f;
            float startX = nx * 510f;
            float startY = ny * 920f;
            rt.anchoredPosition = new Vector2(startX, startY);

            Image img = pObj.AddComponent<Image>();
            img.sprite = isAccent ? diamondSparkleSprite : softGlowSprite;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0.35f);

            particles[i] = new AtmosphereParticle
            {
                rect = rt,
                image = img,
                x = startX,
                y = startY,
                size = size,
                baseSpeedY = Mathf.Lerp(18f, 44f, ((i * 11) % 7) / 6f),
                driftX = Mathf.Lerp(10f, 26f, ((i * 13) % 5) / 4f),
                phase = i * 1.19f,
                freq = 0.75f + (i % 5) * 0.22f,
                baseAlpha = isAccent ? 0.56f : 0.44f,
                rotAngle = (i * 29f) % 360f,
                rotSpeed = isAccent ? (i % 2 == 0 ? 22f : -22f) : (i % 2 == 0 ? 12f : -12f),
                isAccentVariant = isAccent
            };
        }
    }

    private void ApplyParticleSpritesForBiome(int biomeIndex)
    {
        Sprite primarySprite = (biomeIndex == 1) ? snowflakeSprite : softGlowSprite;
        Sprite accentSprite = diamondSparkleSprite;

        for (int i = 0; i < ParticleCount; i++)
        {
            Image img = particles[i].image;
            if (img == null)
            {
                continue;
            }

            Sprite target = particles[i].isAccentVariant ? accentSprite : primarySprite;
            if (img.sprite != target)
            {
                img.sprite = target;
            }
        }
    }

    private static void GetBiomeParticleColors(int biomeIndex, out Color primary, out Color accent)
    {
        if (biomeIndex == 0)
        {
            primary = Biome0DustGold;
            accent = Biome0MintSparkle;
            return;
        }

        if (biomeIndex == 1)
        {
            primary = Biome1SnowWhite;
            accent = Biome1CyanFrost;
            return;
        }

        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(biomeIndex);
        primary = Color.Lerp(biome.pathStripe, Color.white, 0.32f);
        accent = Color.Lerp(WarmGoldAccent, biome.pathStripe, 0.22f);
    }

    private Sprite GetMidgroundSprite(int biomeIndex)
    {
        if (biomeMidgroundSprites == null || biomeMidgroundSprites.Length == 0)
        {
            return null;
        }

        if (biomeIndex >= 0 && biomeIndex < biomeMidgroundSprites.Length)
        {
            return biomeMidgroundSprites[biomeIndex];
        }

        return null;
    }

    private static Image CreateMidgroundBand(string name, Transform parent, out RectTransform rt)
    {
        GameObject obj = CreateUIObject(name, parent);
        rt = obj.GetComponent<RectTransform>();
        // Alt-orta ufuk şeridi (y: 0.05..0.68)
        rt.anchorMin = new Vector2(0f, 0.05f);
        rt.anchorMax = new Vector2(1f, 0.68f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        Image img = obj.AddComponent<Image>();
        img.preserveAspect = false;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.enabled = false;
        return img;
    }

    private void EnsureParticleSprites()
    {
        const int size = 32;
        float half = size * 0.5f;

        if (softGlowSprite == null)
        {
            softGlowTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - dist);
                    a = a * a * (3f - 2f * a);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            softGlowTex.SetPixels(pixels);
            softGlowTex.Apply();
            softGlowSprite = Sprite.Create(softGlowTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        if (diamondSparkleSprite == null)
        {
            diamondSparkleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ax = Mathf.Abs(x + 0.5f - half) / half;
                    float ay = Mathf.Abs(y + 0.5f - half) / half;
                    // 4 uçlu zarif elmas parıltısı
                    float star = Mathf.Clamp01(1f - (Mathf.Pow(ax, 0.65f) + Mathf.Pow(ay, 0.65f)));
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(ax * ax + ay * ay) * 2.1f);
                    float a = Mathf.Clamp01(Mathf.Max(star * 1.15f, core));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            diamondSparkleTex.SetPixels(pixels);
            diamondSparkleTex.Apply();
            diamondSparkleSprite = Sprite.Create(diamondSparkleTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        if (snowflakeSprite == null)
        {
            snowflakeTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r >= 0.96f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // 6 kollu kristal kar tanesi + yumuşak merkez parıltısı
                    float angle = Mathf.Atan2(dy, dx);
                    float sixFold = Mathf.Abs(Mathf.Cos(angle * 3f));
                    float arm = Mathf.SmoothStep(0.76f, 0.96f, sixFold) * Mathf.Clamp01(1f - r * 0.95f);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - 0.45f) * 6.5f) * 0.55f;
                    float core = Mathf.Clamp01(1f - r * 2.6f);
                    float a = Mathf.Clamp01(Mathf.Max(arm, Mathf.Max(ring, core)));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            snowflakeTex.SetPixels(pixels);
            snowflakeTex.Apply();
            snowflakeSprite = Sprite.Create(snowflakeTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
