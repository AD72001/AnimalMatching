using System;
using UnityEngine;

// Everything that is remembered between sessions.
public static class SaveData
{
    private const int StartCoins = 200;

    public static event Action CoinsChanged;

    public static int Coins
    {
        get => PlayerPrefs.GetInt("coins", StartCoins);
        private set
        {
            PlayerPrefs.SetInt("coins", value);
            PlayerPrefs.Save();
            CoinsChanged?.Invoke();
        }
    }

    // Levels won in a row, without losing or leaving one.
    public static int WinStreak
    {
        get => PlayerPrefs.GetInt("winStreak", 0);
        set => PlayerPrefs.SetInt("winStreak", value);
    }

    public static bool MusicOn
    {
        get => PlayerPrefs.GetInt("music", 1) == 1;
        set => PlayerPrefs.SetInt("music", value ? 1 : 0);
    }

    public static bool SfxOn
    {
        get => PlayerPrefs.GetInt("sfx", 1) == 1;
        set => PlayerPrefs.SetInt("sfx", value ? 1 : 0);
    }

    public static int GetStars(int level) => PlayerPrefs.GetInt($"stars_{level}", 0);
    public static int GetHighScore(int level) => PlayerPrefs.GetInt($"score_{level}", 0);

    // The first level is always open, the others open when the one before is finished.
    public static bool IsUnlocked(int level) => level == 0 || GetStars(level - 1) > 0;

    public static void SaveResult(int level, int stars, int score)
    {
        PlayerPrefs.SetInt($"stars_{level}", Mathf.Max(stars, GetStars(level)));
        PlayerPrefs.SetInt($"score_{level}", Mathf.Max(score, GetHighScore(level)));
        PlayerPrefs.Save();
    }

    public static void AddCoins(int amount) => Coins += amount;

    public static bool TrySpend(int amount)
    {
        if (Coins < amount) return false;

        Coins -= amount;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEvents() => CoinsChanged = null;
}
