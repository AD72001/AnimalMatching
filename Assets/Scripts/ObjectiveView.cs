using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// An icon with the amount that is left of an objective.
public sealed class ObjectiveView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TextMeshProUGUI amount;
    [SerializeField] private GameObject doneMark;

    public RectTransform IconRect => icon.rectTransform;
    public Sprite Icon => icon.sprite;
    public int Shown { get; private set; }

    public void Setup(Sprite sprite, int remaining)
    {
        icon.sprite = sprite;
        Show(remaining);
    }

    public void Show(int remaining)
    {
        Shown = remaining;
        amount.SetText("{0}", remaining);
        amount.gameObject.SetActive(remaining > 0);
        doneMark.SetActive(remaining == 0);
    }

    public void Punch()
    {
        icon.transform.DOKill(true);
        icon.transform.DOPunchScale(Vector3.one * 0.25f, 0.2f, 3).SetLink(gameObject);
    }
}
