using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Changes the scene behind a short fade. Created on first use.
public sealed class SceneFader : MonoBehaviour
{
    private const float Duration = 0.25f;

    private static SceneFader _instance;
    private Image _image;
    private bool _isLoading;

    public static void Load(string sceneName)
    {
        if (_instance == null) _instance = Create();
        if (!_instance._isLoading) _instance.StartCoroutine(_instance.LoadRoutine(sceneName));
    }

    private static SceneFader Create()
    {
        var root = new GameObject("SceneFader", typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var fader = root.AddComponent<SceneFader>();
        fader._image = root.AddComponent<Image>(); // covers the canvas and blocks input during the change.
        return fader;
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        _isLoading = true;
        _image.enabled = true;

        yield return Fade(0, 1);

        Time.timeScale = 1;
        yield return SceneManager.LoadSceneAsync(sceneName);

        yield return Fade(1, 0);

        _image.enabled = false;
        _isLoading = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        for (var t = 0f; t < 1; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f) / Duration)
        {
            SetAlpha(Mathf.Lerp(from, to, t));
            yield return null;
        }

        SetAlpha(to);
    }

    private void SetAlpha(float alpha) => _image.color = new Color(0.11f, 0.22f, 0.26f, alpha);
}
