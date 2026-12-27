using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Bir günlük ödül kartının 7 günlük döngü içindeki durumu.
/// </summary>
public enum DailyRewardState
{
    Claimed,
    Available,
    Upcoming
}

/// <summary>
/// Tek bir güne ait günlük giriş ödülünün salt okunur bilgisi.
/// </summary>
public readonly struct DailyRewardInfo
{
    public readonly int day;
    public readonly int prismReward;
    public readonly int timeBoosters;
    public readonly string title;
    public readonly string subtitle;
    public readonly bool isGrandPrize;

    public DailyRewardInfo(int day, int prismReward, int timeBoosters, string title, string subtitle, bool isGrandPrize)
    {
        this.day = day;
        this.prismReward = prismReward;
        this.timeBoosters = timeBoosters;
        this.title = title;
        this.subtitle = subtitle;
        this.isGrandPrize = isGrandPrize;
    }
}

/// <summary>
/// 7 günlük giriş ödülü döngüsünü, Prizma parasını ve süre jetonlarını
/// PlayerPrefs üzerinden yöneten statik sistem.
/// </summary>
public static class DailyRewardSystem
{
    public const int CycleLength = 7;

    private const string DateFormat = "yyyy-MM-dd";

    private const string LastClaimDateKey = "BoomLock_DR_LastClaimDate";
    private const string CycleDayKey = "BoomLock_DR_CycleDay";
    private const string TotalStreakKey = "BoomLock_DR_TotalStreak";
    private const string PrismCoinsKey = "BoomLock_PrismCoins";
    private const string TimeBoostersKey = "BoomLock_TimeBoosters";

    // LevelProgressionData içindeki eski seri anahtarları ile uyum için.
    private const string LegacyStreakCountKey = "BoomLock_StreakCount";
    private const string LegacyLastPlayDateKey = "BoomLock_LastPlayDate";

    private static readonly DailyRewardInfo[] Rewards = new DailyRewardInfo[CycleLength]
    {
        new DailyRewardInfo(1, 100, 0, "+100", "PRİZMA", false),
        new DailyRewardInfo(2, 150, 0, "+150", "PRİZMA", false),
        new DailyRewardInfo(3, 100, 1, "+1 JETON", "+10 SN", false),
        new DailyRewardInfo(4, 250, 0, "+250", "PRİZMA", false),
        new DailyRewardInfo(5, 350, 0, "+350", "PRİZMA", false),
        new DailyRewardInfo(6, 200, 1, "+1 JETON", "+10 SN", false),
        new DailyRewardInfo(7, 750, 2, "+750", "BÜYÜK ÖDÜL", true)
    };

    /// <summary>
    /// Ödül durumu, Prizma bakiyesi veya süre jetonu sayısı değiştiğinde tetiklenir.
    /// </summary>
    public static event Action OnStateChanged;

    /// <summary>
    /// Belirtilen günün (1..7) ödül bilgisini döndürür.
    /// </summary>
    public static DailyRewardInfo GetRewardInfo(int day)
    {
        int clampedDay = Mathf.Clamp(day, 1, CycleLength);
        return Rewards[clampedDay - 1];
    }

    /// <summary>
    /// Bugün aktif olan döngü gününü (1..7) döndürür.
    /// </summary>
    public static int GetCurrentCycleDay()
    {
        EvaluateDateState(out bool canClaim, out bool isConsecutive, out int storedCycleDay, out int _);

        if (!canClaim)
        {
            return storedCycleDay;
        }

        if (isConsecutive)
        {
            return (storedCycleDay % CycleLength) + 1;
        }

        return 1;
    }

    /// <summary>
    /// Aktif toplam giriş serisi gün sayısını döndürür.
    /// Seri kırıldıysa veya hiç ödül alınmadıysa 0 döner.
    /// </summary>
    public static int GetClaimedStreakDays()
    {
        EvaluateDateState(out bool canClaim, out bool isConsecutive, out int _, out int storedTotalStreak);

        if (!canClaim || isConsecutive)
        {
            return storedTotalStreak;
        }

        return 0;
    }

    /// <summary>
    /// Verilen günün (1..7) alındığını, alınabilir olduğunu veya gelecekte olduğunu döndürür.
    /// </summary>
    public static DailyRewardState GetDayState(int day)
    {
        if (day < 1 || day > CycleLength)
        {
            return DailyRewardState.Upcoming;
        }

        EvaluateDateState(out bool canClaim, out bool isConsecutive, out int storedCycleDay, out int _);

        if (!canClaim)
        {
            return day <= storedCycleDay ? DailyRewardState.Claimed : DailyRewardState.Upcoming;
        }

        int targetDay = isConsecutive ? (storedCycleDay % CycleLength) + 1 : 1;

        if (targetDay == 1)
        {
            return day == 1 ? DailyRewardState.Available : DailyRewardState.Upcoming;
        }

        if (day < targetDay)
        {
            return DailyRewardState.Claimed;
        }

        if (day == targetDay)
        {
            return DailyRewardState.Available;
        }

        return DailyRewardState.Upcoming;
    }

    /// <summary>
    /// Bugünkü ödülün henüz alınıp alınamayacağını kontrol eder.
    /// </summary>
    public static bool CanClaimToday()
    {
        EvaluateDateState(out bool canClaim, out bool _, out int _, out int _);
        return canClaim;
    }

    /// <summary>
    /// Bugünkü ödülü almaya çalışır; başarılı olursa bakiyeleri günceller ve olayı tetikler.
    /// </summary>
    public static bool TryClaimToday(out DailyRewardInfo reward)
    {
        EvaluateDateState(out bool canClaim, out bool isConsecutive, out int storedCycleDay, out int storedTotalStreak);

        if (!canClaim)
        {
            reward = default;
            return false;
        }

        int nextCycleDay = isConsecutive ? (storedCycleDay % CycleLength) + 1 : 1;
        int nextTotalStreak = isConsecutive ? storedTotalStreak + 1 : 1;
        string todayStr = DateTime.Now.Date.ToString(DateFormat, CultureInfo.InvariantCulture);

        reward = GetRewardInfo(nextCycleDay);

        PlayerPrefs.SetString(LastClaimDateKey, todayStr);
        PlayerPrefs.SetInt(CycleDayKey, nextCycleDay);
        PlayerPrefs.SetInt(TotalStreakKey, nextTotalStreak);

        int newPrismCoins = Mathf.Max(0, GetPrismCoins() + reward.prismReward);
        int newTimeBoosters = Mathf.Max(0, GetTimeBoosters() + reward.timeBoosters);

        PlayerPrefs.SetInt(PrismCoinsKey, newPrismCoins);
        PlayerPrefs.SetInt(TimeBoostersKey, newTimeBoosters);

        ApplyLegacyStreakValues(nextTotalStreak, todayStr);
        PlayerPrefs.Save();

        OnStateChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Mevcut Prizma para bakiyesini döndürür.
    /// </summary>
    public static int GetPrismCoins()
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(PrismCoinsKey, 0));
    }

    /// <summary>
    /// Prizma bakiyesine belirtilen miktarı ekler.
    /// </summary>
    public static void AddPrismCoins(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int updated = Mathf.Max(0, GetPrismCoins() + amount);
        PlayerPrefs.SetInt(PrismCoinsKey, updated);
        PlayerPrefs.Save();
        OnStateChanged?.Invoke();
    }

    /// <summary>
    /// Yeterli bakiye varsa belirtilen miktarda Prizma harcar ve true döndürür.
    /// </summary>
    public static bool TrySpendPrismCoins(int amount)
    {
        if (amount <= 0)
        {
            return false;
        }

        int current = GetPrismCoins();
        if (current < amount)
        {
            return false;
        }

        PlayerPrefs.SetInt(PrismCoinsKey, current - amount);
        PlayerPrefs.Save();
        OnStateChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Mevcut süre jetonu (+10 sn) sayısını döndürür.
    /// </summary>
    public static int GetTimeBoosters()
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(TimeBoostersKey, 0));
    }

    /// <summary>
    /// Bir adet süre jetonu tüketir; jeton yoksa false döndürür.
    /// </summary>
    public static bool ConsumeTimeBooster()
    {
        int current = GetTimeBoosters();
        if (current <= 0)
        {
            return false;
        }

        PlayerPrefs.SetInt(TimeBoostersKey, current - 1);
        PlayerPrefs.Save();
        OnStateChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Günlük ödül serisini LevelProgressionData içindeki eski seri anahtarlarıyla eşitler.
    /// </summary>
    public static void SyncLegacyStreak()
    {
        int drStreak = GetClaimedStreakDays();
        if (drStreak <= 0)
        {
            return;
        }

        string lastClaimStr = PlayerPrefs.GetString(LastClaimDateKey, string.Empty);
        if (string.IsNullOrEmpty(lastClaimStr))
        {
            return;
        }

        if (ApplyLegacyStreakValues(drStreak, lastClaimStr))
        {
            PlayerPrefs.Save();
        }
    }

    private static void EvaluateDateState(
        out bool canClaim,
        out bool isConsecutive,
        out int storedCycleDay,
        out int storedTotalStreak)
    {
        storedCycleDay = Mathf.Clamp(PlayerPrefs.GetInt(CycleDayKey, 1), 1, CycleLength);
        storedTotalStreak = Mathf.Max(0, PlayerPrefs.GetInt(TotalStreakKey, 0));

        string lastClaimStr = PlayerPrefs.GetString(LastClaimDateKey, string.Empty);
        if (string.IsNullOrEmpty(lastClaimStr))
        {
            canClaim = true;
            isConsecutive = false;
            return;
        }

        if (!DateTime.TryParseExact(
                lastClaimStr,
                DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime lastClaimDate))
        {
            canClaim = true;
            isConsecutive = false;
            return;
        }

        int daysDiff = (DateTime.Now.Date - lastClaimDate.Date).Days;

        if (daysDiff == 0)
        {
            // Bugün zaten alınmış.
            canClaim = false;
            isConsecutive = false;
        }
        else if (daysDiff == 1)
        {
            // Dün alınmış; seri devam ediyor.
            canClaim = true;
            isConsecutive = true;
        }
        else if (daysDiff > 1)
        {
            // Birden fazla gün atlanmış; seri sıfırlanır.
            canClaim = true;
            isConsecutive = false;
        }
        else
        {
            // Cihaz saati geriye alınmış; kötüye kullanımı önlemek için alınmış sayılır.
            canClaim = false;
            isConsecutive = false;
        }
    }

    private static bool ApplyLegacyStreakValues(int drStreak, string lastClaimDateStr)
    {
        bool changed = false;

        int legacyStreak = Mathf.Max(0, PlayerPrefs.GetInt(LegacyStreakCountKey, 0));
        if (drStreak > legacyStreak)
        {
            PlayerPrefs.SetInt(LegacyStreakCountKey, drStreak);
            changed = true;
        }

        string legacyDate = PlayerPrefs.GetString(LegacyLastPlayDateKey, string.Empty);
        if (string.IsNullOrEmpty(legacyDate)
            || string.CompareOrdinal(lastClaimDateStr, legacyDate) > 0)
        {
            PlayerPrefs.SetString(LegacyLastPlayDateKey, lastClaimDateStr);
            changed = true;
        }

        return changed;
    }
}
