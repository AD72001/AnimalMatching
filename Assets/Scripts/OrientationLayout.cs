using System;
using UnityEngine;
using UnityEngine.UI;

// Moves UI elements to a different place in portrait and in landscape, and keeps them out of the notch.
// Use the context menu to store the current positions after changing them in the editor.
[RequireComponent(typeof(CanvasScaler))]
public sealed class OrientationLayout : MonoBehaviour
{
    [Serializable]
    public struct Placement
    {
        public Vector2 anchorMin, anchorMax, pivot, position, size;

        public static Placement Of(RectTransform rect) => new Placement
        {
            anchorMin = rect.anchorMin,
            anchorMax = rect.anchorMax,
            pivot = rect.pivot,
            position = rect.anchoredPosition,
            size = rect.sizeDelta
        };

        public void ApplyTo(RectTransform rect)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }

    [Serializable]
    public struct Element
    {
        public RectTransform rect;
        public Placement landscape;
        public Placement portrait;
    }

    [SerializeField] private Vector2 landscapeResolution = new Vector2(1280, 720);
    [SerializeField] private RectTransform safeArea;
    [SerializeField] private Element[] elements = new Element[0];

    private Vector2Int _screenSize;
    private Rect _safeArea;

    public bool IsPortrait { get; private set; }
    public event Action Changed;

    private void Awake() => Refresh();

    private void Update()
    {
        if (_screenSize.x != Screen.width || _screenSize.y != Screen.height || _safeArea != Screen.safeArea) Refresh();
    }

    private void Refresh()
    {
        _screenSize = new Vector2Int(Screen.width, Screen.height);
        _safeArea = Screen.safeArea;

        if (safeArea != null && Screen.width > 0 && Screen.height > 0)
        {
            safeArea.anchorMin = new Vector2(_safeArea.xMin / Screen.width, _safeArea.yMin / Screen.height);
            safeArea.anchorMax = new Vector2(_safeArea.xMax / Screen.width, _safeArea.yMax / Screen.height);
        }

        Apply(Screen.height > Screen.width);
    }

    private void Apply(bool portrait)
    {
        IsPortrait = portrait;

        GetComponent<CanvasScaler>().referenceResolution = portrait
            ? new Vector2(landscapeResolution.y, landscapeResolution.x)
            : landscapeResolution;

        foreach (var element in elements)
        {
            (portrait ? element.portrait : element.landscape).ApplyTo(element.rect);
        }

        Changed?.Invoke();
    }

#if UNITY_EDITOR
    [ContextMenu("Show Landscape")] private void ShowLandscape() => Apply(false);
    [ContextMenu("Show Portrait")] private void ShowPortrait() => Apply(true);
    [ContextMenu("Store As Landscape")] private void StoreLandscape() => Store(false);
    [ContextMenu("Store As Portrait")] private void StorePortrait() => Store(true);

    private void Store(bool portrait)
    {
        UnityEditor.Undo.RecordObject(this, "Store Layout");

        for (var i = 0; i < elements.Length; i++)
        {
            if (portrait) elements[i].portrait = Placement.Of(elements[i].rect);
            else elements[i].landscape = Placement.Of(elements[i].rect);
        }

        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
