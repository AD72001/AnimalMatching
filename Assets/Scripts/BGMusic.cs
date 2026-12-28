using UnityEngine;

public class BGMusic : MonoBehaviour
{
    public static BGMusic Instance { get; private set; }

    private AudioSource _audioSource;

    private void Awake()
    {
        // The music object survives scene changes, so only keep the first one.
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        _audioSource = GetComponent<AudioSource>();
        ApplySettings();
    }

    public void PlayMusic()
    {
        if (!_audioSource.isPlaying) _audioSource.Play();
    }

    public void StopMusic() => _audioSource.Stop();

    public void ApplySettings() => _audioSource.mute = !SaveData.MusicOn;
}
