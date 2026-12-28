using UnityEngine;
using UnityEngine.UI;

// Turns the music or the sound effects on and off.
[RequireComponent(typeof(Button))]
public sealed class SoundToggle : MonoBehaviour
{
    [SerializeField] private bool isMusic;
    [SerializeField] private GameObject offMark;

    private bool IsOn
    {
        get => isMusic ? SaveData.MusicOn : SaveData.SfxOn;
        set
        {
            if (isMusic) SaveData.MusicOn = value;
            else SaveData.SfxOn = value;
        }
    }

    private void Awake() => GetComponent<Button>().onClick.AddListener(Toggle);

    private void OnEnable() => offMark.SetActive(!IsOn);

    private void Toggle()
    {
        IsOn = !IsOn;
        offMark.SetActive(!IsOn);

        if (isMusic && BGMusic.Instance != null) BGMusic.Instance.ApplySettings();
    }
}
