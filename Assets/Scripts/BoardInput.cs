using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Turns touches on the board into taps and swipes. Positions are in the local space of this object.
public sealed class BoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float SwipeDistance = 35; // the size of a cell is 100.

    public event Action<Vector2> Tapped;
    public event Action<Vector2, Vector2Int> Swiped; // the direction is in cells, y grows downwards.

    private Vector2 _start;
    private bool _isPressed;
    private int _pointerId;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_isPressed) return; // ignore the other fingers.

        _isPressed = true;
        _pointerId = eventData.pointerId;
        _start = LocalPosition(eventData);
    }

    // The swipe is done as soon as it's long enough, without waiting until the finger is lifted.
    public void OnDrag(PointerEventData eventData)
    {
        if (!_isPressed || eventData.pointerId != _pointerId) return;

        var delta = LocalPosition(eventData) - _start;
        if (delta.magnitude < SwipeDistance) return;

        _isPressed = false;

        var direction = Mathf.Abs(delta.x) > Mathf.Abs(delta.y)
            ? new Vector2Int((int)Mathf.Sign(delta.x), 0)
            : new Vector2Int(0, -(int)Mathf.Sign(delta.y));

        Swiped?.Invoke(_start, direction);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_isPressed || eventData.pointerId != _pointerId) return;

        _isPressed = false;
        Tapped?.Invoke(_start);
    }

    private void OnDisable() => _isPressed = false;

    private Vector2 LocalPosition(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, eventData.position, eventData.pressEventCamera, out var position);

        return position;
    }
}
