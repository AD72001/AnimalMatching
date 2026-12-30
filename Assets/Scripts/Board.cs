// Shows the board and plays the moves of the player.

// The rules (matches, power-ups, falling) are in BoardModel. This class asks it what happens and animates the result.
// A move is a chain of steps: clear the matches -> let the pieces fall -> look for new matches, until nothing is left.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AnimalMatching.Core;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public sealed class Board : MonoBehaviour
{
    private const float CellSize = 100; // in the space of the content, which is scaled to fit the screen.
    private const float FrameWidth = 14;
    private const float SwapDuration = 0.18f;
    private const float HintDelay = 5;
    private const int FishCount = 3;
    private const float FishDuration = 0.75f;
    private const float FishInterval = 0.12f;

    private static readonly string[] Praises = { "GOOD!", "GREAT!", "AMAZING!", "UNBELIEVABLE!" };

    [SerializeField] private Tile tilePrefab;
    [SerializeField] private BoardEffects effects;

    [Header("Layers, from back to front")]
    [SerializeField] private RectTransform content;
    [SerializeField] private BoardInput input;
    [SerializeField] private RectTransform frameLayer;
    [SerializeField] private RectTransform cellLayer;
    [SerializeField] private RectTransform pieceLayer;

    [Header("Cells")]
    [SerializeField] private Sprite cellSprite;
    [SerializeField] private Color frameColor;
    [SerializeField] private Color lightCellColor;
    [SerializeField] private Color darkCellColor;
    [SerializeField] private Sprite[] grassSprites; // one per layer left.
    [SerializeField] private Sprite[] crateSprites; // one per hit left.
    [SerializeField] private Color crateTint;
    [SerializeField] private Color grassTint;

    private readonly Dictionary<Piece, Tile> _views = new Dictionary<Piece, Tile>();
    private readonly Stack<Tile> _unusedViews = new Stack<Tile>();
    private readonly Dictionary<Vector2Int, Image> _grass = new Dictionary<Vector2Int, Image>();
    private readonly Dictionary<Vector2Int, Image> _crates = new Dictionary<Vector2Int, Image>();

    private LevelSession _session;
    private Vector2Int? _selected;
    private Move? _hint;
    private float _idleTime;
    private bool _isBusy; // true while an action (swap, clear, shuffle) is being performed.

    public event Action MoveUsed;
    public event Action<ClearStep> StepResolved;
    public event Action Settled; // everything has stopped after an action.
    public event Action TargetPicked; // the booster that needed a target was used.

    // The player can only play while this is on.
    public bool IsInputEnabled { get; set; }

    // The booster that waits until the player picks a cell, or two neighbors for the free swap.
    private BoosterType? _targeting;

    public bool IsReady => IsInputEnabled && !_isBusy;

    public Sprite GrassSprite => grassSprites[0];
    public Sprite CrateSprite => crateSprites[0];

    private BoardModel Model => _session.Board;

    private void Awake()
    {
        DOTween.SetTweensCapacity(800, 200); // a large board animates a lot at once.

        input.Tapped += OnTapped;
        input.Swiped += OnSwiped;
    }

    // ---------------------------------------------------------------- Setup

    public void Setup(LevelSession session)
    {
        _session = session;
        content.sizeDelta = new Vector2(Model.Width, Model.Height) * CellSize;

        foreach (var p in Model.Positions())
        {
            var cell = Model[p];
            if (cell.IsHole) continue;

            // The frames of neighboring cells overlap, together they are the outline of the board.
            CreateImage("Frame", frameLayer, p, cellSprite, frameColor, CellSize + FrameWidth * 2);
            CreateImage("Cell", cellLayer, p, cellSprite, (p.x + p.y) % 2 == 0 ? lightCellColor : darkCellColor, CellSize);

            if (cell.Grass > 0) _grass[p] = CreateImage("Grass", cellLayer, p, grassSprites[cell.Grass - 1], Color.white, 98);
            if (cell.Crate > 0) _crates[p] = CreateImage("Crate", cellLayer, p, crateSprites[cell.Crate - 1], Color.white, 98);

            if (cell.Piece != null) CreateView(cell.Piece, PositionOf(p));
        }

        Fit();
    }

    // The pieces drop in from the top, one row after another.
    public IEnumerator PlayIntro()
    {
        var delays = 0f;

        foreach (var p in Model.Positions().Where(p => Model[p].Piece != null))
        {
            var view = _views[Model[p].Piece];
            var delay = (Model.Height - 1 - p.y) * 0.05f + p.x * 0.015f;

            view.SetAlpha(0);
            view.Rect.anchoredPosition = PositionOf(p) + Vector2.up * 350;
            DOTween.Sequence().SetLink(view.gameObject).SetTarget(view.Rect)
                .AppendInterval(delay)
                .Append(view.MoveTo(PositionOf(p), 0.32f).SetEase(Ease.InQuad))
                .Join(DOVirtual.Float(0, 1, 0.15f, view.SetAlpha))
                .AppendCallback(view.Land);

            delays = Mathf.Max(delays, delay);
        }

        yield return new WaitForSeconds(delays + 0.45f);
    }

    private Image CreateImage(string objectName, Transform parent, Vector2Int p, Sprite sprite, Color color, float size)
    {
        var image = new GameObject(objectName, typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.rectTransform.sizeDelta = Vector2.one * size;
        image.rectTransform.anchoredPosition = PositionOf(p);
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private Tile CreateView(Piece piece, Vector2 position)
    {
        var view = _unusedViews.Count > 0 ? _unusedViews.Pop() : Instantiate(tilePrefab, pieceLayer);
        view.Show(piece, position);
        _views[piece] = view;
        return view;
    }

    private void ReleaseView(Tile view)
    {
        view.StopAnimations();
        view.gameObject.SetActive(false);
        _unusedViews.Push(view);
    }

    private Vector2 PositionOf(Vector2 p) =>
        new Vector2(p.x - (Model.Width - 1) / 2f, (Model.Height - 1) / 2f - p.y) * CellSize;

    private Vector2Int CellAt(Vector2 position) => new Vector2Int(
        Mathf.FloorToInt(position.x / CellSize + Model.Width / 2f),
        Mathf.FloorToInt(Model.Height / 2f - position.y / CellSize));

    public Vector3 WorldPositionOf(Vector2 p) => content.TransformPoint(PositionOf(p));

    // Scales the board to the largest size that fits in its area.
    private void Fit()
    {
        if (_session == null) return;

        var area = ((RectTransform)transform).rect.size;
        var size = content.sizeDelta + Vector2.one * (FrameWidth * 2);
        var scale = Mathf.Min(area.x / size.x, area.y / size.y, 1.1f);

        if (scale <= 0) return;

        content.localScale = Vector3.one * scale;
        effects.CellSize = CellSize * scale;
    }

    private void OnRectTransformDimensionsChange() => Fit();

    // ---------------------------------------------------------------- Input

    private void OnTapped(Vector2 position)
    {
        StopHint();
        if (!IsReady) return;

        var p = CellAt(position);
        if (!Model.Contains(p)) return;

        if (_targeting == BoosterType.Hammer)
        {
            if (Model[p].Piece != null || Model[p].Crate > 0) UseOnTarget(SmashRoutine(p));
        }
        else if (_targeting == BoosterType.Wand)
        {
            if (Model.CanEnchant(p)) UseOnTarget(EnchantRoutine(p));
        }
        else if (Model[p].Piece == null)
        {
            Select(null);
        }
        else if (_selected == p)
        {
            // Tapping a power-up twice detonates it.
            Select(null);
            if (Model[p].Piece.IsSpecial && !_targeting.HasValue) StartCoroutine(DetonateRoutine(p));
        }
        else if (_selected.HasValue && Model.CanSwap(_selected.Value, p))
        {
            var from = _selected.Value;
            Select(null);
            StartSwap(from, p);
        }
        else
        {
            Select(p);
        }
    }

    private void OnSwiped(Vector2 position, Vector2Int direction)
    {
        StopHint();
        if (!IsReady || _targeting == BoosterType.Hammer || _targeting == BoosterType.Wand) return;

        Select(null);

        var p = CellAt(position);
        if (Model.CanSwap(p, p + direction)) StartSwap(p, p + direction);
    }

    private void StartSwap(Vector2Int a, Vector2Int b)
    {
        if (_targeting != BoosterType.FreeSwap) StartCoroutine(SwapRoutine(a, b));
        else if (Model.CanFreeSwap(a, b)) UseOnTarget(FreeSwapRoutine(a, b));
        else Sfx.Play(SfxId.Invalid);
    }

    private void UseOnTarget(IEnumerator routine)
    {
        _targeting = null;
        TargetPicked?.Invoke();
        StartCoroutine(routine);
    }

    private void Select(Vector2Int? p)
    {
        if (_selected.HasValue && Model[_selected.Value].Piece != null) ViewAt(_selected.Value).SetSelected(false);

        _selected = p;

        if (p.HasValue) ViewAt(p.Value).SetSelected(true);
    }

    private Tile ViewAt(Vector2Int p) => _views[Model[p].Piece];

    // The next pick of the player uses this booster. Null to play normally again.
    public void SetTargeting(BoosterType? booster)
    {
        StopHint();
        Select(null);
        _targeting = booster;
    }

    // Shows a possible move when the player doesn't do anything for some time.
    private void Update()
    {
        if (!IsReady || _targeting.HasValue || _selected.HasValue || _hint.HasValue)
        {
            _idleTime = 0;
            return;
        }

        _idleTime += Time.deltaTime;
        if (_idleTime < HintDelay) return;

        _hint = _session.FindBestMove();
        if (!_hint.HasValue) return;

        var direction = PositionOf(_hint.Value.B) - PositionOf(_hint.Value.A);

        ViewAt(_hint.Value.A).PlayHint(direction / CellSize);
        if (!_hint.Value.IsTap) ViewAt(_hint.Value.B).PlayHint(-direction / CellSize);
    }

    private void StopHint()
    {
        _idleTime = 0;
        if (!_hint.HasValue) return;

        ViewAt(_hint.Value.A).StopHint();
        ViewAt(_hint.Value.B).StopHint();
        _hint = null;
    }

    // ---------------------------------------------------------------- Actions

    private IEnumerator SwapRoutine(Vector2Int a, Vector2Int b)
    {
        _isBusy = true;

        var viewA = ViewAt(a);
        var viewB = ViewAt(b);
        var step = Model.Swap(a, b);

        if (step == null)
        {
            var offset = (PositionOf(b) - PositionOf(a)) * 0.3f;

            Sfx.Play(SfxId.Invalid);
            viewA.Bump(offset);
            yield return viewB.Bump(-offset).WaitForCompletion();

            _isBusy = false;
            yield break;
        }

        yield return AnimateSwap(viewA, viewB, a, b).WaitForCompletion();
        yield return PlayMove(step);
    }

    private Tween AnimateSwap(Tile viewA, Tile viewB, Vector2Int a, Vector2Int b)
    {
        Sfx.Play(SfxId.Swap);
        viewA.Rect.SetAsLastSibling(); // the piece that the player moves is on top.
        viewB.MoveTo(PositionOf(a), SwapDuration);
        return viewA.MoveTo(PositionOf(b), SwapDuration);
    }

    private IEnumerator DetonateRoutine(Vector2Int p)
    {
        _isBusy = true;
        yield return PlayMove(Model.Detonate(p));
    }

    private IEnumerator PlayMove(ClearStep step)
    {
        _session.UseMove();
        MoveUsed?.Invoke();

        yield return Resolve(step);
        yield return Settle();
    }

    // ---------------------------------------------------------------- Boosters, they don't cost a move

    private IEnumerator SmashRoutine(Vector2Int p)
    {
        _isBusy = true;
        yield return effects.Hammer(WorldPositionOf(p)).WaitForCompletion();
        Sfx.Play(SfxId.Hammer);
        yield return Resolve(Model.Smash(p));
        yield return Settle();
    }

    private IEnumerator EnchantRoutine(Vector2Int p)
    {
        _isBusy = true;
        yield return effects.Wand(WorldPositionOf(p)).WaitForCompletion();

        ShowConversion(Model.Enchant(p));
        effects.Flash(WorldPositionOf(p), 2.5f, Color.white);
        Sfx.Play(SfxId.Create);
        yield return new WaitForSeconds(0.3f);

        yield return Settle();
    }

    private IEnumerator FreeSwapRoutine(Vector2Int a, Vector2Int b)
    {
        _isBusy = true;

        var viewA = ViewAt(a);
        var viewB = ViewAt(b);
        var step = Model.FreeSwap(a, b);

        effects.Sparkle(WorldPositionOf(a), 5);
        effects.Sparkle(WorldPositionOf(b), 5);
        yield return AnimateSwap(viewA, viewB, a, b).WaitForCompletion();

        yield return Resolve(step);
        yield return Settle();
    }

    // The fish start at the given world position.
    public void PlayFish(Vector3 from)
    {
        SetTargeting(null);
        StartCoroutine(FishRoutine(from));
    }

    private IEnumerator FishRoutine(Vector3 from)
    {
        _isBusy = true;

        var targets = Model.FindFishTargets(FishCount);

        Sfx.Play(SfxId.Fish);
        for (var i = 0; i < targets.Count; i++) effects.Fish(from, WorldPositionOf(targets[i]), FishDuration, i * FishInterval);
        yield return new WaitForSeconds(FishDuration);

        // The cells are hit in the same rhythm as the fish arrive.
        yield return Resolve(Model.HitAll(targets, FishInterval));
        yield return Settle();
    }

    public void PlayShuffle()
    {
        SetTargeting(null);
        StartCoroutine(ShuffleBoosterRoutine());
    }

    private IEnumerator ShuffleBoosterRoutine()
    {
        _isBusy = true;
        yield return ShuffleRoutine();
        yield return Settle();
    }

    // ---------------------------------------------------------------- After an action

    private IEnumerator Settle()
    {
        // Shuffle the board when there is no possible move left.
        if (!_session.IsWon && !_session.IsLost && !Model.HasMove())
        {
            effects.Message("NO MOVES!", 0.7f);
            yield return new WaitForSeconds(0.9f);
            yield return ShuffleRoutine();
        }

        _isBusy = false;
        Settled?.Invoke();
    }

    private IEnumerator ShuffleRoutine()
    {
        Sfx.Play(SfxId.Shuffle);

        foreach (var view in _views.Values) view.MoveTo(view.Rect.anchoredPosition * 0.25f, 0.25f).SetEase(Ease.InBack);
        yield return new WaitForSeconds(0.27f);

        Model.Shuffle();

        foreach (var p in Model.Positions().Where(p => Model[p].Piece != null))
        {
            ViewAt(p).SetPiece(Model[p].Piece); // a shuffle can change the color.
            ViewAt(p).MoveTo(PositionOf(p), 0.35f).SetEase(Ease.OutBack);
        }

        yield return new WaitForSeconds(0.4f);
    }

    // The moves that are left turn into rockets, then every power-up is detonated.
    public IEnumerator PlayFinale()
    {
        _isBusy = true;

        var kinds = Enumerable.Range(0, _session.MovesLeft).Select(_ => Model.RandomRocket());
        var conversions = Model.ConvertRandom(kinds);

        foreach (var conversion in conversions)
        {
            _session.UseMove();
            MoveUsed?.Invoke();
            ShowConversion(conversion);
            yield return new WaitForSeconds(0.09f);
        }

        while (_session.MovesLeft > 0) // more moves than pieces.
        {
            _session.UseMove();
            MoveUsed?.Invoke();
        }

        yield return new WaitForSeconds(0.25f);

        for (var step = Model.DetonateAll(); step != null; step = Model.DetonateAll()) yield return Resolve(step, false);

        _isBusy = false;
    }

    // ---------------------------------------------------------------- Steps

    private IEnumerator Resolve(ClearStep step, bool praise = true)
    {
        var cascade = 0;

        while (step != null)
        {
            cascade++;

            _session.Apply(step);
            StepResolved?.Invoke(step);

            yield return PlayClear(step, cascade);
            yield return PlayFall(Model.Fall());

            step = Model.ResolveCascade();
        }

        if (praise && cascade >= 3) effects.Message(Praises[Mathf.Min(cascade - 3, Praises.Length - 1)]);
    }

    private IEnumerator PlayClear(ClearStep step, int cascade)
    {
        foreach (var blast in step.Blasts) After(blast.Delay, () => ShowBlast(blast));
        foreach (var conversion in step.Conversions) After(conversion.Delay, () => ShowConversion(conversion));
        foreach (var hit in step.Grass) After(hit.Delay, () => ShowHit(hit, _grass, grassSprites, grassTint));

        foreach (var hit in step.Crates)
        {
            After(hit.Delay, () =>
            {
                Sfx.Play(SfxId.Crate, UnityEngine.Random.Range(0.9f, 1.1f));
                ShowHit(hit, _crates, crateSprites, crateTint);
            });
        }

        foreach (var cleared in step.Cleared)
        {
            var view = _views[cleared.Piece];
            _views.Remove(cleared.Piece);

            var reward = step.Created.FindIndex(created => created.Sources.Contains(cleared.Position));

            // The pieces of a match merge into the power-up they create.
            if (reward >= 0) After(cleared.Delay, () => Merge(view, PositionOf(step.Created[reward].Position)));
            else After(cleared.Delay, () => Clear(view, cleared.Piece));
        }

        if (step.Blasts.Count == 0) Sfx.Play(SfxId.Match, 1 + 0.12f * Mathf.Min(cascade - 1, 8));

        if (step.Cleared.Count > 0)
        {
            var center = step.Cleared.Aggregate(Vector2.zero, (sum, cleared) => sum + cleared.Position) / step.Cleared.Count;
            effects.Score(WorldPositionOf(center), step.Score, cascade);
        }

        yield return new WaitForSeconds(step.Duration + 0.17f);

        foreach (var created in step.Created)
        {
            CreateView(created.Piece, PositionOf(created.Position)).Appear();
            effects.Sparkle(WorldPositionOf(created.Position));
        }

        if (step.Created.Count > 0)
        {
            Sfx.Play(SfxId.Create);
            yield return new WaitForSeconds(0.15f);
        }
    }

    private void After(float delay, TweenCallback action)
    {
        if (delay <= 0) action();
        else DOVirtual.DelayedCall(delay, action, false).SetLink(gameObject);
    }

    private void Clear(Tile view, Piece piece)
    {
        effects.Burst(view.Rect.position, ItemDatabase.ItemOf(piece).tint);
        view.Disappear().OnComplete(() => ReleaseView(view));
    }

    private void Merge(Tile view, Vector2 target) =>
        view.MoveTo(target, 0.16f).SetEase(Ease.InQuad).OnComplete(() => ReleaseView(view));

    private void ShowConversion(Conversion conversion)
    {
        // The piece may already be gone when a power-up was hit by another one.
        if (!_views.TryGetValue(conversion.Piece, out var view)) view = null;

        if (view != null)
        {
            view.SetPiece(conversion.Piece);
            view.Punch();
        }

        effects.Sparkle(WorldPositionOf(conversion.Position), 5);
        Sfx.Play(SfxId.Land, 1.4f);
    }

    private void ShowHit(LayerHit hit, Dictionary<Vector2Int, Image> images, Sprite[] sprites, Color tint)
    {
        var image = images[hit.Position];

        effects.Burst(image.transform.position, tint, 7);

        if (hit.Remaining > 0)
        {
            image.sprite = sprites[hit.Remaining - 1];
            image.transform.DOPunchScale(Vector3.one * 0.15f, 0.25f, 4).SetLink(image.gameObject);
        }
        else
        {
            images.Remove(hit.Position);
            image.DOFade(0, 0.2f).SetLink(image.gameObject).OnComplete(() => Destroy(image.gameObject));
        }
    }

    private void ShowBlast(Blast blast)
    {
        var position = WorldPositionOf(blast.Position);

        switch (blast.Shape)
        {
            case BlastShape.Row:
            case BlastShape.Column:
                var isRow = blast.Shape == BlastShape.Row;
                Sfx.Play(SfxId.Rocket, UnityEngine.Random.Range(0.95f, 1.1f));
                effects.Rocket(position, isRow, isRow ? Model.Width : Model.Height);
                Shake(6);
                break;
            case BlastShape.Area:
                Sfx.Play(SfxId.Bomb, blast.Radius > 1 ? 0.8f : 1);
                effects.Explosion(position, blast.Radius);
                Shake(10 + 6 * Mathf.Min(blast.Radius, 3));
                break;
            case BlastShape.Rainbow:
                Sfx.Play(SfxId.Rainbow);
                for (var i = 0; i < blast.Targets.Count; i++) effects.Bolt(position, WorldPositionOf(blast.Targets[i]), i);
                break;
            case BlastShape.Fish:
                Sfx.Play(SfxId.Fish, UnityEngine.Random.Range(0.95f, 1.15f));
                effects.Splash(position);
                effects.Fish(position, WorldPositionOf(blast.Targets[0]), BoardModel.FishTime, 0);
                break;
        }
    }

    private void Shake(float strength)
    {
        content.DOKill();
        content.anchoredPosition = Vector2.zero;
        content.DOShakeAnchorPos(0.3f, strength, 25).SetLink(gameObject).OnKill(() => content.anchoredPosition = Vector2.zero);
    }

    // ---------------------------------------------------------------- Falling

    // Pieces get faster while they fall. All of them use the same clock, so they never overlap.
    private static float TickAt(float time) => Mathf.Pow(time / 0.095f, 1 / 0.75f);

    private IEnumerator PlayFall(List<Fall> falls)
    {
        if (falls.Count == 0) yield break;

        var falling = new List<(Fall Fall, Tile View)>();

        foreach (var fall in falls)
        {
            var view = fall.IsNew ? CreateView(fall.Piece, PositionOf(fall.Path[0].Position)) : _views[fall.Piece];
            if (fall.IsNew) view.SetAlpha(0);
            falling.Add((fall, view));
        }

        for (var time = 0f; falling.Count > 0; time += Time.deltaTime)
        {
            var tick = TickAt(time);
            var hasLanded = false;

            for (var i = falling.Count - 1; i >= 0; i--)
            {
                var (fall, view) = falling[i];

                view.Rect.anchoredPosition = PositionOf(PositionAt(fall, tick));
                if (fall.IsNew) view.SetAlpha(Mathf.Clamp01((tick - fall.Path[0].Tick) * 1.5f));

                if (tick < fall.Path[fall.Path.Count - 1].Tick) continue;

                view.SetAlpha(1);
                view.Land();
                falling.RemoveAt(i);
                hasLanded = true;
            }

            if (hasLanded) Sfx.Play(SfxId.Land, UnityEngine.Random.Range(0.9f, 1.1f));

            yield return null;
        }

        yield return new WaitForSeconds(0.07f);
    }

    private static Vector2 PositionAt(Fall fall, float tick)
    {
        var path = fall.Path;

        for (var i = 1; i < path.Count; i++)
        {
            if (tick >= path[i].Tick) continue;

            var t = Mathf.Clamp01((tick - path[i - 1].Tick) / (path[i].Tick - path[i - 1].Tick));
            return Vector2.Lerp(path[i - 1].Position, path[i].Position, t);
        }

        return path[path.Count - 1].Position;
    }
}
