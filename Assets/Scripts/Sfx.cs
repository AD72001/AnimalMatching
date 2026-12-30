using System;
using UnityEngine;

public enum SfxId { Button, Swap, Invalid, Match, Create, Rocket, Bomb, Rainbow, Crate, Land, Shuffle, Star, Victory, GameOver, Fish, Hammer }

// Plays sound effects. Lives in Resources/Sfx and is created on first use, so it survives scene changes.
public sealed class Sfx : MonoBehaviour
{
    [Serializable]
    private struct Entry
    {
        public SfxId id;
        public AudioClip clip;
        [Range(0, 1)] public float volume;
    }

    [SerializeField] private Entry[] entries;

    private const int SourceCount = 8;

    private static Sfx _instance;
    private AudioSource[] _sources;
    private int _next;

    // A higher pitch makes long cascades sound more and more exciting.
    public static void Play(SfxId id, float pitch = 1)
    {
        if (!SaveData.SfxOn) return;

        if (_instance == null)
        {
            _instance = Instantiate(Resources.Load<Sfx>("Sfx"));
            DontDestroyOnLoad(_instance.gameObject);
        }

        _instance.PlayClip(id, pitch);
    }

    private void Awake()
    {
        _sources = new AudioSource[SourceCount];

        for (var i = 0; i < SourceCount; i++)
        {
            _sources[i] = gameObject.AddComponent<AudioSource>();
            _sources[i].playOnAwake = false;
        }
    }

    private void PlayClip(SfxId id, float pitch)
    {
        var entry = Array.Find(entries, e => e.id == id);
        if (entry.clip == null) return;

        // Each sound needs its own source, because the pitch belongs to the source.
        var source = _sources[_next];
        _next = (_next + 1) % SourceCount;

        source.pitch = pitch;
        source.volume = entry.volume;
        source.clip = entry.clip;
        source.Play();
    }
}
