using System.Collections.Generic;
using System.Linq;
using AnimalMatching.Core;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the moves, the score and the objectives during a level.
public sealed class GameHud : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI levelText;
    [SerializeField] private TextMeshProUGUI movesText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private Image scoreBar;
    [SerializeField] private RectTransform[] stars; // on the score bar.
    [SerializeField] private Sprite fullStar;
    [SerializeField] private Transform objectiveContainer;
    [SerializeField] private ObjectiveView objectivePrefab;
    [SerializeField] private Sprite scoreIcon;
    [SerializeField] private Color normalMovesColor;
    [SerializeField] private Color fewMovesColor;

    private const int FewMoves = 5;

    private readonly List<ObjectiveView> _objectives = new List<ObjectiveView>();

    private LevelSession _session;
    private LevelData _level;
    private Board _board;
    private int _shownScore;
    private int _reachedStars;

    public void Setup(LevelSession session, LevelData level, int number, Board board)
    {
        _session = session;
        _level = level;
        _board = board;

        levelText.SetText("LEVEL {0}", number);

        var maximum = (float)level.starScores.Last();

        for (var i = 0; i < stars.Length; i++)
        {
            var x = level.starScores[i] / maximum;
            stars[i].anchorMin = new Vector2(x, 0.5f);
            stars[i].anchorMax = new Vector2(x, 0.5f);
            stars[i].anchoredPosition = Vector2.zero;
        }

        CreateObjectives(objectiveContainer, _objectives);
        ShowMoves();
        ShowScore(0);
    }

    // Also used by the popups, to show what has to be done.
    public void CreateObjectives(Transform container, List<ObjectiveView> result = null)
    {
        foreach (Transform child in container) Destroy(child.gameObject);

        foreach (var objective in _session.Objectives)
        {
            var view = Instantiate(objectivePrefab, container);
            view.Setup(IconOf(objective), objective.Remaining);
            result?.Add(view);
        }
    }

    private Sprite IconOf(Objective objective)
    {
        switch (objective.Type)
        {
            case ObjectiveType.Collect: return ItemDatabase.OrdinaryItems[objective.Color].sprite;
            case ObjectiveType.Grass: return _board.GrassSprite;
            case ObjectiveType.Crate: return _board.CrateSprite;
            default: return scoreIcon;
        }
    }

    public ObjectiveView ViewOf(Objective objective) =>
        _objectives[_session.Objectives.TakeWhile(other => other != objective).Count()];

    // An icon arrived at its objective.
    public void CountDown(Objective objective)
    {
        var view = ViewOf(objective);

        view.Show(Mathf.Max(objective.Remaining, view.Shown - 1));
        view.Punch();
    }

    // Makes sure that the numbers are right, in case an icon got lost.
    public void RefreshObjectives()
    {
        foreach (var objective in _session.Objectives) ViewOf(objective).Show(objective.Remaining);
    }

    public void ShowMoves()
    {
        var isFew = _session.MovesLeft <= FewMoves;

        movesText.SetText("{0}", _session.MovesLeft);
        movesText.color = isFew ? fewMovesColor : normalMovesColor;
        movesText.transform.DOKill(true);
        movesText.transform.DOPunchScale(Vector3.one * (isFew ? 0.35f : 0.18f), 0.25f, 3).SetLink(gameObject);
    }

    public void AnimateScore()
    {
        this.DOKill();
        DOTween.To(() => _shownScore, ShowScore, _session.Score, 0.4f)
               .SetEase(Ease.OutCubic).SetTarget(this).SetLink(gameObject);

        foreach (var objective in _session.Objectives.Where(objective => objective.Type == ObjectiveType.Score))
            ViewOf(objective).Show(objective.Remaining);
    }

    private void ShowScore(int score)
    {
        _shownScore = score;
        scoreText.SetText("{0}", score);
        scoreBar.fillAmount = (float)score / _level.starScores.Last();

        while (_reachedStars < stars.Length && score >= _level.starScores[_reachedStars])
        {
            var star = stars[_reachedStars];

            star.GetComponent<Image>().sprite = fullStar;
            star.DOPunchScale(Vector3.one * 0.6f, 0.4f, 4).SetLink(gameObject);
            Sfx.Play(SfxId.Star, 1 + 0.12f * _reachedStars);
            _reachedStars++;
        }
    }
}
