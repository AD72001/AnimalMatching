using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AnimalMatching.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Runs a level from the start until it is won or lost.
public sealed class GameScreen : MonoBehaviour
{
    private const int ExtraMovesPrice = 100;
    private const int ExtraMoves = 5;

    // Free power-ups at the start of a level, one more for each level won in a row.
    private static readonly PieceKind[] StreakRewards = { PieceKind.RocketH, PieceKind.Bomb, PieceKind.Rainbow };

    [SerializeField] private Board board;
    [SerializeField] private BoardEffects effects;
    [SerializeField] private GameHud hud;

    [Header("Buttons")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private BoosterButton[] boosters;

    [Header("Start")]
    [SerializeField] private Popup introPopup;
    [SerializeField] private Button introButton; // covers the screen.
    [SerializeField] private TextMeshProUGUI introTitle;
    [SerializeField] private TextMeshProUGUI introTip;
    [SerializeField] private Transform introObjectives;

    [Header("Pause")]
    [SerializeField] private Popup pausePopup;
    [SerializeField] private Button resumeButton;

    [Header("End")]
    [SerializeField] private ResultPopup winPopup;
    [SerializeField] private Button nextButton;
    [SerializeField] private Popup losePopup;
    [SerializeField] private Transform loseObjectives;
    [SerializeField] private Button extraMovesButton;

    [Header("In several popups")]
    [SerializeField] private Button[] restartButtons;
    [SerializeField] private Button[] homeButtons;

    private LevelSession _session;
    private LevelData _level;
    private int _streak;
    private BoosterButton _activeBooster; // waits until the player picks a cell.
    private bool _hasMoved;
    private bool _isOver;

    private void Start()
    {
        _level = LevelCatalog.Selected;
        _streak = SaveData.WinStreak;
        _session = _level.CreateSession(new System.Random(), ItemDatabase.ColorOf);

        var rewardCount = Mathf.Min(_streak, StreakRewards.Length);
        _session.Board.ConvertRandom(StreakRewards.Take(rewardCount));

        board.MoveUsed += OnMoveUsed;
        board.StepResolved += OnStepResolved;
        board.Settled += OnSettled;
        board.TargetPicked += OnTargetPicked;

        pauseButton.onClick.AddListener(Pause);
        resumeButton.onClick.AddListener(Resume);
        foreach (var booster in boosters) booster.Clicked += UseBooster;
        extraMovesButton.onClick.AddListener(BuyExtraMoves);
        nextButton.onClick.AddListener(PlayNext);
        foreach (var button in restartButtons) button.onClick.AddListener(() => SceneFader.Load("GameScene"));
        foreach (var button in homeButtons) button.onClick.AddListener(() => SceneFader.Load("MenuScene"));

        board.Setup(_session);
        hud.Setup(_session, _level, LevelCatalog.SelectedIndex + 1, board);

        StartCoroutine(StartRoutine(rewardCount));
    }

    private void OnDestroy() => Time.timeScale = 1;

    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused) Pause();
    }

    private IEnumerator StartRoutine(int rewardCount)
    {
        var isTapped = false;

        introTitle.SetText("LEVEL {0}", LevelCatalog.SelectedIndex + 1);
        introTip.text = rewardCount > 0 ? $"Win streak x{_streak}: {rewardCount} free power-up{(rewardCount > 1 ? "s" : "")}!" : _level.tip;
        hud.CreateObjectives(introObjectives);
        introButton.onClick.AddListener(() => isTapped = true);
        introPopup.Open();

        StartCoroutine(board.PlayIntro());

        for (var time = 0f; time < 3 && !isTapped; time += Time.deltaTime) yield return null;

        introPopup.Close();
        board.IsInputEnabled = true;
    }

    // ---------------------------------------------------------------- Progress

    private void OnMoveUsed()
    {
        if (!_hasMoved)
        {
            // Leaving a level after the first move ends the streak.
            _hasMoved = true;
            SaveData.WinStreak = 0;
        }

        hud.ShowMoves();
    }

    private void OnStepResolved(ClearStep step)
    {
        hud.AnimateScore();

        foreach (var objective in _session.Objectives)
        {
            var view = hud.ViewOf(objective);

            // More icons than needed would only distract.
            foreach (var (position, delay) in ProgressOf(objective, step).Take(view.Shown))
            {
                effects.Fly(view.Icon, board.WorldPositionOf(position), view.IconRect, delay, () => hud.CountDown(objective));
            }
        }
    }

    // Where and when this step helps the objective.
    private static IEnumerable<(Vector2Int Position, float Delay)> ProgressOf(Objective objective, ClearStep step)
    {
        switch (objective.Type)
        {
            case ObjectiveType.Collect:
                return step.Cleared.Where(cleared => cleared.Piece.Color == objective.Color)
                                   .Select(cleared => (cleared.Position, cleared.Delay));
            case ObjectiveType.Grass:
                return step.Grass.Select(hit => (hit.Position, hit.Delay));
            case ObjectiveType.Crate:
                return step.Crates.Where(hit => hit.Remaining == 0).Select(hit => (hit.Position, hit.Delay));
            default:
                return Enumerable.Empty<(Vector2Int, float)>();
        }
    }

    private void OnSettled()
    {
        if (_isOver) return;

        if (_session.IsWon) StartCoroutine(WinRoutine());
        else if (_session.IsLost) StartCoroutine(LoseRoutine());
    }

    private IEnumerator WinRoutine()
    {
        _isOver = true;
        SetPlaying(false);

        effects.Message("LEVEL COMPLETE!", 0.9f);
        Sfx.Play(SfxId.Victory);
        yield return new WaitForSeconds(1.2f);

        hud.RefreshObjectives();
        yield return board.PlayFinale();
        yield return new WaitForSeconds(0.5f);

        var index = LevelCatalog.SelectedIndex;
        var stars = _level.StarsFor(_session.Score);
        var isHighScore = _session.Score > SaveData.GetHighScore(index);

        // Playing a level again only pays for the stars that are new.
        var coins = 20 + 20 * Mathf.Max(0, stars - SaveData.GetStars(index));

        SaveData.SaveResult(index, stars, _session.Score);
        SaveData.WinStreak = _streak + 1;
        SaveData.AddCoins(coins);

        winPopup.Show(stars, _session.Score, isHighScore, coins, LevelCatalog.HasNext, effects);
    }

    private IEnumerator LoseRoutine()
    {
        SetPlaying(false);
        yield return new WaitForSeconds(0.6f);

        hud.CreateObjectives(loseObjectives);
        extraMovesButton.interactable = SaveData.Coins >= ExtraMovesPrice;
        Sfx.Play(SfxId.GameOver);
        losePopup.Open();
    }

    private void BuyExtraMoves()
    {
        if (!SaveData.TrySpend(ExtraMovesPrice)) return;

        _session.AddMoves(ExtraMoves);
        hud.ShowMoves();
        losePopup.Close();
        SetPlaying(true);
    }

    private static void PlayNext()
    {
        LevelCatalog.SelectedIndex++;
        SceneFader.Load("GameScene");
    }

    private void SetPlaying(bool isPlaying)
    {
        board.IsInputEnabled = isPlaying;
        pauseButton.interactable = isPlaying;
        foreach (var booster in boosters) booster.IsInteractable = isPlaying;
    }

    // ---------------------------------------------------------------- Boosters

    private void UseBooster(BoosterButton booster)
    {
        if (!board.IsReady) return;

        // Clicking the active booster again cancels it.
        var isCanceled = booster == _activeBooster;
        SetActiveBooster(null);
        if (isCanceled) return;

        if (SaveData.Coins < booster.Price)
        {
            ShowNotEnoughCoins();
            return;
        }

        switch (booster.Type)
        {
            case BoosterType.Fish:
                SaveData.TrySpend(booster.Price);
                board.PlayFish(booster.transform.position);
                break;
            case BoosterType.Shuffle:
                SaveData.TrySpend(booster.Price);
                board.PlayShuffle();
                break;
            default:
                // Paid when the player picks a cell.
                SetActiveBooster(booster);
                effects.Message(PickMessageOf(booster.Type), 0.6f);
                break;
        }
    }

    private static string PickMessageOf(BoosterType type)
    {
        switch (type)
        {
            case BoosterType.FreeSwap: return "SWAP ANY TWO!";
            case BoosterType.Wand: return "PICK AN ANIMAL!";
            default: return "PICK A TILE!";
        }
    }

    private void SetActiveBooster(BoosterButton booster)
    {
        if (_activeBooster != null) _activeBooster.IsActive = false;
        if (booster != null) booster.IsActive = true;

        _activeBooster = booster;
        board.SetTargeting(booster != null ? booster.Type : (BoosterType?)null);
    }

    private void OnTargetPicked()
    {
        SaveData.TrySpend(_activeBooster.Price);
        _activeBooster.IsActive = false;
        _activeBooster = null;
    }

    private void ShowNotEnoughCoins()
    {
        Sfx.Play(SfxId.Invalid);
        effects.Message("NOT ENOUGH COINS", 0.6f);
    }

    // ---------------------------------------------------------------- Pause

    private void Pause()
    {
        if (_session == null || !pauseButton.interactable || pausePopup.IsOpen || !board.IsInputEnabled) return;

        Time.timeScale = 0;
        pausePopup.Open();
    }

    private void Resume()
    {
        Time.timeScale = 1;
        pausePopup.Close();
    }

    private void Update()
    {
        // The back button of Android is reported as Escape.
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        if (pausePopup.IsOpen) Resume();
        else Pause();
    }
}
