using DG.Tweening;
using UnityEngine;

public class StartScreen : MonoBehaviour
{
    [SerializeField] private RectTransform title;
    [SerializeField] private CanvasGroup prompt;

    void Start()
    {
        BGMusic.Instance.PlayMusic();

        title.localScale = Vector3.zero;
        title.DOScale(1, 0.6f).SetEase(Ease.OutBack).SetLink(gameObject).OnComplete(() =>
            title.DOScale(1.03f, 1.4f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject));

        prompt.DOFade(0.7f, 0.8f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo).SetLink(gameObject);
    }

    void Update()
    {
        if (!Input.anyKeyDown) return;

        enabled = false;
        Sfx.Play(SfxId.Button);
        SceneFader.Load("MenuScene");
    }
}
