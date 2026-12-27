using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 100 seviyelik yumuşak zorluk eğrisini, 7 seramik biyom temasını ve
/// PlayerPrefs tabanlı ilerleme (kilit, yıldız, en iyi skor) kaydını yöneten veri sınıfı.
/// </summary>
public static class LevelProgressionData
{
    public const int TotalLevels = 100;
    public const int BiomeCount = 7;

    private const string UnlockedLevelPrefsKey = "BoomLock_UnlockedLevel";
    private const string LegacyBestLevelPrefsKey = "BoomLock_BestLevel";
    private const string LevelStarsPrefsPrefix = "BoomLock_LevelStars_";
    private const string LevelBestScorePrefsPrefix = "BoomLock_LevelBestScore_";
    private const string StreakCountPrefsKey = "BoomLock_StreakCount";
    private const string LastPlayDatePrefsKey = "BoomLock_LastPlayDate";

    private const float DefaultTwoStarRemainingRatio = 0.20f;
    private const float DefaultThreeStarRemainingRatio = 0.38f;

    /// <summary>
    /// Seviye haritası ve arka plan atmosferi için biyom renk paleti tanımı.
    /// </summary>
    public struct BiomeTheme
    {
        public int index;
        public string name;
        public int startLevel;
        public int endLevel;
        public Color skyTop;
        public Color skyBottom;
        public Color pathBase;
        public Color pathStripe;
        public Color pathBorder;
        public Color propTint;
    }

    /// <summary>
    /// Tek bir seviyenin tahta boyutu, taş adetleri, süre ve yıldız eşiği ayarları.
    /// </summary>
    public struct LevelConfig
    {
        public int level;
        public int biomeIndex;
        public int gridSize;
        public bool adjacentOnly;
        public int dataCount;
        public int hazardCount;
        public int lockedDataCount;
        public int pillarCount;
        public bool hasPortalPair;
        public float timeSeconds;
        public float hazardPenalty;
        public bool timeBonusEnabled;
        public int maxTimeBonuses;
        public bool isMilestone;
        public float twoStarRemainingRatio;
        public float threeStarRemainingRatio;
    }

    private static readonly BiomeTheme[] Biomes =
    {
        new BiomeTheme
        {
            index = 0,
            name = "İlk Köprü",
            startLevel = 1,
            endLevel = 15,
            skyTop = Hex(0xEAF4FE),
            skyBottom = Hex(0xCBE3FC),
            pathBase = Hex(0xFFFFFF),
            pathStripe = Hex(0x7DBCF8),
            pathBorder = Hex(0x9FC7F0),
            propTint = Hex(0x80C4FF)
        },
        new BiomeTheme
        {
            index = 1,
            name = "Buzul Dağı",
            startLevel = 16,
            endLevel = 30,
            skyTop = Hex(0xE8F7FF),
            skyBottom = Hex(0xBEE4FA),
            pathBase = Hex(0xF7FCFF),
            pathStripe = Hex(0x5CC3E8),
            pathBorder = Hex(0x93D2EC),
            propTint = Hex(0x67CFF2)
        },
        new BiomeTheme
        {
            index = 2,
            name = "Sütunlu Avlu",
            startLevel = 31,
            endLevel = 45,
            skyTop = Hex(0xECF8F2),
            skyBottom = Hex(0xCDECE0),
            pathBase = Hex(0xFBFFF9),
            pathStripe = Hex(0x59C9A2),
            pathBorder = Hex(0xA4D8C4),
            propTint = Hex(0x62D1AA)
        },
        new BiomeTheme
        {
            index = 3,
            name = "Portal Odası",
            startLevel = 46,
            endLevel = 60,
            skyTop = Hex(0xF2EEFF),
            skyBottom = Hex(0xDAD0FC),
            pathBase = Hex(0xFCFAFF),
            pathStripe = Hex(0x9B7DF5),
            pathBorder = Hex(0xC1B0EE),
            propTint = Hex(0xA689FA)
        },
        new BiomeTheme
        {
            index = 4,
            name = "Kemer Hattı",
            startLevel = 61,
            endLevel = 75,
            skyTop = Hex(0xFFF3E4),
            skyBottom = Hex(0xFFE0BA),
            pathBase = Hex(0xFFFCF7),
            pathStripe = Hex(0xF7A84A),
            pathBorder = Hex(0xEBC493),
            propTint = Hex(0xFFB357)
        },
        new BiomeTheme
        {
            index = 5,
            name = "Turkuaz Kule",
            startLevel = 76,
            endLevel = 90,
            skyTop = Hex(0xE4F9FC),
            skyBottom = Hex(0xB8ECF5),
            pathBase = Hex(0xF5FEFF),
            pathStripe = Hex(0x31C4DC),
            pathBorder = Hex(0x93D6E4),
            propTint = Hex(0x35CBE3)
        },
        new BiomeTheme
        {
            index = 6,
            name = "Prizma Zirve",
            startLevel = 91,
            endLevel = 100,
            skyTop = Hex(0xFFF0F4),
            skyBottom = Hex(0xFFD4E0),
            pathBase = Hex(0xFFF9FB),
            pathStripe = Hex(0xF4729C),
            pathBorder = Hex(0xEAB2C4),
            propTint = Hex(0xFF7FA8)
        }
    };

    /// <summary>
    /// Belirtilen biyom indeksine (0-6 aralığına sıkıştırılmış) ait temayı döndürür.
    /// </summary>
    public static BiomeTheme GetBiome(int biomeIndex)
    {
        int clamped = Mathf.Clamp(biomeIndex, 0, BiomeCount - 1);
        return Biomes[clamped];
    }

    /// <summary>
    /// Belirtilen seviye numarasına (1-100 aralığına sıkıştırılmış) karşılık gelen biyom temasını döndürür.
    /// </summary>
    public static BiomeTheme GetBiomeForLevel(int level)
    {
        int clamped = Mathf.Clamp(level, 1, TotalLevels);
        int biomeIndex = Mathf.Clamp((clamped - 1) / 15, 0, BiomeCount - 1);
        return Biomes[biomeIndex];
    }

    /// <summary>
    /// Belirtilen seviyenin (1-100) oynanış parametrelerini döndürür.
    /// </summary>
    public static LevelConfig GetConfig(int level)
    {
        int safeLevel = Mathf.Clamp(level, 1, TotalLevels);
        int biomeIndex = Mathf.Clamp((safeLevel - 1) / 15, 0, BiomeCount - 1);

        LevelConfig cfg = new LevelConfig
        {
            level = safeLevel,
            biomeIndex = biomeIndex,
            gridSize = 5,
            adjacentOnly = false,
            dataCount = 2,
            hazardCount = 0,
            lockedDataCount = 0,
            pillarCount = 0,
            hasPortalPair = false,
            timeSeconds = 64f,
            hazardPenalty = 4f,
            timeBonusEnabled = false,
            maxTimeBonuses = 0,
            isMilestone = IsMilestoneLevel(safeLevel),
            twoStarRemainingRatio = GetTwoStarRemainingRatio(safeLevel),
            threeStarRemainingRatio = GetThreeStarRemainingRatio(safeLevel)
        };

        switch (biomeIndex)
        {
            case 0: // İlk Köprü (L1-15): L1-9 5x5 (L5 ADIM ADIM), L10+ 7x7 ve +10sn bonus
                cfg.gridSize = safeLevel <= 9 ? 5 : 7;
                cfg.adjacentOnly = safeLevel >= 5;
                if (safeLevel <= 3)
                {
                    cfg.dataCount = safeLevel == 1 ? 2 : 3;
                    cfg.hazardCount = 0;
                    cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 1, 3, 24f, 21f);
                }
                else if (safeLevel <= 5)
                {
                    cfg.dataCount = 3;
                    cfg.hazardCount = 1;
                    // L5 ADIM ADIM geçişinde öğrenme baskısı düşük olsun
                    cfg.timeSeconds = safeLevel == 4 ? 20f : 23f;
                }
                else if (safeLevel <= 9)
                {
                    // L6-9 arası 5x5 tahtada ferah ama giderek sıkılaşan tempo (0 kilit, 0 sütun, 0 portal)
                    cfg.dataCount = 4;
                    cfg.hazardCount = safeLevel <= 7 ? 1 : 2;
                    cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 6, 9, 22f, 20f);
                }
                else if (safeLevel <= 12)
                {
                    cfg.dataCount = safeLevel == 10 ? 4 : 5;
                    cfg.hazardCount = 2;
                    cfg.timeSeconds = safeLevel == 10 ? 23f : LerpRoundedSeconds(safeLevel, 11, 12, 22f, 21f);
                }
                else
                {
                    cfg.dataCount = 6;
                    cfg.hazardCount = 3;
                    cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 13, 15, 22f, 21f);
                }
                cfg.hazardPenalty = 5f;
                cfg.lockedDataCount = 0;
                cfg.pillarCount = 0;
                cfg.hasPortalPair = false;
                cfg.timeBonusEnabled = safeLevel >= 10;
                // Playtest kalibrasyonu: 3x +10sn (+30s) tüm gerilimi yok ettiği için L10+ tavan 1 (+10sn)
                cfg.maxTimeBonuses = safeLevel < 10 ? 0 : 1;
                break;

            case 1: // Buzul Geçit (L16-30): L16 LockedDataNode girişi (0 sütun, 0 portal)
                cfg.gridSize = 7;
                cfg.adjacentOnly = true;
                if (safeLevel == 16)
                {
                    // L16 güvenli buzul kristal tanışma
                    cfg.dataCount = 6;
                    cfg.lockedDataCount = 1;
                    cfg.hazardCount = 3;
                }
                else if (safeLevel <= 19)
                {
                    cfg.dataCount = 6;
                    cfg.lockedDataCount = 2;
                    cfg.hazardCount = 3;
                }
                else if (safeLevel <= 24)
                {
                    cfg.dataCount = 6;
                    cfg.lockedDataCount = 3;
                    cfg.hazardCount = 3;
                }
                else
                {
                    cfg.dataCount = 7;
                    cfg.lockedDataCount = 3;
                    cfg.hazardCount = 4;
                }
                cfg.pillarCount = 0;
                cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 16, 30, 22f, 21f);
                cfg.hazardPenalty = 6f;
                cfg.hasPortalPair = false;
                cfg.timeBonusEnabled = true;
                cfg.maxTimeBonuses = 1;
                break;

            case 2: // Sütun Avlu (L31-45): L31 PillarNode girişi (0 portal)
                cfg.gridSize = 7;
                cfg.adjacentOnly = true;
                if (safeLevel == 31)
                {
                    // L31 güvenli sütun tanışma
                    cfg.dataCount = 7;
                    cfg.lockedDataCount = 3;
                    cfg.hazardCount = 4;
                    cfg.pillarCount = 1;
                }
                else if (safeLevel <= 35)
                {
                    cfg.dataCount = 7;
                    cfg.lockedDataCount = 3;
                    cfg.hazardCount = 4;
                    cfg.pillarCount = 2;
                }
                else if (safeLevel <= 40)
                {
                    cfg.dataCount = 7;
                    cfg.lockedDataCount = 4;
                    cfg.hazardCount = 4;
                    cfg.pillarCount = 3;
                }
                else
                {
                    cfg.dataCount = 8;
                    cfg.lockedDataCount = 4;
                    cfg.hazardCount = 4;
                    cfg.pillarCount = 4;
                }
                cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 31, 45, 22f, 21f);
                cfg.hazardPenalty = 7f;
                cfg.hasPortalPair = false;
                cfg.timeBonusEnabled = true;
                cfg.maxTimeBonuses = 1;
                break;

            case 3: // Portal Odası (L46-60): L46 PortalNode girişi + L51+ uzman eşiği (~%30 geçiş hedefi)
                cfg.gridSize = 7;
                cfg.adjacentOnly = true;
                if (safeLevel == 46)
                {
                    // L46 güvenli portal tanışma
                    cfg.dataCount = 8;
                    cfg.lockedDataCount = 4;
                    cfg.hazardCount = 4;
                    cfg.pillarCount = 3;
                    cfg.timeSeconds = 21f;
                }
                else if (safeLevel <= 50)
                {
                    cfg.dataCount = 8;
                    cfg.lockedDataCount = 4;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 3;
                    cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 47, 50, 21f, 20f);
                }
                else if (safeLevel <= 55)
                {
                    cfg.dataCount = 8;
                    cfg.lockedDataCount = 5;
                    cfg.hazardCount = 4;
                    cfg.pillarCount = 4;
                    cfg.timeSeconds = 20f;
                }
                else
                {
                    cfg.dataCount = 9;
                    cfg.lockedDataCount = 4;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 4;
                    cfg.timeSeconds = 20f;
                }
                cfg.hazardPenalty = 8f;
                cfg.hasPortalPair = true;
                cfg.timeBonusEnabled = true;
                cfg.maxTimeBonuses = 1;
                break;

            case 4: // Kemer Hattı (L61-75): Uzman rota planlama ve sıfıra yakın hata payı
                cfg.gridSize = 7;
                cfg.adjacentOnly = true;
                if (safeLevel <= 65)
                {
                    cfg.dataCount = 9;
                    cfg.lockedDataCount = 4;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 4;
                }
                else if (safeLevel <= 70)
                {
                    cfg.dataCount = 9;
                    cfg.lockedDataCount = 5;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 4;
                }
                else
                {
                    cfg.dataCount = 10;
                    cfg.lockedDataCount = 5;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 4;
                }
                cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 61, 75, 20f, 21f);
                cfg.hazardPenalty = 9f;
                cfg.hasPortalPair = true;
                cfg.timeBonusEnabled = true;
                cfg.maxTimeBonuses = 1;
                break;

            case 5: // Turkuaz Kule (L76-90): Yoğun engel, tek hatada kayıp riski
                cfg.gridSize = 7;
                cfg.adjacentOnly = true;
                if (safeLevel <= 80)
                {
                    cfg.dataCount = 10;
                    cfg.lockedDataCount = 5;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 4;
                }
                else if (safeLevel <= 85)
                {
                    cfg.dataCount = 10;
                    cfg.lockedDataCount = 5;
                    cfg.hazardCount = 5;
                    cfg.pillarCount = 5;
                }
                else
                {
                    cfg.dataCount = 10;
                    cfg.lockedDataCount = 6;
                    cfg.hazardCount = 6;
                    cfg.pillarCount = 4;
                }
                cfg.timeSeconds = 21f;
                cfg.hazardPenalty = 9f;
                cfg.hasPortalPair = true;
                cfg.timeBonusEnabled = true;
                cfg.maxTimeBonuses = 1;
                break;

            default: // Prizma Zirve (L91-100): Büyük final mücadelesi (tek hata = kayıp)
                cfg.gridSize = 7;
                cfg.adjacentOnly = true;
                if (safeLevel <= 94)
                {
                    cfg.dataCount = 10;
                    cfg.lockedDataCount = 6;
                }
                else if (safeLevel <= 98)
                {
                    cfg.dataCount = 11;
                    cfg.lockedDataCount = 6;
                }
                else if (safeLevel == 99)
                {
                    // Final öncesi çok kısa nefes alma seviyesi
                    cfg.dataCount = 10;
                    cfg.lockedDataCount = 5;
                }
                else
                {
                    cfg.dataCount = 11;
                    cfg.lockedDataCount = 7;
                }
                cfg.hazardCount = safeLevel == 99 ? 5 : 6;
                cfg.pillarCount = 5;
                cfg.timeSeconds = LerpRoundedSeconds(safeLevel, 91, 100, 21f, 22f);
                cfg.hazardPenalty = 10f;
                cfg.hasPortalPair = true;
                cfg.timeBonusEnabled = true;
                cfg.maxTimeBonuses = 1;
                break;
        }

        // Testere dişi (sawtooth) tempo: L50'ye kadar +2s, L51+ uzman bölgesinde +1s kısa mola
        int levelInBiome = safeLevel - (biomeIndex * 15);
        bool isBiomeBreather = safeLevel > 10 && (levelInBiome == 1 || levelInBiome == 6 || levelInBiome == 11);
        bool isPreMilestoneRest = safeLevel == 14 || safeLevel == 29 || safeLevel == 44 || safeLevel == 59 || safeLevel == 74 || safeLevel == 89 || safeLevel == 99;
        if (isBiomeBreather || isPreMilestoneRest)
        {
            cfg.timeSeconds += safeLevel >= 51 ? 1f : 2f;
        }
        else if (cfg.isMilestone && safeLevel >= 15)
        {
            // Kilometre taşı (boss) seviyelerinde belirgin zirve gerilimi
            cfg.lockedDataCount = Mathf.Min(cfg.dataCount, cfg.lockedDataCount + (safeLevel >= 60 && cfg.lockedDataCount < cfg.dataCount ? 1 : 0));
            cfg.timeSeconds = Mathf.Max(19f, cfg.timeSeconds - 1f);
        }

        // Yeni mekanik girişlerinde (L16 Buzul, L31 Sütun, L46 Portal) güvenli öğrenme süresi
        if (safeLevel == 16 || safeLevel == 31 || safeLevel == 46)
        {
            cfg.timeSeconds += 2f;
        }

        cfg.lockedDataCount = Mathf.Clamp(cfg.lockedDataCount, 0, cfg.dataCount);
        return cfg;
    }

    /// <summary>
    /// Kilidi açılmış en yüksek seviye numarasını döndürür.
    /// Eski BoomLock_BestLevel kaydı varsa ilerleme kaybolmasın diye otomatik taşınır.
    /// </summary>
    public static int GetUnlockedLevel()
    {
        int stored = PlayerPrefs.GetInt(UnlockedLevelPrefsKey, 1);
        int unlocked = Mathf.Clamp(stored, 1, TotalLevels);

        int legacyBestLevel = PlayerPrefs.GetInt(LegacyBestLevelPrefsKey, 0);
        if (legacyBestLevel > 1)
        {
            int migrated = Mathf.Min(TotalLevels, legacyBestLevel + 1);
            if (migrated > unlocked)
            {
                unlocked = migrated;
                PlayerPrefs.SetInt(UnlockedLevelPrefsKey, unlocked);
                PlayerPrefs.Save();
            }
        }

        return unlocked;
    }

    /// <summary>
    /// Kilidi açık en yüksek seviye değerini (1-100) doğrudan kaydeder.
    /// </summary>
    public static void SetUnlockedLevel(int level)
    {
        int clamped = Mathf.Clamp(level, 1, TotalLevels);
        PlayerPrefs.SetInt(UnlockedLevelPrefsKey, clamped);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Belirtilen seviye için kaydedilmiş en yüksek yıldız sayısını (0-3) döndürür.
    /// </summary>
    public static int GetStars(int level)
    {
        int clamped = Mathf.Clamp(level, 1, TotalLevels);
        int stored = PlayerPrefs.GetInt(LevelStarsPrefsPrefix + clamped, 0);
        return Mathf.Clamp(stored, 0, 3);
    }

    /// <summary>
    /// Belirtilen seviye için kaydedilmiş en yüksek skoru döndürür.
    /// </summary>
    public static int GetBestScore(int level)
    {
        int clamped = Mathf.Clamp(level, 1, TotalLevels);
        return Mathf.Max(0, PlayerPrefs.GetInt(LevelBestScorePrefsPrefix + clamped, 0));
    }

    /// <summary>
    /// Tüm seviyelerde toplanan toplam yıldız sayısını hesaplar.
    /// </summary>
    public static int GetTotalStars()
    {
        int total = 0;
        for (int i = 1; i <= TotalLevels; i++)
        {
            total += GetStars(i);
        }

        return total;
    }

    /// <summary>
    /// Tamamlanan seviyenin sonucunu kaydeder; en yüksek yıldız ve skoru korur, sonraki seviyenin kilidini açar.
    /// </summary>
    public static void RecordLevelResult(int level, int stars, int score)
    {
        int safeLevel = Mathf.Clamp(level, 1, TotalLevels);
        int safeStars = Mathf.Clamp(stars, 0, 3);
        int safeScore = Mathf.Max(0, score);

        string starsKey = LevelStarsPrefsPrefix + safeLevel;
        int prevStars = Mathf.Clamp(PlayerPrefs.GetInt(starsKey, 0), 0, 3);
        if (safeStars > prevStars)
        {
            PlayerPrefs.SetInt(starsKey, safeStars);
        }

        string scoreKey = LevelBestScorePrefsPrefix + safeLevel;
        int prevBestScore = Mathf.Max(0, PlayerPrefs.GetInt(scoreKey, 0));
        if (safeScore > prevBestScore)
        {
            PlayerPrefs.SetInt(scoreKey, safeScore);
        }

        int currentUnlocked = GetUnlockedLevel();
        int nextUnlocked = Mathf.Min(TotalLevels, safeLevel + 1);
        if (nextUnlocked > currentUnlocked)
        {
            PlayerPrefs.SetInt(UnlockedLevelPrefsKey, nextUnlocked);
        }

        PlayerPrefs.Save();
    }

    /// <summary>
    /// Kayıtlı günlük oyun serisi (Daily Streak) sayısını döndürür.
    /// Son oyun tarihi dün veya bugün değilse 0 döner.
    /// </summary>
    public static int GetDailyStreak()
    {
        int storedStreak = Mathf.Max(0, PlayerPrefs.GetInt(StreakCountPrefsKey, 0));
        string lastStr = PlayerPrefs.GetString(LastPlayDatePrefsKey, string.Empty);
        if (storedStreak <= 0 || string.IsNullOrEmpty(lastStr))
        {
            return 0;
        }

        if (!DateTime.TryParseExact(lastStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime lastDate))
        {
            return 0;
        }

        int daysDiff = (DateTime.Now.Date - lastDate.Date).Days;
        return (daysDiff == 0 || daysDiff == 1) ? storedStreak : 0;
    }

    /// <summary>
    /// Bugünkü oyun oturumunu günlük seri takibine işler.
    /// Aynı gün sayıyı korur, dün oynandıysa +1 artırır, daha eski/eksikse 1 olarak başlatır.
    /// </summary>
    public static int RegisterPlayToday()
    {
        DateTime today = DateTime.Now.Date;
        string todayStr = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        string lastStr = PlayerPrefs.GetString(LastPlayDatePrefsKey, string.Empty);
        int storedStreak = Mathf.Max(0, PlayerPrefs.GetInt(StreakCountPrefsKey, 0));

        if (lastStr == todayStr)
        {
            int kept = Mathf.Max(1, storedStreak);
            if (kept != storedStreak)
            {
                PlayerPrefs.SetInt(StreakCountPrefsKey, kept);
                PlayerPrefs.Save();
            }
            return kept;
        }

        int nextStreak = 1;
        if (!string.IsNullOrEmpty(lastStr)
            && DateTime.TryParseExact(lastStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime lastDate)
            && (today - lastDate.Date).Days == 1)
        {
            nextStreak = Mathf.Max(1, storedStreak + 1);
        }

        PlayerPrefs.SetInt(StreakCountPrefsKey, nextStreak);
        PlayerPrefs.SetString(LastPlayDatePrefsKey, todayStr);
        PlayerPrefs.Save();
        return nextStreak;
    }

    private static float GetTwoStarRemainingRatio(int level)
    {
        if (level <= 35)
        {
            return DefaultTwoStarRemainingRatio;
        }

        if (level <= 50)
        {
            return 0.16f;
        }

        if (level <= 75)
        {
            return 0.12f;
        }

        return 0.10f;
    }

    private static float GetThreeStarRemainingRatio(int level)
    {
        if (level <= 35)
        {
            return DefaultThreeStarRemainingRatio;
        }

        if (level <= 50)
        {
            return 0.30f;
        }

        if (level <= 75)
        {
            return 0.24f;
        }

        return 0.20f;
    }

    private static bool IsMilestoneLevel(int level)
    {
        return level == 15
            || level == 30
            || level == 45
            || level == 60
            || level == 75
            || level == 90
            || level == 100;
    }

    private static float LerpRoundedSeconds(int level, int startLevel, int endLevel, float startSeconds, float endSeconds)
    {
        float t = Mathf.InverseLerp(startLevel, endLevel, level);
        return Mathf.Round(Mathf.Lerp(startSeconds, endSeconds, t));
    }

    private static Color Hex(uint rgb)
    {
        float r = ((rgb >> 16) & 0xFF) / 255f;
        float g = ((rgb >> 8) & 0xFF) / 255f;
        float b = (rgb & 0xFF) / 255f;
        return new Color(r, g, b, 1f);
    }
}
