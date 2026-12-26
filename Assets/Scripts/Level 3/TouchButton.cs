using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// On-screen Left / Right / Jump button for the ball levels.
/// Reads the fingers directly every frame instead of waiting for UI click events, so a tap is never lost,
/// several fingers work together and a thumb can slide from Left to Right without lifting.
/// </summary>
[DefaultExecutionOrder(-100)] // Before PlatformerPlayer, so input is used in the same frame
public class TouchButton : MonoBehaviour
{
    public enum ButtonType { Left, Right, Jump }
    public ButtonType buttonType;

    [Tooltip("How far outside the button a finger still counts, in canvas units")]
    public float extraReach = 45f;

    // Values that PlatformerPlayer reads
    public static float touchHorizontal = 0f;
    private static float jumpPressedAt = -10f;
    private static TouchButton heldDirection;

    private RectTransform rect;
    private Vector3 normalScale;
    private bool isHeld;

    /// <summary>True once per jump tap. A tap stays valid for a moment, so pressing slightly early still jumps.</summary>
    public static bool HasJump(float window) => Time.unscaledTime - jumpPressedAt <= window;
    public static void UseJump() => jumpPressedAt = -10f;

    private void Awake()
    {
        rect = (RectTransform)transform;
        normalScale = rect.localScale;
    }

    private void OnEnable() => ResetInput();
    private void OnDisable() => ResetInput();

    private static void ResetInput()
    {
        // Static values survive a scene reload, so clear them or the ball keeps walking after a restart
        touchHorizontal = 0f;
        heldDirection = null;
        jumpPressedAt = -10f;
    }

    private void Update()
    {
        bool wasHeld = isHeld;
        bool tapped = false;
        isHeld = false;

        if (!GameUI.PopupOpen)
        {
            if (Touchscreen.current != null)
            {
                foreach (TouchControl touch in Touchscreen.current.touches)
                {
                    bool began = touch.press.wasPressedThisFrame;
                    if (!began && !touch.press.isPressed) continue;
                    if (!IsMine(touch.position.ReadValue())) continue;
                    isHeld = true;
                    if (began) tapped = true;
                }
            }
            if (Mouse.current != null && (Mouse.current.leftButton.isPressed || Mouse.current.leftButton.wasPressedThisFrame)
                && IsMine(Mouse.current.position.ReadValue()))
            {
                isHeld = true;
                if (Mouse.current.leftButton.wasPressedThisFrame) tapped = true;
            }
        }

        if (buttonType == ButtonType.Jump)
        {
            if (tapped) jumpPressedAt = Time.unscaledTime;
        }
        else if (isHeld && (!wasHeld || heldDirection == null))
        {
            heldDirection = this; // The newest direction wins when both are held
            touchHorizontal = buttonType == ButtonType.Left ? -1f : 1f;
        }
        else if (!isHeld && heldDirection == this)
        {
            heldDirection = null;
            touchHorizontal = 0f;
        }

        rect.localScale = normalScale * (isHeld ? 0.9f : 1f);
    }

    private bool IsMine(Vector2 screenPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, null, out Vector2 local);
        Rect area = rect.rect;
        float left = extraReach, right = extraReach;
        // Left and Right sit side by side: stop at the middle of the gap between them
        if (buttonType == ButtonType.Left) right = 15f;
        if (buttonType == ButtonType.Right) left = 15f;
        return local.x >= area.xMin - left && local.x < area.xMax + right
            && local.y >= area.yMin - extraReach && local.y <= area.yMax + extraReach;
    }
}
