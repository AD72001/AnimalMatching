using System.Linq;
using TMPro;
using UnityEngine;

// Creates a button for each level.
public class MenuScreen : MonoBehaviour
{
    [SerializeField] private Transform levelContainer;
    [SerializeField] private LevelButton levelButtonPrefab;
    [SerializeField] private TextMeshProUGUI starText;
    [SerializeField] private TextMeshProUGUI streakText;

    void Start()
    {
        BGMusic.Instance.PlayMusic();

        var count = LevelCatalog.Instance.levels.Length;

        for (var i = 0; i < count; i++) Instantiate(levelButtonPrefab, levelContainer).Setup(i);

        starText.SetText("{0}/{1}", Enumerable.Range(0, count).Sum(SaveData.GetStars), count * 3);
        streakText.gameObject.SetActive(SaveData.WinStreak > 0);
        streakText.SetText("WIN STREAK x{0}", SaveData.WinStreak);
    }
}
