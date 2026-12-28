using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shown when a level is won: the stars, the score and the coins that were earned.
public sealed class ResultPopup : Popup
{
    [SerializeField] private RectTransform[] stars;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private TextMeshProUGUI coinText;
    [SerializeField] private Button nextButton;

    public void Show(int starCount, int score, bool isHighScore, int coins, bool hasNext, BoardEffects effects)
    {
        nextButton.gameObject.SetActive(hasNext);
        highScoreText.gameObject.SetActive(isHighScore);
        coinText.SetText("+{0}", coins);
        scoreText.SetText("0");
        foreach (var star in stars) star.localScale = Vector3.zero;

        Open();

        var sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
            .AppendInterval(0.35f)
            .Append(DOVirtual.Int(0, score, 0.8f, value => scoreText.SetText("{0}", value)).SetEase(Ease.OutCubic));

        for (var i = 0; i < starCount; i++)
        {
            var star = stars[i];
            var pitch = 1 + 0.15f * i;

            sequence.Insert(0.4f + 0.3f * i, star.DOScale(1, 0.4f).SetEase(Ease.OutBack, 3));
            sequence.InsertCallback(0.5f + 0.3f * i, () =>
            {
                Sfx.Play(SfxId.Star, pitch);
                effects.Confetti(star.position, 24);
            });
        }
    }
}
