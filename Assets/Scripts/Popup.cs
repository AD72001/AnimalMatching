using DG.Tweening;
using UnityEngine;

// A window over a dark background, that is inactive while it is closed.
[RequireComponent(typeof(CanvasGroup))]
public class Popup : MonoBehaviour
{
    [SerializeField] private RectTransform window;

    private CanvasGroup _group;

    public bool IsOpen => gameObject.activeSelf;

    public void Open()
    {
        if (_group == null) _group = GetComponent<CanvasGroup>();

        gameObject.SetActive(true);
        KillTweens();

        _group.alpha = 0;
        _group.interactable = true;
        _group.DOFade(1, 0.2f).SetUpdate(true).SetLink(gameObject);

        window.localScale = Vector3.one * 0.6f;
        window.DOScale(1, 0.35f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }

    public void Close()
    {
        if (!IsOpen) return;

        KillTweens();

        _group.interactable = false;
        window.DOScale(0.8f, 0.15f).SetEase(Ease.InQuad).SetUpdate(true).SetLink(gameObject);
        _group.DOFade(0, 0.15f).SetUpdate(true).SetLink(gameObject).OnComplete(() => gameObject.SetActive(false));
    }

    private void KillTweens()
    {
        _group.DOKill();
        window.DOKill();
    }
}
