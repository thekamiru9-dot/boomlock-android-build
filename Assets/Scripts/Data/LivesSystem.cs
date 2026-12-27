using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// Candy Crush tarzı can (kalp) sistemi: toplam 5 can hakkı, her 15 dakikada 1 can yenilenmesi.
/// Çevrimdışı geçen süre UTC zaman damgası ile PlayerPrefs üzerinden otomatik hesaplanır.
/// </summary>
public static class LivesSystem
{
    public const int MaxLives = 5;
    public const int RegenIntervalSeconds = 15 * 60; // 15 dakika
    public const int SingleLifeCostCoins = 40;
    public const int RefillCostCoins = 150;

    private const string LivesCountKey = "BoomLock_Lives_Count";
    private const string NextRegenTicksKey = "BoomLock_Lives_NextRegenTicks";

    /// <summary>
    /// Can sayısı değiştiğinde (harcama, yenilenme, doldurma) tetiklenir.
    /// </summary>
    public static event Action OnLivesChanged;

    /// <summary>
    /// Mevcut can sayısını (yenilenme süresini hesaba katarak) döndürür.
    /// </summary>
    public static int GetLives()
    {
        return RefreshRegenInternal(false);
    }

    /// <summary>
    /// Oyuncunun en az 1 canı olup olmadığını döndürür.
    /// </summary>
    public static bool HasLife()
    {
        return GetLives() > 0;
    }

    /// <summary>
    /// Yenilenme hesaplamasını şimdi çalıştırır; artış olduysa OnLivesChanged olayını tetikler.
    /// </summary>
    public static int RefreshRegen()
    {
        return RefreshRegenInternal(true);
    }

    /// <summary>
    /// Bir sonraki canın dolmasına kalan saniyeyi döndürür. Canlar tamsa 0 döner.
    /// </summary>
    public static int GetSecondsUntilNextLife()
    {
        int lives = RefreshRegenInternal(false);
        if (lives >= MaxLives)
        {
            return 0;
        }

        long nextTicks = ReadNextRegenTicks();
        long nowTicks = DateTime.UtcNow.Ticks;
        if (nextTicks <= nowTicks)
        {
            return 0;
        }

        double remaining = TimeSpan.FromTicks(nextTicks - nowTicks).TotalSeconds;
        return Mathf.Max(0, Mathf.CeilToInt((float)remaining));
    }

    /// <summary>
    /// Saniyeyi "MM:SS" biçimine çevirir.
    /// </summary>
    public static string FormatCountdown(int totalSeconds)
    {
        int clamped = Mathf.Max(0, totalSeconds);
        int mins = clamped / 60;
        int secs = clamped % 60;
        return $"{mins:00}:{secs:00}";
    }

    /// <summary>
    /// 1 can harcar (ör. seviye kaybedildiğinde). Can zaten 0 ise false döner.
    /// </summary>
    public static bool ConsumeLife()
    {
        int lives = RefreshRegenInternal(false);
        if (lives <= 0)
        {
            return false;
        }

        bool wasFull = lives >= MaxLives;
        lives--;

        PlayerPrefs.SetInt(LivesCountKey, lives);
        if (wasFull)
        {
            long nextTicks = DateTime.UtcNow.AddSeconds(RegenIntervalSeconds).Ticks;
            WriteNextRegenTicks(nextTicks);
        }

        PlayerPrefs.Save();
        OnLivesChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// Can ekler (tavan: MaxLives).
    /// </summary>
    public static void AddLives(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        int lives = RefreshRegenInternal(false);
        int newLives = Mathf.Clamp(lives + amount, 0, MaxLives);
        if (newLives == lives)
        {
            return;
        }

        PlayerPrefs.SetInt(LivesCountKey, newLives);
        if (newLives >= MaxLives)
        {
            WriteNextRegenTicks(0L);
        }

        PlayerPrefs.Save();
        OnLivesChanged?.Invoke();
    }

    /// <summary>
    /// Canları anında maksimum (5) seviyesine doldurur.
    /// </summary>
    public static void RefillFull()
    {
        PlayerPrefs.SetInt(LivesCountKey, MaxLives);
        WriteNextRegenTicks(0L);
        PlayerPrefs.Save();
        OnLivesChanged?.Invoke();
    }

    /// <summary>
    /// Prizma ile +1 can satın almayı dener.
    /// </summary>
    public static bool TryBuySingleLifeWithCoins()
    {
        int lives = RefreshRegenInternal(false);
        if (lives >= MaxLives)
        {
            return false;
        }

        if (!DailyRewardSystem.TrySpendPrismCoins(SingleLifeCostCoins))
        {
            return false;
        }

        AddLives(1);
        return true;
    }

    /// <summary>
    /// Prizma ile tüm canları (5) doldurmayı dener.
    /// </summary>
    public static bool TryRefillWithCoins()
    {
        int lives = RefreshRegenInternal(false);
        if (lives >= MaxLives)
        {
            return false;
        }

        if (!DailyRewardSystem.TrySpendPrismCoins(RefillCostCoins))
        {
            return false;
        }

        RefillFull();
        return true;
    }

    private static int RefreshRegenInternal(bool notifyIfChanged)
    {
        if (!PlayerPrefs.HasKey(LivesCountKey))
        {
            PlayerPrefs.SetInt(LivesCountKey, MaxLives);
            WriteNextRegenTicks(0L);
            PlayerPrefs.Save();
            return MaxLives;
        }

        int lives = Mathf.Clamp(PlayerPrefs.GetInt(LivesCountKey, MaxLives), 0, MaxLives);
        if (lives >= MaxLives)
        {
            if (ReadNextRegenTicks() != 0L)
            {
                WriteNextRegenTicks(0L);
                PlayerPrefs.Save();
            }
            return MaxLives;
        }

        long nowTicks = DateTime.UtcNow.Ticks;
        long nextTicks = ReadNextRegenTicks();
        if (nextTicks <= 0L)
        {
            nextTicks = nowTicks + TimeSpan.FromSeconds(RegenIntervalSeconds).Ticks;
            WriteNextRegenTicks(nextTicks);
            PlayerPrefs.Save();
            return lives;
        }

        if (nowTicks < nextTicks)
        {
            return lives;
        }

        long intervalTicks = TimeSpan.FromSeconds(RegenIntervalSeconds).Ticks;
        long elapsedAfterFirst = nowTicks - nextTicks;
        int gained = 1 + (int)(elapsedAfterFirst / intervalTicks);
        int oldLives = lives;
        lives = Mathf.Min(MaxLives, lives + gained);

        PlayerPrefs.SetInt(LivesCountKey, lives);
        if (lives >= MaxLives)
        {
            WriteNextRegenTicks(0L);
        }
        else
        {
            long newNextTicks = nextTicks + (gained * intervalTicks);
            WriteNextRegenTicks(newNextTicks);
        }

        PlayerPrefs.Save();

        if (notifyIfChanged && lives != oldLives)
        {
            OnLivesChanged?.Invoke();
        }

        return lives;
    }

    private static long ReadNextRegenTicks()
    {
        string raw = PlayerPrefs.GetString(NextRegenTicksKey, "0");
        if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks))
        {
            return ticks;
        }
        return 0L;
    }

    private static void WriteNextRegenTicks(long ticks)
    {
        PlayerPrefs.SetString(NextRegenTicksKey, ticks.ToString(CultureInfo.InvariantCulture));
    }
}
