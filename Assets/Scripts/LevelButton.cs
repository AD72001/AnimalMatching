using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A level in the menu: the number and the stars, or a lock.
[RequireComponent(typeof(Button))]
public sealed class LevelButton : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private TextMeshProUGUI number;
    [SerializeField] private GameObject lockIcon;
    [SerializeField] private GameObject starContainer;
    [SerializeField] private Image[] stars;
    [SerializeField] private Sprite fullStar;
    [SerializeField] private Color finishedColor;
    [SerializeField] private Color currentColor;
    [SerializeField] private Color lockedColor;

    public void Setup(int index)
    {
        var isUnlocked = SaveData.IsUnlocked(index);
        var starCount = SaveData.GetStars(index);
        var isCurrent = isUnlocked && starCount == 0;
        var button = GetComponent<Button>();

        number.SetText("{0}", index + 1);
        number.gameObject.SetActive(isUnlocked);
        lockIcon.SetActive(!isUnlocked);
        starContainer.SetActive(isUnlocked);
        for (var i = 0; i < starCount; i++) stars[i].sprite = fullStar;

        background.color = isCurrent ? currentColor : isUnlocked ? finishedColor : lockedColor;
        button.interactable = isUnlocked;
        button.onClick.AddListener(() => Play(index));

        // Shows which level comes next.
        if (isCurrent) background.transform.DOScale(1.06f, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    private static void Play(int index)
    {
        LevelCatalog.SelectedIndex = index;
        SceneFader.Load("GameScene");
    }
}
