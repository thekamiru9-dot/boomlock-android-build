using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Tüm renkli Block Blast buton etiketlerine sıfır-GC, tek paylaşımlı SDF materyaliyle
/// net beyaz kalın yazı ve yumuşak koyu alt gölge uygular.
/// </summary>
public static class BlockBlastButtonLabelStyle
{
    private static readonly Color UnderlayShadowColor = new Color(0.04f, 0.08f, 0.16f, 0.48f);
    private static readonly Dictionary<Material, Material> ShadowMaterialCache = new Dictionary<Material, Material>(4);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        ShadowMaterialCache.Clear();
    }

    /// <summary>
    /// Etiketi net beyaz kalın + yumuşak koyu alt gölgeli Block Blast buton stiline getirir.
    /// </summary>
    public static void ApplyCrispShadow(TextMeshProUGUI label, bool setWhiteBold = true)
    {
        if (label == null)
        {
            return;
        }

        if (setWhiteBold)
        {
            label.color = Color.white;
            label.fontStyle = FontStyles.Bold;
        }

        Material baseMat = label.font != null ? label.font.material : label.fontSharedMaterial;
        if (baseMat == null)
        {
            return;
        }

        Material shadowMat = GetOrCreateShadowMaterial(baseMat);
        if (shadowMat != null)
        {
            label.fontSharedMaterial = shadowMat;
        }
    }

    /// <summary>
    /// Pasif/açık renkli kapsül durumuna geçildiğinde varsayılan font materyalini geri yükler.
    /// </summary>
    public static void ClearShadow(TextMeshProUGUI label)
    {
        if (label == null || label.font == null || label.font.material == null)
        {
            return;
        }

        label.fontSharedMaterial = label.font.material;
    }

    /// <summary>
    /// Sprite'ın Block Blast pofuduk buton ailesine ait olup olmadığını kontrol eder.
    /// </summary>
    public static bool IsPuffyButtonSprite(Sprite sprite)
    {
        return sprite != null && sprite.name != null && sprite.name.StartsWith("ui_btn_puffy_");
    }

    private static Material GetOrCreateShadowMaterial(Material baseMat)
    {
        if (ShadowMaterialCache.TryGetValue(baseMat, out Material cached) && cached != null)
        {
            return cached;
        }

        Material mat = new Material(baseMat)
        {
            name = baseMat.name + "_BlockBlastBtnShadow",
            hideFlags = HideFlags.DontSave
        };

        if (mat.HasProperty(ShaderUtilities.ID_UnderlayColor) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetX) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlayOffsetY) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlayDilate) &&
            mat.HasProperty(ShaderUtilities.ID_UnderlaySoftness))
        {
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, UnderlayShadowColor);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0.0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.60f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.12f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.20f);
        }

        ShadowMaterialCache[baseMat] = mat;
        return mat;
    }
}
