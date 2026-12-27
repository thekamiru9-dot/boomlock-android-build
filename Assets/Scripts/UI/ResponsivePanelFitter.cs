using UnityEngine;

/// <summary>
/// Menü, HUD ve açılır kartların farklı telefon, çentikli ekran, katlanabilir cihaz
/// ve tablet oranlarında aşırı gerilmeden veya taşmadan dengeli boyutta kalmasını sağlar.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class ResponsivePanelFitter : MonoBehaviour
{
    public enum FitMode
    {
        CenteredBox,
        TopBar
    }

    [SerializeField] private FitMode fitMode = FitMode.CenteredBox;

    [Header("Genişlik ve Yükseklik Sınırları (Referans Canvas Birimi)")]
    [Range(0.1f, 1f)]
    [SerializeField] private float widthFraction = 0.92f;

    [Range(0.1f, 1f)]
    [SerializeField] private float heightFraction = 0.88f;

    [Min(0f)]
    [SerializeField] private float maxWidth = 960f;

    [Min(0f)]
    [SerializeField] private float maxHeight = 1280f;

    [Header("Üst Çubuk Modu (TopBar)")]
    [SerializeField] private float topMargin = 16f;

    [Min(1f)]
    [SerializeField] private float barHeight = 128f;

    [Header("Oran Kilidi (CenteredBox - İsteğe Bağlı)")]
    [Tooltip("0'dan büyükse kutu bu en/boy (width/height) oranını koruyarak sığdırılır.")]
    [Min(0f)]
    [SerializeField] private float targetAspectRatio = 0f;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private Vector2 lastParentSize = new Vector2(-1f, -1f);

    public float TopMargin => topMargin;
    public float BarHeight => barHeight;

    private void Awake()
    {
        CacheRects();
        ApplyLayout(true);
    }

    private void OnEnable()
    {
        CacheRects();
        ApplyLayout(true);
    }

    private void OnRectTransformDimensionsChange()
    {
        ApplyLayout(false);
    }

    private void LateUpdate()
    {
        ApplyLayout(false);
    }

    /// <summary>
    /// Ayarları kod üzerinden (kurulum aracı vb.) tek seferde atar ve yerleşimi uygular.
    /// </summary>
    public void ConfigureCenteredBox(float wFrac, float hFrac, float maxW, float maxH, float aspect = 0f)
    {
        fitMode = FitMode.CenteredBox;
        widthFraction = Mathf.Clamp(wFrac, 0.1f, 1f);
        heightFraction = Mathf.Clamp(hFrac, 0.1f, 1f);
        maxWidth = Mathf.Max(0f, maxW);
        maxHeight = Mathf.Max(0f, maxH);
        targetAspectRatio = Mathf.Max(0f, aspect);
        CacheRects();
        ApplyLayout(true);
    }

    /// <summary>
    /// Üst HUD çubukları için sabit mantıksal yükseklikte ve maksimum genişlikte tepeye yapışık yerleşim ayarlar.
    /// </summary>
    public void ConfigureTopBar(float wFrac, float maxW, float height, float marginTop)
    {
        fitMode = FitMode.TopBar;
        widthFraction = Mathf.Clamp(wFrac, 0.1f, 1f);
        maxWidth = Mathf.Max(0f, maxW);
        barHeight = Mathf.Max(1f, height);
        topMargin = marginTop;
        CacheRects();
        ApplyLayout(true);
    }

    /// <summary>
    /// Mevcut ebeveyn boyutuna göre RectTransform'u hemen günceller.
    /// </summary>
    public void ForceRefresh()
    {
        CacheRects();
        ApplyLayout(true);
    }

    private void CacheRects()
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
        }

        if (rectTransform != null && rectTransform.parent != null)
        {
            parentRect = rectTransform.parent as RectTransform;
        }
    }

    private void ApplyLayout(bool force)
    {
        if (rectTransform == null)
        {
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null)
            {
                return;
            }
        }

        if (parentRect == null && rectTransform.parent != null)
        {
            parentRect = rectTransform.parent as RectTransform;
        }

        if (parentRect == null)
        {
            return;
        }

        Vector2 currentParentSize = parentRect.rect.size;
        if (currentParentSize.x <= 1f || currentParentSize.y <= 1f)
        {
            return;
        }

        if (!force && (currentParentSize - lastParentSize).sqrMagnitude < 0.25f)
        {
            return;
        }

        lastParentSize = currentParentSize;

        if (fitMode == FitMode.TopBar)
        {
            float width = currentParentSize.x * widthFraction;
            if (maxWidth > 0f)
            {
                width = Mathf.Min(width, maxWidth);
            }

            rectTransform.anchorMin = new Vector2(0.5f, 1f);
            rectTransform.anchorMax = new Vector2(0.5f, 1f);
            rectTransform.pivot = new Vector2(0.5f, 1f);
            rectTransform.anchoredPosition = new Vector2(0f, -topMargin);
            rectTransform.sizeDelta = new Vector2(width, barHeight);
            return;
        }

        float boxW = currentParentSize.x * widthFraction;
        float boxH = currentParentSize.y * heightFraction;

        if (maxWidth > 0f)
        {
            boxW = Mathf.Min(boxW, maxWidth);
        }

        if (maxHeight > 0f)
        {
            boxH = Mathf.Min(boxH, maxHeight);
        }

        if (targetAspectRatio > 0.01f && boxH > 0.01f)
        {
            float currentAspect = boxW / boxH;
            if (currentAspect > targetAspectRatio)
            {
                boxW = boxH * targetAspectRatio;
            }
            else
            {
                boxH = boxW / targetAspectRatio;
            }
        }

        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(boxW, boxH);
    }
}
