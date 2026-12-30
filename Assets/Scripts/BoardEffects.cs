using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Short effects on top of the board. All positions are world positions.
public sealed class BoardEffects : MonoBehaviour
{
    [SerializeField] private RectTransform layer;
    [SerializeField] private UiParticles shards;
    [SerializeField] private UiParticles sparkles;
    [SerializeField] private TextMeshProUGUI scorePrefab;
    [SerializeField] private TextMeshProUGUI message;

    [Header("Sprites")]
    [SerializeField] private Sprite beam;
    [SerializeField] private Sprite ring;
    [SerializeField] private Sprite glow;
    [SerializeField] private Sprite line;
    [SerializeField] private Sprite hammer;
    [SerializeField] private Sprite wand;
    [SerializeField] private Sprite fish; // looks to the right.

    private static readonly Color Water = new Color(0.45f, 0.85f, 1f);
    private static readonly Color Gold = new Color(1f, 0.79f, 0f);

    private static readonly Color[] Rainbow =
    {
        new Color(1f, 0.35f, 0.37f), new Color(1f, 0.62f, 0.11f), new Color(1f, 0.79f, 0f),
        new Color(0.48f, 0.84f, 0.18f), new Color(0.25f, 0.66f, 0.96f), new Color(0.65f, 0.42f, 1f)
    };

    private readonly Stack<Image> _images = new Stack<Image>();
    private readonly Stack<TextMeshProUGUI> _scores = new Stack<TextMeshProUGUI>();

    // Size of a board cell in the local space of the effects.
    public float CellSize { get; set; } = 80;

    private Vector2 Local(Vector3 worldPosition) => layer.InverseTransformPoint(worldPosition);

    private Image Take(Sprite sprite, Vector3 worldPosition, Vector2 size, Color color)
    {
        Image image;

        if (_images.Count > 0)
        {
            image = _images.Pop();
            image.gameObject.SetActive(true);
            image.transform.SetAsLastSibling();
        }
        else
        {
            image = new GameObject("Effect", typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(layer, false);
            image.raycastTarget = false;
        }

        var rect = image.rectTransform;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Local(worldPosition);
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        image.sprite = sprite;
        image.color = color;
        return image;
    }

    private void Release(Image image)
    {
        image.gameObject.SetActive(false);
        _images.Push(image);
    }

    // A tween that gives the image back when it ends.
    private Sequence Animate(Image image) =>
        DOTween.Sequence().SetLink(image.gameObject).OnComplete(() => Release(image));

    public void Burst(Vector3 worldPosition, Color color, int count = 9) =>
        shards.Emit(Local(worldPosition), color, count, CellSize * 6, CellSize * 0.32f);

    public void Splash(Vector3 worldPosition) => Burst(worldPosition, Water, 10);

    public void Sparkle(Vector3 worldPosition, int count = 8) =>
        sparkles.Emit(Local(worldPosition), Gold, count, CellSize * 5, CellSize * 0.4f);

    public void Confetti(Vector3 worldPosition, int count)
    {
        foreach (var color in Rainbow)
            shards.Emit(Local(worldPosition), color, count / Rainbow.Length, CellSize * 14, CellSize * 0.35f);
    }

    // Two rockets that fly away from each other.
    public void Rocket(Vector3 worldPosition, bool isHorizontal, float distanceInCells)
    {
        for (var side = -1; side <= 1; side += 2)
        {
            var direction = isHorizontal ? new Vector2(side, 0) : new Vector2(0, side);
            var image = Take(beam, worldPosition, new Vector2(2.6f, 1f) * CellSize, new Color(1f, 0.95f, 0.7f));
            var rect = image.rectTransform;
            var duration = 0.035f * distanceInCells;

            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

            Animate(image)
                .Append(rect.DOAnchorPos(rect.anchoredPosition + direction * (distanceInCells * CellSize), duration).SetEase(Ease.InSine))
                .Insert(duration * 0.7f, image.DOFade(0, duration * 0.3f));
        }

        Flash(worldPosition, 2, Color.white);
    }

    public void Explosion(Vector3 worldPosition, float radiusInCells)
    {
        var size = (radiusInCells * 2 + 1.6f) * CellSize;
        var image = Take(ring, worldPosition, Vector2.one * size, new Color(1f, 0.85f, 0.4f));

        image.rectTransform.localScale = Vector3.one * 0.2f;
        Animate(image)
            .Append(image.rectTransform.DOScale(1, 0.35f).SetEase(Ease.OutCubic))
            .Join(image.DOFade(0, 0.35f).SetEase(Ease.InQuad));

        Flash(worldPosition, radiusInCells * 2 + 2, new Color(1f, 0.7f, 0.25f));
        Burst(worldPosition, new Color(1f, 0.6f, 0.15f), 16);
    }

    public void Flash(Vector3 worldPosition, float sizeInCells, Color color)
    {
        var image = Take(glow, worldPosition, Vector2.one * (sizeInCells * CellSize), color);

        image.rectTransform.localScale = Vector3.one * 0.5f;
        Animate(image)
            .Append(image.rectTransform.DOScale(1.1f, 0.3f).SetEase(Ease.OutCubic))
            .Join(image.DOFade(0, 0.3f).SetEase(Ease.InQuad));
    }

    // A ray from the rainbow piece to one of its targets.
    public void Bolt(Vector3 from, Vector3 to, int index)
    {
        var color = Rainbow[index % Rainbow.Length];
        var delta = Local(to) - Local(from);
        var image = Take(line, from, new Vector2(delta.magnitude, CellSize * 0.14f), color);
        var rect = image.rectTransform;

        rect.pivot = new Vector2(0, 0.5f);
        rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        rect.localScale = new Vector3(0, 1, 1);

        Animate(image)
            .Append(rect.DOScaleX(1, 0.14f).SetEase(Ease.OutQuad))
            .AppendInterval(0.12f)
            .Append(image.DOFade(0, 0.14f))
            .Join(rect.DOScaleY(0.2f, 0.14f));

        DOVirtual.DelayedCall(0.14f, () => Flash(to, 1.8f, color)).SetLink(gameObject);
    }

    public Tween Hammer(Vector3 worldPosition) => Swing(hammer, worldPosition);
    public Tween Wand(Vector3 worldPosition) => Swing(wand, worldPosition);

    // Ends when the tool hits the cell.
    private Tween Swing(Sprite tool, Vector3 worldPosition)
    {
        var image = Take(tool, worldPosition, Vector2.one * (CellSize * 1.5f), Color.white);
        var rect = image.rectTransform;

        rect.anchoredPosition += new Vector2(0.55f, 0.5f) * CellSize;
        rect.localRotation = Quaternion.Euler(0, 0, -20);

        var swing = DOTween.Sequence().SetLink(gameObject)
            .Append(rect.DOLocalRotate(new Vector3(0, 0, -50), 0.18f).SetEase(Ease.OutQuad))
            .Append(rect.DOLocalRotate(new Vector3(0, 0, 45), 0.1f).SetEase(Ease.InQuad));

        Animate(image).AppendInterval(0.3f).Append(image.DOFade(0, 0.15f));
        return swing;
    }

    // A fish that swims in a curve and disappears at its target.
    public Tween Fish(Vector3 from, Vector3 to, float duration, float delay)
    {
        var image = Take(fish, from, Vector2.one * (CellSize * 1.1f), Color.white);
        var rect = image.rectTransform;
        var start = rect.anchoredPosition;
        var end = Local(to);
        var side = Vector2.Perpendicular(end - start).normalized * (UnityEngine.Random.Range(0.8f, 1.8f) * CellSize);

        if (UnityEngine.Random.value < 0.5f) side = -side;

        Vector2 PositionAt(float t) =>
            Vector2.Lerp(start, end, t) + side * (Mathf.Sin(t * Mathf.PI) + 0.15f * Mathf.Sin(t * Mathf.PI * 6) * (1 - t));

        void Swim(float t)
        {
            var direction = PositionAt(t + 0.02f) - PositionAt(t);

            rect.anchoredPosition = PositionAt(t);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            rect.localScale = new Vector3(1, direction.x < 0 ? -1 : 1, 1); // never upside down.
        }

        image.enabled = false;

        return Animate(image)
            .AppendInterval(delay)
            .AppendCallback(() => image.enabled = true)
            .Append(DOVirtual.Float(0, 1, duration, Swim).SetEase(Ease.InOutSine))
            .AppendCallback(() => Splash(to));
    }

    // An icon that flies to the objective it counts for.
    public void Fly(Sprite sprite, Vector3 from, RectTransform target, float delay, Action onArrive)
    {
        var image = Take(sprite, from, Vector2.one * (CellSize * 0.8f), Color.white);
        var rect = image.rectTransform;
        var start = rect.anchoredPosition;
        var side = Vector2.Perpendicular(Local(target.position) - start).normalized
                   * (UnityEngine.Random.Range(0.8f, 2f) * CellSize);

        image.preserveAspect = true;
        image.enabled = false;

        Animate(image)
            .AppendInterval(delay)
            .AppendCallback(() => image.enabled = true)
            .Append(DOVirtual.Float(0, 1, 0.55f, t =>
            {
                // The target can move when the screen is rotated, so look it up again.
                var end = Local(target.position);
                rect.anchoredPosition = Vector2.Lerp(start, end, t) + side * (Mathf.Sin(t * Mathf.PI) * 0.8f);
            }).SetEase(Ease.InQuad))
            .Join(rect.DOScale(0.6f, 0.55f).SetEase(Ease.InQuad))
            .OnComplete(() =>
            {
                image.preserveAspect = false;
                Release(image);
                onArrive();
            });
    }

    public void Score(Vector3 worldPosition, int score, int cascade)
    {
        var text = _scores.Count > 0 ? _scores.Pop() : Instantiate(scorePrefab, layer);
        var rect = text.rectTransform;

        text.gameObject.SetActive(true);
        text.transform.SetAsLastSibling();
        text.SetText("{0}", score);
        text.alpha = 1;
        text.fontSize = Mathf.Min(CellSize * (0.5f + 0.08f * cascade), CellSize * 0.95f);
        rect.anchoredPosition = Local(worldPosition);
        rect.localScale = Vector3.zero;

        DOTween.Sequence().SetLink(text.gameObject)
            .Append(rect.DOScale(1, 0.2f).SetEase(Ease.OutBack))
            .Join(rect.DOAnchorPosY(rect.anchoredPosition.y + CellSize * 0.8f, 0.8f).SetEase(Ease.OutQuad))
            .Insert(0.5f, text.DOFade(0, 0.3f))
            .OnComplete(() =>
            {
                text.gameObject.SetActive(false);
                _scores.Push(text);
            });
    }

    // A big text over the board: praise, or something that happens to the board.
    public void Message(string text, float hold = 0.5f)
    {
        var rect = message.rectTransform;

        rect.DOKill();
        message.gameObject.SetActive(true);
        message.transform.SetAsLastSibling();
        message.text = text;
        message.alpha = 1;
        rect.localScale = Vector3.zero;

        DOTween.Sequence().SetTarget(rect).SetLink(gameObject)
            .Append(rect.DOScale(1, 0.3f).SetEase(Ease.OutBack))
            .AppendInterval(hold)
            .Append(rect.DOScale(1.3f, 0.2f))
            .Join(message.DOFade(0, 0.2f))
            .OnComplete(() => message.gameObject.SetActive(false));
    }
}
