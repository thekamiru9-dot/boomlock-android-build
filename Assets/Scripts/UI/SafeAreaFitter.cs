using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mobil cihazlardaki çentik ve sistem çubuklarına göre UI alanını güvenli sınırlara oturtur
/// ve üst CanvasScaler ölçekleme eksenini tüm ekran oranlarına (tablet -> 21:9 telefon) uyarlar.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private const float ReferencePortraitAspect = 9f / 16f;

    private RectTransform rectTransform;
    private CanvasScaler parentCanvasScaler;
    private Rect lastSafeArea = Rect.zero;
    private Vector2Int lastScreenSize = Vector2Int.zero;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvasScaler = GetComponentInParent<CanvasScaler>();
        ApplySafeArea();
    }

    private void OnEnable()
    {
        rectTransform = GetComponent<RectTransform>();
        parentCanvasScaler = GetComponentInParent<CanvasScaler>();
        ApplySafeArea();
    }

    private void Update()
    {
        if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height)
        {
            ApplySafeArea();
        }
    }

    private void ApplySafeArea()
    {
        if (rectTransform == null)
        {
            return;
        }

        if (parentCanvasScaler == null)
        {
            parentCanvasScaler = GetComponentInParent<CanvasScaler>();
        }

        Rect safeArea = Screen.safeArea;
        lastSafeArea = safeArea;
        lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        if (Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        // Dar/uzun telefonlarda (19.5:9, 20:9, 21:9) genişliğe göre, geniş ekranlarda (tablet) yüksekliğe göre ölçekle
        if (parentCanvasScaler != null && parentCanvasScaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
        {
            float aspect = (float)Screen.width / Screen.height;
            float targetMatch = aspect < ReferencePortraitAspect ? 0f : 1f;
            if (!Mathf.Approximately(parentCanvasScaler.matchWidthOrHeight, targetMatch))
            {
                parentCanvasScaler.matchWidthOrHeight = targetMatch;
            }
        }

        if (safeArea.width <= 0f || safeArea.height <= 0f)
        {
            safeArea = new Rect(0f, 0f, Screen.width, Screen.height);
        }

        Vector2 anchorMin = safeArea.position;
        Vector2 anchorMax = safeArea.position + safeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
