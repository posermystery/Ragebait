using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Small helpers for UI that is built from code: labels, buttons, popups, toasts.</summary>
public static class GameUI
{
    public static readonly Color Ink = new Color32(18, 12, 16, 255);
    public static readonly Color Cream = new Color32(250, 243, 224, 255);
    public static readonly Color Yellow = new Color32(255, 214, 20, 255);
    public static readonly Color Red = new Color32(228, 20, 32, 255);
    public static readonly Color Grey = new Color32(92, 84, 90, 255);
    public static readonly Color Night = new Color32(20, 15, 18, 255);   // Menu and transition background
    public static readonly Color Plate = new Color32(40, 32, 39, 255);   // Dark buttons and cards
    public static readonly Color Teeth = new Color32(214, 206, 190, 255);

    private static Font font;
    public static Font Font => font != null ? font : (font = Resources.Load<Font>("UI/Bungee"));

    private static Font bodyFont;
    /// <summary>Easier to read than Font. For anything longer than a line or two.</summary>
    public static Font BodyFont => bodyFont != null ? bodyFont : (bodyFont = Resources.Load<Font>("UI/Pixelify"));

    public static Texture2D Tex(string name) => Resources.Load<Texture2D>("UI/" + name);

    // ---------------------------------------------------------------- taps that belong to UI, not the level

    private static readonly List<RectTransform> tapBlockers = new List<RectTransform>();
    private static GameObject openPopup;
    private static Action openPopupBack;

    public static bool PopupOpen => openPopup != null;

    /// <summary>Taps on this rect will not reach the level underneath.</summary>
    public static void BlockTaps(RectTransform rect) => tapBlockers.Add(rect);

    public static bool IsPointerOverUI()
    {
        if (PopupOpen) return true;
        if (Pointer.current == null) return false;

        Vector2 position = Pointer.current.position.ReadValue();
        for (int i = tapBlockers.Count - 1; i >= 0; i--)
        {
            RectTransform rect = tapBlockers[i];
            if (rect == null) { tapBlockers.RemoveAt(i); continue; }
            if (rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, position)) return true;
        }
        return false;
    }

    // ---------------------------------------------------------------- building blocks

    public static Canvas NewCanvas(string name, int order)
    {
        GameObject go = new GameObject(name);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Place(GameObject go, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        if (rect == null) rect = go.AddComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static RectTransform Fill(GameObject go, Transform parent)
    {
        RectTransform rect = Place(go, parent, Vector2.zero, Vector2.zero, Vector2.zero);
        rect.anchorMax = Vector2.one;
        return rect;
    }

    public static Image Box(string name, Transform parent, Vector2 position, Vector2 size, Color color, bool raycast = false)
    {
        GameObject go = new GameObject(name);
        Image image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        Place(go, parent, new Vector2(0.5f, 0.5f), position, size);
        return image;
    }

    public static RawImage Picture(string texture, Transform parent, Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(texture);
        RawImage image = go.AddComponent<RawImage>();
        image.texture = Tex(texture);
        image.raycastTarget = false;
        Place(go, parent, new Vector2(0.5f, 0.5f), position, size);
        return image;
    }

    public static Text Label(string text, Transform parent, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        GameObject go = new GameObject("Label");
        Text label = go.AddComponent<Text>();
        label.font = Font;
        label.text = text;
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        // Shrink long text instead of cutting it off
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 18;
        label.resizeTextMaxSize = fontSize;
        Place(go, parent, new Vector2(0.5f, 0.5f), position, size);
        return label;
    }

    /// <summary>Flat sticker style button: dark edge, solid drop shadow, squashes when pressed.</summary>
    public static Button StickerButton(string text, Transform parent, Vector2 position, Vector2 size, Color face, Color ink, Action onClick, string icon = null, Color? edgeColor = null)
    {
        Image edge = Box("Button", parent, position, size, edgeColor ?? Ink, true);
        Shadow shadow = edge.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
        shadow.effectDistance = new Vector2(0f, -12f);
        Box("Face", edge.transform, Vector2.zero, size - new Vector2(14f, 14f), face);

        float textWidth = size.x - 50f, textX = 0f;
        if (icon != null)
        {
            float iconSize = size.y - 44f;
            Picture(icon, edge.transform, new Vector2(-size.x * 0.5f + iconSize * 0.5f + 30f, 0f), Vector2.one * iconSize);
            textWidth -= iconSize + 20f;
            textX = iconSize * 0.5f + 10f;
        }
        if (!string.IsNullOrEmpty(text)) Label(text, edge.transform, new Vector2(textX, 0f), new Vector2(textWidth, size.y - 30f), 46, ink);

        Button button = edge.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.gameObject.AddComponent<PressSquash>();
        button.onClick.AddListener(() => { Sfx.Play("click"); onClick?.Invoke(); });
        return button;
    }

    /// <summary>Square pixel button with only an icon, placed from the top right corner. Its taps never reach the level.</summary>
    public static Button IconButton(string name, string icon, Transform canvas, Vector2 fromTopRight, Action onClick)
    {
        RawImage plate = Picture("plate", canvas, Vector2.zero, new Vector2(120f, 120f));
        plate.name = name;
        plate.raycastTarget = true;
        plate.color = new Color(1f, 1f, 1f, 0.92f);
        RectTransform rect = plate.rectTransform;
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.anchoredPosition = fromTopRight;
        Picture(icon, rect, new Vector2(0f, 5f), icon == "home" ? new Vector2(120f, 120f) : new Vector2(84f, 84f)).name = "Icon";

        Button button = plate.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.gameObject.AddComponent<PressSquash>();
        button.onClick.AddListener(() => { Sfx.Play("click"); onClick(); });
        BlockTaps(rect);
        return button;
    }

    /// <summary>One row of pixel teeth. side 1 points down, -1 points up.</summary>
    public static RawImage TeethRow(Transform parent, float side, int count, float toothWidth, float toothHeight)
    {
        RawImage teeth = Picture("tooth", parent, Vector2.zero, new Vector2(toothWidth * count, toothHeight));
        teeth.color = Teeth;
        teeth.uvRect = new Rect(side > 0f ? 0f : 0.5f, 0f, count, 1f); // Half a tooth apart, so two rows interlock
        teeth.rectTransform.localScale = new Vector3(1f, side, 1f);
        return teeth;
    }

    // ---------------------------------------------------------------- popups

    /// <summary>
    /// Opens a card in the middle of the screen and freezes the level. Returns the card to fill with content.
    /// onBack runs when the player presses the phone's back button.
    /// </summary>
    public static RectTransform OpenPopup(Vector2 size, Action onBack)
    {
        ClosePopup();
        Canvas canvas = NewCanvas("Popup", 15000);
        if ((float)Screen.width / Screen.height > 1080f / 1920f) canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f; // Tablets: keep tall cards on the screen
        UnityEngine.Object.DontDestroyOnLoad(canvas.gameObject);
        openPopup = canvas.gameObject;
        openPopupBack = onBack;
        Time.timeScale = 0f;

        GameObject dim = new GameObject("Dim");
        Image dimImage = dim.AddComponent<Image>(); // Also catches taps, so nothing below receives them
        dimImage.color = new Color(0f, 0f, 0f, 0.78f);
        Fill(dim, canvas.transform);

        Image edge = Box("Card", canvas.transform, Vector2.zero, size, Ink);
        Box("Rim", edge.transform, Vector2.zero, size - new Vector2(16f, 16f), Yellow);
        Box("Paper", edge.transform, Vector2.zero, size - new Vector2(40f, 40f), Cream);
        GameSystems.Run(PopIn(edge.rectTransform));
        return edge.rectTransform;
    }

    public static void ClosePopup()
    {
        if (openPopup == null) return;
        openPopup.SetActive(false);
        UnityEngine.Object.Destroy(openPopup);
        openPopup = null;
        openPopupBack = null;
        Time.timeScale = 1f;
    }

    public static void PopupBack()
    {
        Action back = openPopupBack;
        if (back != null) back(); else ClosePopup();
    }

    public static IEnumerator PopIn(RectTransform rect)
    {
        for (float t = 0f; t < 1f; t += FrameTime / 0.22f)
        {
            if (rect == null) yield break;
            rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, OutBack(t));
            yield return null;
        }
        if (rect != null) rect.localScale = Vector3.one;
    }

    private static GameObject toast;

    public static void Toast(string message, float seconds = 2f)
    {
        if (toast != null) UnityEngine.Object.Destroy(toast);
        Canvas canvas = NewCanvas("Toast", 11000);
        UnityEngine.Object.DontDestroyOnLoad(canvas.gameObject);
        toast = canvas.gameObject;
        Image box = Box("Box", canvas.transform, Vector2.zero, new Vector2(900f, 130f), Ink);
        box.rectTransform.anchorMin = box.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        box.rectTransform.anchoredPosition = new Vector2(0f, 420f);
        Label(message, box.transform, Vector2.zero, new Vector2(840f, 100f), 38, Yellow);
        GameSystems.Run(DestroyLater(toast, seconds));
    }

    private static IEnumerator DestroyLater(GameObject go, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (go != null) UnityEngine.Object.Destroy(go);
    }

    // ---------------------------------------------------------------- motion

    /// <summary>Real frame time, capped so a loading hitch cannot skip an animation.</summary>
    public static float FrameTime => Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);

    public static float OutBack(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.70158f * t * t * t + 1.70158f * t * t;
    }
}

/// <summary>Button squashes while a finger is on it.</summary>
public class PressSquash : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IPointerUpHandler
{
    private float target = 1f;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) => target = 0.9f;
    public void OnPointerUp(UnityEngine.EventSystems.PointerEventData e) => target = 1f;
    private void Update() => transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 2.5f);
}
