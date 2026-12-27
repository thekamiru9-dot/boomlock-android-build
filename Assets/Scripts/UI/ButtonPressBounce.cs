using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// UI butonlarına sıfır-GC coroutine (Time.unscaledDeltaTime) ile
/// hafif basma (0.94) ve bırakınca yaylanarak geri dönme (bounce) hissi verir.
/// </summary>
public class ButtonPressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    [SerializeField] private float pressedScale = 0.94f;
    [SerializeField] private float overshootScale = 1.03f;
    [SerializeField] private float pressDuration = 0.07f;
    [SerializeField] private float bounceDuration = 0.08f;
    [SerializeField] private float settleDuration = 0.09f;

    private RectTransform cachedRect;
    private Button cachedButton;
    private Vector3 baseScale = Vector3.one;
    private Coroutine activeRoutine;
    private bool isPressed;
    private bool baseScaleCached;

    private void Awake()
    {
        CacheComponents();
    }

    private void OnEnable()
    {
        CacheComponents();
        if (cachedRect != null)
        {
            cachedRect.localScale = baseScale;
        }
        isPressed = false;
    }

    private void OnDisable()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        if (cachedRect != null && baseScaleCached)
        {
            cachedRect.localScale = baseScale;
        }
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!CanAnimate())
        {
            return;
        }

        // Tüm arayüz ve harita butonlarında parmak değdiği anda hafif dokunsal titreşim ver.
        if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
        {
            HapticsManager.PlayLight();
        }

        isPressed = true;
        StartScaleRoutine(PlayPressRoutine());
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!isPressed)
        {
            return;
        }

        isPressed = false;
        if (!CanAnimate())
        {
            ResetScaleImmediately();
            return;
        }

        StartScaleRoutine(PlayReleaseBounceRoutine());
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isPressed)
        {
            return;
        }

        isPressed = false;
        if (!CanAnimate())
        {
            ResetScaleImmediately();
            return;
        }

        StartScaleRoutine(PlayReleaseBounceRoutine());
    }

    private void CacheComponents()
    {
        if (cachedRect == null)
        {
            cachedRect = transform as RectTransform;
        }

        if (cachedButton == null)
        {
            cachedButton = GetComponent<Button>();
        }

        if (!baseScaleCached && cachedRect != null)
        {
            baseScale = cachedRect.localScale;
            baseScaleCached = true;
        }
    }

    private bool CanAnimate()
    {
        if (!isActiveAndEnabled || cachedRect == null)
        {
            return false;
        }

        if (cachedButton != null && !cachedButton.interactable)
        {
            return false;
        }

        return true;
    }

    private void StartScaleRoutine(IEnumerator routine)
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
        }

        activeRoutine = StartCoroutine(routine);
    }

    private void ResetScaleImmediately()
    {
        if (activeRoutine != null)
        {
            StopCoroutine(activeRoutine);
            activeRoutine = null;
        }

        if (cachedRect != null && baseScaleCached)
        {
            cachedRect.localScale = baseScale;
        }
    }

    private IEnumerator PlayPressRoutine()
    {
        Vector3 start = cachedRect.localScale;
        Vector3 target = baseScale * pressedScale;
        float elapsed = 0f;

        while (elapsed < pressDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = pressDuration > 0f ? Mathf.Clamp01(elapsed / pressDuration) : 1f;
            float eased = 1f - (1f - t) * (1f - t);
            cachedRect.localScale = Vector3.LerpUnclamped(start, target, eased);
            yield return null;
        }

        cachedRect.localScale = target;
        activeRoutine = null;
    }

    private IEnumerator PlayReleaseBounceRoutine()
    {
        Vector3 start = cachedRect.localScale;
        Vector3 peak = baseScale * overshootScale;
        float elapsed = 0f;

        while (elapsed < bounceDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = bounceDuration > 0f ? Mathf.Clamp01(elapsed / bounceDuration) : 1f;
            float eased = 1f - (1f - t) * (1f - t);
            cachedRect.localScale = Vector3.LerpUnclamped(start, peak, eased);
            yield return null;
        }

        cachedRect.localScale = peak;
        elapsed = 0f;

        while (elapsed < settleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = settleDuration > 0f ? Mathf.Clamp01(elapsed / settleDuration) : 1f;
            float eased = t * (2f - t);
            cachedRect.localScale = Vector3.LerpUnclamped(peak, baseScale, eased);
            yield return null;
        }

        cachedRect.localScale = baseScale;
        activeRoutine = null;
    }
}
