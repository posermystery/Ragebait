using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Calls onDown the moment a finger lands on it, not when it leaves like a Button.</summary>
public class TouchPad : MonoBehaviour, IPointerDownHandler
{
    public Action onDown;
    public void OnPointerDown(PointerEventData e) => onDown?.Invoke();
}
