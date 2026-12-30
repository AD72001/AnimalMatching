using AnimalMatching.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

// Shows a piece of the board: the animal, and a mark on top if it is a power-up.
public sealed class Tile : MonoBehaviour
{
    [SerializeField] private RectTransform body; // animated on its own, so it doesn't disturb the position.
    [SerializeField] private Image icon;
    [SerializeField] private Image overlay;
    [SerializeField] private Image selection;
    [SerializeField] private CanvasGroup group;

    [Header("Marks of the power-ups")]
    [SerializeField] private Sprite rocketMark;
    [SerializeField] private Sprite bombMark;
    [SerializeField] private Sprite rainbowMark;
    [SerializeField] private Sprite fishMark;

    private RectTransform _rect;

    public RectTransform Rect => _rect != null ? _rect : _rect = (RectTransform)transform;
    public Sprite Icon => icon.sprite;

    public void Show(Piece piece, Vector2 position)
    {
        gameObject.SetActive(true);
        StopAnimations();

        Rect.anchoredPosition = position;
        group.alpha = 1;
        SetSelected(false);
        SetPiece(piece);
    }

    public void SetPiece(Piece piece)
    {
        icon.sprite = ItemDatabase.ItemOf(piece).sprite;

        overlay.transform.DOKill();
        overlay.transform.localScale = Vector3.one;
        overlay.transform.localRotation = Quaternion.identity;
        overlay.gameObject.SetActive(piece.IsSpecial);

        switch (piece.Kind)
        {
            case PieceKind.RocketH:
            case PieceKind.RocketV:
                overlay.sprite = rocketMark;
                if (piece.Kind == PieceKind.RocketV) overlay.transform.localRotation = Quaternion.Euler(0, 0, 90);
                Loop(overlay.transform.DOScale(1.12f, 0.5f).SetEase(Ease.InOutSine), LoopType.Yoyo);
                break;
            case PieceKind.Bomb:
                overlay.sprite = bombMark;
                Loop(overlay.transform.DOScale(1.08f, 0.4f).SetEase(Ease.InOutSine), LoopType.Yoyo);
                break;
            case PieceKind.Rainbow:
                overlay.sprite = rainbowMark;
                Loop(overlay.transform.DOLocalRotate(new Vector3(0, 0, -360), 4, RotateMode.FastBeyond360)
                            .SetEase(Ease.Linear), LoopType.Restart);
                break;
            case PieceKind.Fish:
                overlay.sprite = fishMark;
                overlay.transform.localRotation = Quaternion.Euler(0, 0, -5);
                Loop(overlay.transform.DOLocalRotate(new Vector3(0, 0, 5), 0.6f).SetEase(Ease.InOutSine), LoopType.Yoyo);
                break;
        }
    }

    private void Loop(Tween tween, LoopType type) => tween.SetLoops(-1, type).SetLink(gameObject);

    public void SetSelected(bool selected)
    {
        selection.enabled = selected;

        body.DOKill();
        body.localScale = Vector3.one;
        if (selected) Loop(body.DOScale(1.1f, 0.35f).SetEase(Ease.InOutSine), LoopType.Yoyo);
    }

    public void SetAlpha(float alpha) => group.alpha = alpha;

    public Tween MoveTo(Vector2 position, float duration) =>
        Rect.DOAnchorPos(position, duration).SetEase(Ease.OutQuad).SetLink(gameObject);

    // A swap that isn't allowed: moves a bit and returns.
    public Tween Bump(Vector2 offset) =>
        Rect.DOPunchAnchorPos(offset, 0.3f, 6, 0.6f).SetLink(gameObject);

    // Shows that this piece can be moved in a direction.
    public void PlayHint(Vector2 direction)
    {
        DOTween.Sequence().SetTarget(body).SetLink(gameObject)
            .Append(body.DOAnchorPos(direction * 12, 0.3f).SetEase(Ease.OutQuad))
            .Append(body.DOAnchorPos(Vector2.zero, 0.3f).SetEase(Ease.InQuad))
            .Join(body.DOPunchScale(Vector3.one * 0.1f, 0.3f, 1))
            .AppendInterval(0.25f)
            .SetLoops(-1);
    }

    public void StopHint()
    {
        body.DOKill();
        body.anchoredPosition = Vector2.zero;
        body.localScale = Vector3.one;
    }

    public void Land()
    {
        body.DOKill();
        body.localScale = new Vector3(1.12f, 0.86f, 1);
        body.DOScale(1, 0.22f).SetEase(Ease.OutBack).SetLink(gameObject);
    }

    public void Appear()
    {
        body.DOKill();
        body.localScale = Vector3.one * 0.3f;
        body.DOScale(1, 0.35f).SetEase(Ease.OutBack, 2.5f).SetLink(gameObject);
    }

    public void Punch()
    {
        body.DOKill();
        body.localScale = Vector3.one;
        body.DOPunchScale(Vector3.one * 0.3f, 0.25f, 2).SetLink(gameObject);
    }

    public Tween Disappear()
    {
        body.DOKill();

        return DOTween.Sequence().SetTarget(body).SetLink(gameObject)
            .Append(body.DOScale(1.18f, 0.06f).SetEase(Ease.OutQuad))
            .Append(body.DOScale(0, 0.12f).SetEase(Ease.InBack));
    }

    public void StopAnimations()
    {
        Rect.DOKill();
        overlay.transform.DOKill();
        StopHint();
    }
}
