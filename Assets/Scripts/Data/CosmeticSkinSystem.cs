using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tek bir kozmetik temaya ait 5 temel 3D düğüm sprite'ını taşır
/// (Veri, Kilitli/Kabuklu Veri, Köprü, Hedef, Portal).
/// </summary>
public struct SkinSpriteSet
{
    public Sprite dataNode;
    public Sprite dataLockedNode;
    public Sprite bridgeNode;
    public Sprite targetNode;
    public Sprite portalNode;

    public bool HasAnySprite =>
        dataNode != null || dataLockedNode != null || bridgeNode != null || targetNode != null || portalNode != null;

    public bool HasAllSprites =>
        dataNode != null && dataLockedNode != null && bridgeNode != null && targetNode != null && portalNode != null;
}

/// <summary>
/// Tek bir kozmetik görünüm (skin) paketinin salt okunur renk ve mağaza verisi.
/// </summary>
public readonly struct CosmeticSkinInfo
{
    public readonly string id;
    public readonly string name;
    public readonly string description;
    public readonly int price;
    public readonly Color dataTint;
    public readonly Color bridgeTint;
    public readonly Color targetTint;
    public readonly Color portalTint;
    public readonly Color hazardTint;
    public readonly Color pillarTint;
    public readonly Color timeBonusTint;

    public CosmeticSkinInfo(
        string id,
        string name,
        string description,
        int price,
        Color dataTint,
        Color bridgeTint,
        Color targetTint,
        Color portalTint,
        Color hazardTint,
        Color pillarTint,
        Color timeBonusTint)
    {
        this.id = id;
        this.name = name;
        this.description = description;
        this.price = price;
        this.dataTint = dataTint;
        this.bridgeTint = bridgeTint;
        this.targetTint = targetTint;
        this.portalTint = portalTint;
        this.hazardTint = hazardTint;
        this.pillarTint = pillarTint;
        this.timeBonusTint = timeBonusTint;
    }
}

/// <summary>
/// Prizma bakiyesiyle satın alınabilen blok/düğüm temalarını ve
/// kayıtlı 3D sprite setlerini PlayerPrefs üzerinden yöneten statik sistem.
/// </summary>
public static class CosmeticSkinSystem
{
    private const string DefaultSkinId = "classic";
    private const string SelectedIdKey = "BoomLock_Skin_SelectedId";
    private const string OwnedKeyPrefix = "BoomLock_Skin_Owned_";
    private const string PrismCoinsKey = "BoomLock_PrismCoins";

    private static readonly Dictionary<string, SkinSpriteSet> RegisteredSprites =
        new Dictionary<string, SkinSpriteSet>(StringComparer.Ordinal);

    private static readonly CosmeticSkinInfo[] Skins = new CosmeticSkinInfo[]
    {
        new CosmeticSkinInfo(
            "classic",
            "Klasik Porselen",
            "Güneşli atölye standardı",
            0,
            Color.white,
            Color.white,
            Color.white,
            Color.white,
            Color.white,
            Color.white,
            Color.white),
        new CosmeticSkinInfo(
            "glacier",
            "Buzul Kristal",
            "Soğuk kırağı ve saf buz",
            250,
            new Color(0.78f, 0.90f, 1.0f, 1f),
            new Color(0.80f, 0.96f, 1.0f, 1f),
            new Color(0.72f, 0.98f, 0.98f, 1f),
            new Color(0.72f, 0.88f, 1.0f, 1f),
            new Color(0.82f, 0.80f, 1.0f, 1f),
            new Color(0.84f, 0.92f, 0.98f, 1f),
            new Color(0.84f, 0.98f, 1.0f, 1f)),
        new CosmeticSkinInfo(
            "sapphire",
            "Safir Gece",
            "Kraliyet mavisi ve altın",
            450,
            new Color(0.72f, 0.82f, 1.0f, 1f),
            new Color(1.0f, 0.94f, 0.72f, 1f),
            new Color(0.68f, 0.94f, 0.98f, 1f),
            new Color(0.76f, 0.78f, 1.0f, 1f),
            new Color(0.90f, 0.72f, 0.96f, 1f),
            new Color(0.82f, 0.86f, 0.96f, 1f),
            new Color(0.76f, 0.92f, 1.0f, 1f)),
        new CosmeticSkinInfo(
            "rosegold",
            "Gül Kuvars",
            "İnci gül ve şampanya",
            700,
            new Color(1.0f, 0.84f, 0.90f, 1f),
            new Color(1.0f, 0.90f, 0.78f, 1f),
            new Color(0.86f, 0.96f, 0.90f, 1f),
            new Color(0.94f, 0.84f, 1.0f, 1f),
            new Color(0.96f, 0.78f, 0.88f, 1f),
            new Color(1.0f, 0.92f, 0.88f, 1f),
            new Color(0.92f, 0.96f, 1.0f, 1f))
    };

    /// <summary>
    /// Aktif kozmetik tema değiştiğinde veya yeni bir tema satın alındığında tetiklenir.
    /// </summary>
    public static event Action OnSkinChanged;

    /// <summary>
    /// Mevcut toplam kozmetik tema sayısını döndürür.
    /// </summary>
    public static int SkinCount => Skins.Length;

    /// <summary>
    /// İndekse göre kozmetik tema bilgisini döndürür.
    /// </summary>
    public static CosmeticSkinInfo GetSkin(int index)
    {
        int clamped = Mathf.Clamp(index, 0, Skins.Length - 1);
        return Skins[clamped];
    }

    /// <summary>
    /// Kimliğe göre kozmetik tema bilgisini döndürür; bulunamazsa klasik temayı verir.
    /// </summary>
    public static CosmeticSkinInfo GetSkinById(string skinId)
    {
        int idx = FindSkinIndex(skinId);
        return idx >= 0 ? Skins[idx] : Skins[0];
    }

    /// <summary>
    /// Verilen tema kimliği için 3D sprite setini çalışma zamanı kayıt defterine ekler.
    /// </summary>
    public static void RegisterSkinSprites(string skinId, SkinSpriteSet sprites)
    {
        if (string.IsNullOrEmpty(skinId) || !sprites.HasAnySprite)
        {
            return;
        }

        RegisteredSprites[skinId] = sprites;
    }

    /// <summary>
    /// Verilen tema kimliği için 3D düğüm sprite'larını doğrudan kayıt defterine ekler.
    /// </summary>
    public static void RegisterPack(string id, Sprite data, Sprite bridge, Sprite target, Sprite portal, Sprite dataLocked = null)
    {
        RegisterSkinSprites(id, new SkinSpriteSet
        {
            dataNode = data,
            dataLockedNode = dataLocked,
            bridgeNode = bridge,
            targetNode = target,
            portalNode = portal
        });
    }

    /// <summary>
    /// Aktif olarak kuşanılmış temanın 3D sprite setini döndürür.
    /// </summary>
    public static bool TryGetActiveSkinSprites(out SkinSpriteSet sprites)
    {
        return TryGetSkinSprites(GetActiveSkinId(), out sprites);
    }

    /// <summary>
    /// Verilen tema kimliğinin 3D sprite setini döndürür.
    /// </summary>
    public static bool TryGetSkinSprites(string skinId, out SkinSpriteSet sprites)
    {
        if (!string.IsNullOrEmpty(skinId) && RegisteredSprites.TryGetValue(skinId, out sprites) && sprites.HasAnySprite)
        {
            return true;
        }

#if UNITY_EDITOR
        if (TryLoadEditorFallbackSprites(skinId, out sprites))
        {
            RegisteredSprites[skinId] = sprites;
            return true;
        }
#endif

        sprites = default;
        return false;
    }

    /// <summary>
    /// Seçili olan aktif kozmetik temayı döndürür.
    /// </summary>
    public static CosmeticSkinInfo GetActiveSkin()
    {
        string activeId = GetActiveSkinId();
        int idx = FindSkinIndex(activeId);
        return idx >= 0 ? Skins[idx] : Skins[0];
    }

    /// <summary>
    /// Seçili kozmetik temanın kimliğini (id) döndürür.
    /// </summary>
    public static string GetActiveSkinId()
    {
        string saved = PlayerPrefs.GetString(SelectedIdKey, DefaultSkinId);
        if (string.IsNullOrEmpty(saved) || FindSkinIndex(saved) < 0 || !IsOwned(saved))
        {
            return DefaultSkinId;
        }

        return saved;
    }

    /// <summary>
    /// Verilen kimliğe sahip temanın oyuncu tarafından sahip olunup olunmadığını kontrol eder.
    /// </summary>
    public static bool IsOwned(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        int idx = FindSkinIndex(id);
        if (idx < 0)
        {
            return false;
        }

        if (id == DefaultSkinId || Skins[idx].price <= 0)
        {
            return true;
        }

        return PlayerPrefs.GetInt(OwnedKeyPrefix + id, 0) == 1;
    }

    /// <summary>
    /// Prizma bakiyesi yeterliyse temayı satın alır, otomatik kuşanır ve olayı tetikler.
    /// </summary>
    public static bool TryPurchase(string id)
    {
        int idx = FindSkinIndex(id);
        if (idx < 0)
        {
            return false;
        }

        if (IsOwned(id))
        {
            return Equip(id);
        }

        CosmeticSkinInfo skin = Skins[idx];
        int currentCoins = DailyRewardSystem.GetPrismCoins();
        if (currentCoins < skin.price)
        {
            return false;
        }

        // DailyRewardSystem.AddPrismCoins negatif değerleri yoksaydığı için
        // aynı PlayerPrefs anahtarı üzerinden güvenli düşüm yapılır.
        int remainingCoins = Mathf.Max(0, currentCoins - skin.price);
        PlayerPrefs.SetInt(PrismCoinsKey, remainingCoins);
        PlayerPrefs.SetInt(OwnedKeyPrefix + skin.id, 1);
        PlayerPrefs.SetString(SelectedIdKey, skin.id);
        PlayerPrefs.Save();

        OnSkinChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Sahip olunan bir temayı aktif olarak kuşanır ve olayı tetikler.
    /// </summary>
    public static bool Equip(string id)
    {
        if (!IsOwned(id))
        {
            return false;
        }

        PlayerPrefs.SetString(SelectedIdKey, id);
        PlayerPrefs.Save();

        OnSkinChanged?.Invoke();
        return true;
    }

    private static int FindSkinIndex(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return -1;
        }

        for (int i = 0; i < Skins.Length; i++)
        {
            if (Skins[i].id == id)
            {
                return i;
            }
        }

        return -1;
    }

#if UNITY_EDITOR
    private static bool TryLoadEditorFallbackSprites(string skinId, out SkinSpriteSet sprites)
    {
        sprites = default;
        if (string.IsNullOrEmpty(skinId))
        {
            return false;
        }

        if (skinId == "classic")
        {
            sprites.dataNode = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/spr_node_data.png");
            sprites.dataLockedNode = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/spr_node_data_locked.png");
            sprites.bridgeNode = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/spr_node_bridge.png");
            sprites.targetNode = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/spr_node_target.png");
            sprites.portalNode = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Generated/spr_node_portal.png");
            return sprites.HasAnySprite;
        }

        string folderName = null;
        if (skinId == "glacier")
        {
            folderName = "Glacier";
        }
        else if (skinId == "sapphire")
        {
            folderName = "Sapphire";
        }
        else if (skinId == "rosegold")
        {
            folderName = "RoseGold";
        }

        if (string.IsNullOrEmpty(folderName))
        {
            return false;
        }

        string basePath = "Assets/Sprites/Skins/" + folderName;
        sprites.dataNode = LoadFirstMatchingSprite(basePath, "data");
        sprites.dataLockedNode = LoadFirstMatchingSprite(basePath, "data_locked");
        sprites.bridgeNode = LoadFirstMatchingSprite(basePath, "bridge");
        sprites.targetNode = LoadFirstMatchingSprite(basePath, "target");
        sprites.portalNode = LoadFirstMatchingSprite(basePath, "portal");
        return sprites.HasAnySprite;
    }

    private static Sprite LoadFirstMatchingSprite(string folderPath, string role)
    {
        Sprite direct = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(folderPath + "/node_" + role + ".png");
        if (direct != null)
        {
            return direct;
        }

        Sprite prefixed = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(folderPath + "/spr_node_" + role + ".png");
        return prefixed;
    }
#endif
}
