using System;
using LitMotion;
using LitMotion.Extensions;
using TMPro;
using UnityEngine;

/// <summary>
/// Prizma Atölyesi için LitMotion v2 tabanlı, havuzlanmış (sıfır çalışma zamanı Instantiate/Destroy)
/// ve boşta hiç Update maliyeti oluşturmayan görsel efekt (juice) yöneticisi.
/// </summary>
public class BoomLockJuiceFX : MonoBehaviour
{
    private const int ShardPoolSize = 24;
    private const int RingPoolSize = 4;
    private const int PopupPoolSize = 8;

    private const int RingSortingOrder = 14;
    private const int ShardSortingOrder = 15;
    private const int HintRingSortingOrder = 16;
    private const int PopupSortingOrder = 20;

    private const float PopupFontSize = 4.6f;
    private const float PopupDuration = 0.85f;
    private const float PopupHoldDuration = 0.42f;
    private const float PopupRiseDistance = 0.85f;

    private const float MinShardDuration = 0.45f;
    private const float MaxShardDuration = 0.60f;

    private const float HintPulseHalfDuration = 0.48f;

    private static readonly Action<float, ShardSlot> UpdateShardAction = UpdateShard;
    private static readonly Action<Color, TextMeshPro> SetTmpColorAction = SetTmpColor;
    private static readonly Action<Vector3, Transform> SetTransformPositionAction = SetTransformPosition;

    public static BoomLockJuiceFX Instance { get; private set; }

    [Header("Efekt Görselleri ve Yazı Tipi")]
    [SerializeField] private Sprite shardSprite;
    [SerializeField] private Sprite ringSprite;
    [SerializeField] private TMP_FontAsset popupFont;

    private sealed class ShardSlot
    {
        public GameObject gameObject;
        public Transform transform;
        public SpriteRenderer renderer;
        public MotionHandle motionHandle;
        public Action onComplete;

        public Vector3 startPos;
        public Vector3 velocity;
        public float gravity;
        public float startRotZ;
        public float angularSpeed;
        public float startScale;
        public float duration;
        public Color baseColor;
    }

    private sealed class RingSlot
    {
        public GameObject gameObject;
        public Transform transform;
        public SpriteRenderer renderer;
        public MotionHandle scaleHandle;
        public MotionHandle colorHandle;
        public Action onComplete;
    }

    private sealed class PopupSlot
    {
        public GameObject gameObject;
        public Transform transform;
        public TextMeshPro textMesh;
        public MotionHandle posHandle;
        public MotionHandle scaleHandle;
        public MotionHandle colorHandle;
        public Action onComplete;
    }

    private ShardSlot[] shardPool;
    private RingSlot[] ringPool;
    private PopupSlot[] popupPool;

    private GameObject hintRingObject;
    private Transform hintRingTransform;
    private SpriteRenderer hintRingRenderer;
    private MotionHandle hintScaleHandle;
    private MotionHandle hintColorHandle;
    private MotionHandle hintTimerHandle;
    private Action hideHintAction;

    private Camera punchedCamera;
    private Vector3 cameraBasePos;
    private MotionHandle cameraShakeHandle;
    private bool isCameraShaking;
    private Action onCameraPunchCompleteAction;

    private Texture2D fallbackTexture;
    private Sprite fallbackSprite;
    private TMP_FontAsset appliedPopupFont;
    private Material popupSharedMaterial;

    private float shardUnitScale = 1f;
    private float ringUnitScale = 1f;

    private int nextShardIndex;
    private int nextRingIndex;
    private int nextPopupIndex;
    private bool isInitialized;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        InitializePools();
    }

    private void OnDisable()
    {
        ClearEffects();
    }

    private void OnDestroy()
    {
        ClearEffects();

        if (Instance == this)
        {
            Instance = null;
        }

        if (popupSharedMaterial != null)
        {
            Destroy(popupSharedMaterial);
            popupSharedMaterial = null;
        }

        if (fallbackSprite != null)
        {
            Destroy(fallbackSprite);
            fallbackSprite = null;
        }

        if (fallbackTexture != null)
        {
            Destroy(fallbackTexture);
            fallbackTexture = null;
        }
    }

    /// <summary>
    /// Efekt sprite'larını ve yüzen metin yazı tipini güvenli şekilde atar.
    /// Birden çok kez veya havuz kurulumundan önce/sonra çağrılabilir.
    /// </summary>
    public void ConfigureAssets(Sprite newShardSprite, Sprite newRingSprite, TMP_FontAsset newPopupFont)
    {
        if (newShardSprite != null)
        {
            shardSprite = newShardSprite;
        }

        if (newRingSprite != null)
        {
            ringSprite = newRingSprite;
        }

        if (newPopupFont != null)
        {
            popupFont = newPopupFont;
        }

        if (!isInitialized)
        {
            return;
        }

        ApplyConfiguredAssets();
    }

    /// <summary>
    /// Belirtilen dünya konumunda yerçekimli, dönerek küçülüp sönen seramik kırık patlaması oynatır.
    /// </summary>
    public void PlayShardBurst(Vector3 worldPos, Color tint, int count = 8)
    {
        if (!isInitialized || shardPool == null)
        {
            return;
        }

        int clampedCount = Mathf.Clamp(count, 1, ShardPoolSize);
        float angleStep = (Mathf.PI * 2f) / clampedCount;

        for (int i = 0; i < clampedCount; i++)
        {
            ShardSlot slot = shardPool[nextShardIndex];
            nextShardIndex = (nextShardIndex + 1) % ShardPoolSize;

            CancelHandle(ref slot.motionHandle);

            float angle = i * angleStep + UnityEngine.Random.Range(-0.28f, 0.28f);
            float speed = UnityEngine.Random.Range(1.8f, 3.6f);
            float upwardBoost = UnityEngine.Random.Range(0.75f, 1.45f);
            float spinSign = UnityEngine.Random.value < 0.5f ? -1f : 1f;

            slot.startPos = worldPos;
            slot.velocity = new Vector3(
                Mathf.Cos(angle) * speed,
                Mathf.Sin(angle) * speed + upwardBoost,
                0f);
            slot.gravity = UnityEngine.Random.Range(6.2f, 8.6f);
            slot.startRotZ = UnityEngine.Random.Range(0f, 360f);
            slot.angularSpeed = spinSign * UnityEngine.Random.Range(200f, 520f);
            slot.startScale = UnityEngine.Random.Range(0.16f, 0.28f) * shardUnitScale;
            slot.duration = UnityEngine.Random.Range(MinShardDuration, MaxShardDuration);

            // Seramik parıltısı hissi için parçacık tonunda hafif beyaz karışım varyasyonu.
            Color shardColor = Color.Lerp(tint, Color.white, UnityEngine.Random.Range(0.06f, 0.34f));
            shardColor.a = tint.a > 0f ? tint.a : 1f;
            slot.baseColor = shardColor;

            slot.transform.position = slot.startPos;
            slot.transform.rotation = Quaternion.Euler(0f, 0f, slot.startRotZ);
            slot.transform.localScale = new Vector3(slot.startScale, slot.startScale, 1f);
            slot.renderer.color = slot.baseColor;
            slot.gameObject.SetActive(true);

            slot.motionHandle = LMotion.Create(0f, slot.duration, slot.duration)
                .WithEase(Ease.Linear)
                .WithOnComplete(slot.onComplete)
                .Bind(slot, UpdateShardAction);
        }
    }

    /// <summary>
    /// Belirtilen dünya konumunda yumuşakça genişleyip sönen parlak bir seramik halka efekti oynatır.
    /// </summary>
    public void PlayRingPulse(Vector3 worldPos, Color tint, float maxScale = 1.8f, float duration = 0.34f)
    {
        if (!isInitialized || ringPool == null)
        {
            return;
        }

        float safeDuration = Mathf.Max(0.05f, duration);
        float safeMaxScale = Mathf.Max(0.1f, maxScale);

        RingSlot slot = ringPool[nextRingIndex];
        nextRingIndex = (nextRingIndex + 1) % RingPoolSize;

        CancelHandle(ref slot.scaleHandle);
        CancelHandle(ref slot.colorHandle);

        float endUniform = safeMaxScale * ringUnitScale;
        Vector3 startScale = new Vector3(endUniform * 0.24f, endUniform * 0.24f, 1f);
        Vector3 endScale = new Vector3(endUniform, endUniform, 1f);

        Color startColor = tint;
        Color endColor = tint;
        endColor.a = 0f;

        slot.transform.position = worldPos;
        slot.transform.localScale = startScale;
        slot.renderer.color = startColor;
        slot.gameObject.SetActive(true);

        slot.scaleHandle = LMotion.Create(startScale, endScale, safeDuration)
            .WithEase(Ease.OutQuad)
            .BindToLocalScale(slot.transform);

        slot.colorHandle = LMotion.Create(startColor, endColor, safeDuration)
            .WithEase(Ease.OutQuad)
            .WithOnComplete(slot.onComplete)
            .BindToColor(slot.renderer);
    }

    /// <summary>
    /// Ana kameraya kayma (drift) yapmayan kısa bir mikro sarsıntı uygular.
    /// Ardışık çağrılarda temel kamera konumu korunur ve bitişte tam yerine döner.
    /// </summary>
    public void PlayCameraPunch(float strength = 0.08f, float duration = 0.16f)
    {
        if (!isInitialized)
        {
            return;
        }

        float safeStrength = Mathf.Max(0f, strength);
        float safeDuration = Mathf.Max(0.04f, duration);
        if (safeStrength <= 0f)
        {
            return;
        }

        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return;
        }

        if (isCameraShaking && punchedCamera != null && punchedCamera == activeCamera)
        {
            // Sarsıntı sürerken tekrar çağrılırsa temel konum yeniden okunmaz, kayma önlenir.
            CancelHandle(ref cameraShakeHandle);
            punchedCamera.transform.position = cameraBasePos;
        }
        else
        {
            RestoreCameraIfNeeded();
            punchedCamera = activeCamera;
            cameraBasePos = activeCamera.transform.position;
        }

        isCameraShaking = true;
        uint seed = (uint)UnityEngine.Random.Range(1, int.MaxValue);

        cameraShakeHandle = LMotion.Shake.Create(cameraBasePos, new Vector3(safeStrength, safeStrength, 0f), safeDuration)
            .WithFrequency(18)
            .WithDampingRatio(2.4f)
            .WithRandomSeed(seed)
            .WithOnComplete(onCameraPunchCompleteAction)
            .Bind(punchedCamera.transform, SetTransformPositionAction);
    }

    /// <summary>
    /// Dünya uzayında zıplayarak açılan, yukarı süzülüp yumuşakça kaybolan bilgilendirme metni oynatır.
    /// </summary>
    public void PlayFloatingText(Vector3 worldPos, string text, Color color)
    {
        if (!isInitialized || popupPool == null || string.IsNullOrEmpty(text))
        {
            return;
        }

        PopupSlot slot = popupPool[nextPopupIndex];
        nextPopupIndex = (nextPopupIndex + 1) % PopupPoolSize;

        CancelHandle(ref slot.posHandle);
        CancelHandle(ref slot.scaleHandle);
        CancelHandle(ref slot.colorHandle);

        slot.textMesh.text = text;
        slot.textMesh.color = color;
        slot.transform.position = worldPos;
        slot.transform.localScale = Vector3.zero;
        slot.gameObject.SetActive(true);

        slot.posHandle = LMotion.Create(worldPos, worldPos + Vector3.up * PopupRiseDistance, PopupDuration)
            .WithEase(Ease.OutCubic)
            .BindToPosition(slot.transform);

        // 0 -> 1.15 -> 1.0 ölçek patlaması; ikinci adım başlangıçta erken zıplamasın diye ImmediateBind kapatılır.
        slot.scaleHandle = LSequence.Create()
            .Append(LMotion.Create(Vector3.zero, Vector3.one * 1.15f, 0.14f)
                .WithEase(Ease.OutBack)
                .BindToLocalScale(slot.transform))
            .Append(LMotion.Create(Vector3.one * 1.15f, Vector3.one, 0.11f)
                .WithEase(Ease.OutQuad)
                .WithImmediateBind(false)
                .BindToLocalScale(slot.transform))
            .Run();

        Color endColor = color;
        endColor.a = 0f;

        slot.colorHandle = LMotion.Create(color, endColor, PopupDuration - PopupHoldDuration)
            .WithDelay(PopupHoldDuration, DelayType.FirstLoop, skipValuesDuringDelay: true)
            .WithEase(Ease.InQuad)
            .WithOnComplete(slot.onComplete)
            .Bind(slot.textMesh, SetTmpColorAction);
    }

    /// <summary>
    /// İpucu verilen hücreyi altın renkli nabız halkasıyla vurgular ve süre sonunda otomatik gizler.
    /// </summary>
    public void ShowHintRing(Vector3 worldPos, float cellSize, float duration = 2.6f)
    {
        if (!isInitialized || hintRingObject == null)
        {
            return;
        }

        HideHintRing();

        float safeCellSize = Mathf.Max(0.2f, cellSize);
        float safeDuration = Mathf.Max(0.2f, duration);

        float minUniform = safeCellSize * 0.94f * ringUnitScale;
        float maxUniform = safeCellSize * 1.18f * ringUnitScale;
        Vector3 minScale = new Vector3(minUniform, minUniform, 1f);
        Vector3 maxScale = new Vector3(maxUniform, maxUniform, 1f);

        Color goldBright = new Color(1f, 0.84f, 0.22f, 0.96f);
        Color goldSoft = new Color(1f, 0.93f, 0.56f, 0.46f);

        hintRingTransform.position = worldPos;
        hintRingTransform.localScale = minScale;
        hintRingRenderer.color = goldBright;
        hintRingObject.SetActive(true);

        hintScaleHandle = LMotion.Create(minScale, maxScale, HintPulseHalfDuration)
            .WithEase(Ease.InOutSine)
            .WithLoops(-1, LoopType.Yoyo)
            .BindToLocalScale(hintRingTransform);

        hintColorHandle = LMotion.Create(goldBright, goldSoft, HintPulseHalfDuration)
            .WithEase(Ease.InOutSine)
            .WithLoops(-1, LoopType.Yoyo)
            .BindToColor(hintRingRenderer);

        hintTimerHandle = LMotion.Create(0f, 1f, safeDuration)
            .WithOnComplete(hideHintAction)
            .RunWithoutBinding();
    }

    /// <summary>
    /// Tüm aktif efekt animasyonlarını iptal eder, havuz nesnelerini gizler ve kamerayı temel konumuna döndürür.
    /// </summary>
    public void ClearEffects()
    {
        if (shardPool != null)
        {
            for (int i = 0; i < shardPool.Length; i++)
            {
                DeactivateShard(shardPool[i]);
            }
        }

        if (ringPool != null)
        {
            for (int i = 0; i < ringPool.Length; i++)
            {
                DeactivateRing(ringPool[i]);
            }
        }

        if (popupPool != null)
        {
            for (int i = 0; i < popupPool.Length; i++)
            {
                DeactivatePopup(popupPool[i]);
            }
        }

        HideHintRing();
        RestoreCameraIfNeeded();
    }

    private void InitializePools()
    {
        CreateFallbackSprite();

        hideHintAction = OnHintTimerComplete;
        onCameraPunchCompleteAction = OnCameraPunchComplete;

        shardPool = new ShardSlot[ShardPoolSize];
        for (int i = 0; i < ShardPoolSize; i++)
        {
            GameObject go = new GameObject($"FX_Shard_{i}");
            go.transform.SetParent(transform, false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = ShardSortingOrder;
            go.SetActive(false);

            ShardSlot slot = new ShardSlot
            {
                gameObject = go,
                transform = go.transform,
                renderer = sr
            };
            slot.onComplete = () => OnShardComplete(slot);
            shardPool[i] = slot;
        }

        ringPool = new RingSlot[RingPoolSize];
        for (int i = 0; i < RingPoolSize; i++)
        {
            GameObject go = new GameObject($"FX_Ring_{i}");
            go.transform.SetParent(transform, false);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = RingSortingOrder;
            go.SetActive(false);

            RingSlot slot = new RingSlot
            {
                gameObject = go,
                transform = go.transform,
                renderer = sr
            };
            slot.onComplete = () => OnRingComplete(slot);
            ringPool[i] = slot;
        }

        hintRingObject = new GameObject("FX_HintRing");
        hintRingObject.transform.SetParent(transform, false);
        hintRingTransform = hintRingObject.transform;
        hintRingRenderer = hintRingObject.AddComponent<SpriteRenderer>();
        hintRingRenderer.sortingOrder = HintRingSortingOrder;
        hintRingObject.SetActive(false);

        popupPool = new PopupSlot[PopupPoolSize];
        for (int i = 0; i < PopupPoolSize; i++)
        {
            GameObject go = new GameObject($"FX_Popup_{i}", typeof(TextMeshPro));
            go.transform.SetParent(transform, false);

            TextMeshPro tmp = go.GetComponent<TextMeshPro>();
            tmp.fontSize = PopupFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.sortingOrder = PopupSortingOrder;
            tmp.raycastTarget = false;
            tmp.rectTransform.sizeDelta = new Vector2(8f, 2f);
            go.SetActive(false);

            PopupSlot slot = new PopupSlot
            {
                gameObject = go,
                transform = go.transform,
                textMesh = tmp
            };
            slot.onComplete = () => OnPopupComplete(slot);
            popupPool[i] = slot;
        }

        isInitialized = true;
        ApplyConfiguredAssets();
    }

    private void CreateFallbackSprite()
    {
        fallbackTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            name = "BoomLockJuiceFX_FallbackTex",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        fallbackTexture.SetPixel(0, 0, Color.white);
        fallbackTexture.Apply(false, true);

        fallbackSprite = Sprite.Create(
            fallbackTexture,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f);
        fallbackSprite.name = "BoomLockJuiceFX_FallbackSprite";
    }

    private void ApplyConfiguredAssets()
    {
        Sprite activeShardSprite = shardSprite != null ? shardSprite : fallbackSprite;
        Sprite activeRingSprite = ringSprite != null ? ringSprite : fallbackSprite;

        shardUnitScale = ComputeNormalizedScale(activeShardSprite);
        ringUnitScale = ComputeNormalizedScale(activeRingSprite);

        if (shardPool != null)
        {
            for (int i = 0; i < shardPool.Length; i++)
            {
                shardPool[i].renderer.sprite = activeShardSprite;
            }
        }

        if (ringPool != null)
        {
            for (int i = 0; i < ringPool.Length; i++)
            {
                ringPool[i].renderer.sprite = activeRingSprite;
            }
        }

        if (hintRingRenderer != null)
        {
            hintRingRenderer.sprite = activeRingSprite;
        }

        TMP_FontAsset activeFont = popupFont != null ? popupFont : TMP_Settings.defaultFontAsset;
        if (activeFont != null && popupPool != null)
        {
            bool shouldRebuildMaterial = activeFont != appliedPopupFont || popupSharedMaterial == null;
            Material previousMaterial = shouldRebuildMaterial ? popupSharedMaterial : null;

            if (shouldRebuildMaterial)
            {
                popupSharedMaterial = CreatePopupMaterial(activeFont);
                appliedPopupFont = activeFont;
            }

            for (int i = 0; i < popupPool.Length; i++)
            {
                TextMeshPro tmp = popupPool[i].textMesh;
                tmp.font = activeFont;
                if (popupSharedMaterial != null)
                {
                    tmp.fontSharedMaterial = popupSharedMaterial;
                }
                tmp.UpdateMeshPadding();
            }

            if (previousMaterial != null)
            {
                Destroy(previousMaterial);
            }
        }
    }

    private static Material CreatePopupMaterial(TMP_FontAsset font)
    {
        if (font == null || font.material == null)
        {
            return null;
        }

        Material mat = new Material(font.material)
        {
            name = "BoomLockJuiceFX_PopupSharedMat"
        };

        // Aydınlık arka planlarda okunabilirliği artırmak için koyu ince dış çizgi ve yumuşak gölge ekle.
        if (mat.HasProperty(ShaderUtilities.ID_OutlineWidth) && mat.HasProperty(ShaderUtilities.ID_OutlineColor))
        {
            mat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.07f, 0.13f, 0.22f, 0.90f));
        }

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlayDilate) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
        {
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.06f, 0.10f, 0.18f, 0.42f));
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.12f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.22f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.15f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.35f);
        }

        return mat;
    }

    private static float ComputeNormalizedScale(Sprite sprite)
    {
        if (sprite == null)
        {
            return 1f;
        }

        float maxExtent = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
        return maxExtent > 0.0001f ? 1f / maxExtent : 1f;
    }

    private static void UpdateShard(float elapsed, ShardSlot slot)
    {
        float u = slot.duration > 0.0001f ? Mathf.Clamp01(elapsed / slot.duration) : 1f;

        Vector3 pos = slot.startPos;
        pos.x += slot.velocity.x * elapsed;
        pos.y += slot.velocity.y * elapsed - 0.5f * slot.gravity * elapsed * elapsed;
        slot.transform.position = pos;

        slot.transform.rotation = Quaternion.Euler(0f, 0f, slot.startRotZ + slot.angularSpeed * elapsed);

        float scale = slot.startScale * Mathf.Lerp(1f, 0.12f, u * u);
        slot.transform.localScale = new Vector3(scale, scale, 1f);

        Color c = slot.baseColor;
        c.a = slot.baseColor.a * (1f - u * u);
        slot.renderer.color = c;
    }

    private static void SetTmpColor(Color color, TextMeshPro textMesh)
    {
        textMesh.color = color;
    }

    private static void SetTransformPosition(Vector3 position, Transform targetTransform)
    {
        targetTransform.position = position;
    }

    private static void CancelHandle(ref MotionHandle handle)
    {
        if (handle.IsActive())
        {
            handle.Cancel();
        }

        handle = MotionHandle.None;
    }

    private static void DeactivateShard(ShardSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        CancelHandle(ref slot.motionHandle);
        if (slot.gameObject != null && slot.gameObject.activeSelf)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private static void DeactivateRing(RingSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        CancelHandle(ref slot.scaleHandle);
        CancelHandle(ref slot.colorHandle);
        if (slot.gameObject != null && slot.gameObject.activeSelf)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private static void DeactivatePopup(PopupSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        CancelHandle(ref slot.posHandle);
        CancelHandle(ref slot.scaleHandle);
        CancelHandle(ref slot.colorHandle);
        if (slot.gameObject != null && slot.gameObject.activeSelf)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private static void OnShardComplete(ShardSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        // Tamamlanan tutamacı Cancel çağırmadan yalnızca sıfırla.
        slot.motionHandle = MotionHandle.None;
        if (slot.gameObject != null && slot.gameObject.activeSelf)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private static void OnRingComplete(RingSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        slot.colorHandle = MotionHandle.None;
        CancelHandle(ref slot.scaleHandle);
        if (slot.gameObject != null && slot.gameObject.activeSelf)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private static void OnPopupComplete(PopupSlot slot)
    {
        if (slot == null)
        {
            return;
        }

        slot.colorHandle = MotionHandle.None;
        CancelHandle(ref slot.posHandle);
        CancelHandle(ref slot.scaleHandle);
        if (slot.gameObject != null && slot.gameObject.activeSelf)
        {
            slot.gameObject.SetActive(false);
        }
    }

    private void OnHintTimerComplete()
    {
        hintTimerHandle = MotionHandle.None;
        CancelHandle(ref hintScaleHandle);
        CancelHandle(ref hintColorHandle);

        if (hintRingObject != null && hintRingObject.activeSelf)
        {
            hintRingObject.SetActive(false);
        }
    }

    private void HideHintRing()
    {
        CancelHandle(ref hintScaleHandle);
        CancelHandle(ref hintColorHandle);
        CancelHandle(ref hintTimerHandle);

        if (hintRingObject != null && hintRingObject.activeSelf)
        {
            hintRingObject.SetActive(false);
        }
    }

    private void OnCameraPunchComplete()
    {
        if (punchedCamera != null)
        {
            punchedCamera.transform.position = cameraBasePos;
        }

        isCameraShaking = false;
        punchedCamera = null;
        cameraShakeHandle = MotionHandle.None;
    }

    private void RestoreCameraIfNeeded()
    {
        CancelHandle(ref cameraShakeHandle);

        if (isCameraShaking && punchedCamera != null)
        {
            punchedCamera.transform.position = cameraBasePos;
        }

        isCameraShaking = false;
        punchedCamera = null;
    }
}
