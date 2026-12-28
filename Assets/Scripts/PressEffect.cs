using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Squeezes a button while it is held down, and plays the button sound.
[RequireComponent(typeof(Button))]
public sealed class PressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(() => Sfx.Play(SfxId.Button));
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_button.interactable) Scale(0.92f, 0.08f, Ease.OutQuad);
    }

    public void OnPointerUp(PointerEventData eventData) => Scale(1, 0.25f, Ease.OutBack);

    private void OnDisable()
    {
        transform.DOKill();
        transform.localScale = Vector3.one;
    }

    private void Scale(float scale, float duration, Ease ease)
    {
        transform.DOKill();
        transform.DOScale(scale, duration).SetEase(ease).SetUpdate(true).SetLink(gameObject);
    }
}
