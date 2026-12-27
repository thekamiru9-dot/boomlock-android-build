using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UI butonlarına basıldığında sıfır-GC ve zaman ölçeğinden bağımsız
/// kısa bir küçülme/sekme hissi ekler.
/// </summary>
[DisallowMultipleComponent]
public class UIButtonPressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [Header("Basma Efekti Ayarları")]
    [Range(0.7f, 1f)]
    [SerializeField] private float pressedScale = 0.94f;

    [Min(1f)]
    [SerializeField] private float animSpeed = 16f;

    private Transform cachedTransform;
    private Button cachedButton;
    private Vector3 baseScale = Vector3.one;
    private Vector3 targetScale = Vector3.one;
    private bool isAnimating;

    private void Awake()
    {
        cachedTransform = transform;
        baseScale = cachedTransform.localScale;
        targetScale = baseScale;
        TryGetComponent(out cachedButton);
    }

    private void OnEnable()
    {
        ResetScaleImmediate();
    }

    private void OnDisable()
    {
        ResetScaleImmediate();
    }

    private void Update()
    {
        if (!isAnimating)
        {
            return;
        }

        // Oyun duraklatılmış olsa bile buton tepkisi akıcı kalsın
        float step = 1f - Mathf.Exp(-animSpeed * Time.unscaledDeltaTime);
        Vector3 current = Vector3.LerpUnclamped(cachedTransform.localScale, targetScale, step);

        if ((current - targetScale).sqrMagnitude <= 0.000001f)
        {
            cachedTransform.localScale = targetScale;
            isAnimating = false;
            return;
        }

        cachedTransform.localScale = current;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (cachedButton != null && !cachedButton.interactable)
        {
            return;
        }

        targetScale = baseScale * pressedScale;
        isAnimating = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ReturnToBaseScale();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ReturnToBaseScale();
    }

    private void ReturnToBaseScale()
    {
        targetScale = baseScale;
        if ((cachedTransform.localScale - baseScale).sqrMagnitude > 0.000001f)
        {
            isAnimating = true;
        }
        else
        {
            cachedTransform.localScale = baseScale;
            isAnimating = false;
        }
    }

    private void ResetScaleImmediate()
    {
        if (cachedTransform == null)
        {
            cachedTransform = transform;
        }

        targetScale = baseScale;
        cachedTransform.localScale = baseScale;
        isAnimating = false;
    }
}
