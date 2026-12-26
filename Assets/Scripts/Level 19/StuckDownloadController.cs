using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// A download stops at 99%. Level 11 taught the player to wait; here waiting kills.
/// The bar has to be pulled to 100% with a finger. Everything visible is built here in code.
/// </summary>
public class StuckDownloadController : MonoBehaviour
{
    [Header("Game Rules")]
    public float secondsUntilStuck = 4f;
    public float secondsUntilExpired = 45f;  // Time at 99% before the download is thrown away
    public float pullDistance = 150f;        // From 99% to 100%, on a screen 1080 wide

    private static readonly string[] waitLines =
    {
        "1 second left.", "Still 1 second left.", "Any moment now.", "It said that a minute ago.", "This worked in Level 11.", "Have you tried waiting harder?", "The file is getting old."
    };
    private static readonly string[] retryLines = { "Great idea. From the beginning.", "Again? Sure. Again.", "You love this bar, don't you?" };

    private const float BarWidth = 700f;

    private RectTransform canvasRect, content, fill, grip;
    private Text percent, status, talk;
    private float value, stuckTime, talkUntil, nextLine, grabbedAt, grabbedValue;
    private int line, retries;
    private bool stuck, holding, slipped, finished;
    private float wonAt = -1f;

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Canvas canvas = GameUI.NewCanvas("Download", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        Text title = GameUI.Label("ALMOST DONE", canvasRect, Vector2.zero, new Vector2(700f, 90f), 66, GameUI.Cream);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -230f);

        content = GameUI.Place(new GameObject("Content"), canvasRect, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        content.localScale = Vector3.one * Mathf.Min(1f, canvasRect.rect.height / 1750f);

        GameUI.Label("Downloading happiness.zip", content, new Vector2(0f, 420f), new Vector2(900f, 70f), 44, GameUI.Yellow);
        percent = GameUI.Label("0%", content, new Vector2(0f, 270f), new Vector2(900f, 200f), 170, GameUI.Cream);

        GameUI.Box("BarEdge", content, new Vector2(0f, 80f), new Vector2(BarWidth + 28f, 118f), GameUI.Cream);
        GameUI.Box("BarBack", content, new Vector2(0f, 80f), new Vector2(BarWidth + 12f, 102f), GameUI.Ink);
        fill = GameUI.Box("Fill", content, new Vector2(-BarWidth * 0.5f, 80f), new Vector2(0f, 90f), GameUI.Yellow).rectTransform;
        fill.pivot = new Vector2(0f, 0.5f);
        // Three small lines at the end of the bar: the only sign that it can be pulled
        grip = GameUI.Place(new GameObject("Grip"), content, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        for (int i = 0; i < 3; i++) GameUI.Box("Line", grip, new Vector2(-20f - i * 14f, 0f), new Vector2(6f, 46f), GameUI.Ink);

        status = GameUI.Label("", content, new Vector2(0f, -30f), new Vector2(900f, 60f), 38, GameUI.Cream);
        talk = GameUI.Label("", content, new Vector2(0f, -170f), new Vector2(900f, 110f), 44, GameUI.Yellow);
        GameUI.StickerButton("RETRY", content, new Vector2(-215f, -370f), new Vector2(390f, 150f), GameUI.Yellow, GameUI.Ink, Retry);
        GameUI.StickerButton("CANCEL", content, new Vector2(215f, -370f), new Vector2(390f, 150f), GameUI.Red, GameUI.Cream, Cancel);
    }

    private bool Over => finished || (GameManager.Instance != null && GameManager.Instance.isGameOver);

    private void Update()
    {
        if (!Over && !GameUI.PopupOpen)
        {
            if (wonAt >= 0f)
            {
                if (Time.time > wonAt + 1.1f)
                {
                    finished = true;
                    if (GameManager.Instance != null) GameManager.Instance.WinLevel();
                }
            }
            else
            {
                Drag();
                if (wonAt < 0f && !holding) Download();
            }
        }
        Draw();
    }

    private void Download()
    {
        if (!stuck)
        {
            // Fast at first and slower near the end, like every real download
            value = Mathf.MoveTowards(value, 99f, Time.deltaTime * Mathf.Lerp(48f, 9f, value / 99f) * 4f / secondsUntilStuck);
            if (value < 99f) return;
            stuck = true;
            nextLine = 0f;
        }
        if (value != 99f) value = Mathf.MoveTowards(value, 99f, Time.deltaTime * 60f); // Springs back when let go

        stuckTime += Time.deltaTime;
        nextLine -= Time.deltaTime;
        if (nextLine <= 0f)
        {
            status.text = waitLines[line++ % waitLines.Length];
            nextLine = 6f;
        }
        if (stuckTime < secondsUntilExpired) return;
        finished = true;
        if (GameManager.Instance != null) GameManager.Instance.GameOver("The download expired at 99%. You just sat there and watched.");
    }

    // ---------------------------------------------------------------- the answer

    private void Drag()
    {
        bool pressed = Pointer.current != null && Pointer.current.press.isPressed;
        if (!pressed)
        {
            if (holding && value > 98.5f && value < 99.15f) Say("Stop tapping me. That tickles.", 2f);
            holding = false;
            return;
        }

        Vector2 point = Pointer.current.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(content, point, null, out Vector2 at);
        if (Pointer.current.press.wasPressedThisFrame)
        {
            if (!stuck || GameUI.IsPointerOverUI() || Mathf.Abs(at.y - 80f) > 110f || Mathf.Abs(at.x) > BarWidth * 0.5f + 60f) return;
            holding = true;
            grabbedAt = at.x;
            grabbedValue = value;
        }
        if (!holding) return;

        // To the right it is heavy, to the left the bar simply follows the finger
        float pulled = at.x - grabbedAt;
        value = pulled >= 0f ? grabbedValue + pulled / pullDistance : Mathf.Max(0f, grabbedValue + pulled / BarWidth * 100f);

        if (value >= 99.9f && !slipped)
        {
            slipped = true;
            holding = false;
            value = 82f;
            Say("Oops. Slippery.", 2.5f);
            Sfx.Play("whoosh");
            AndroidBridge.Vibrate(40, 150);
        }
        else if (value >= 100f)
        {
            value = 100f;
            holding = false;
            wonAt = Time.time;
            status.text = "Done.";
            Say("You did my job for me!", 5f);
            Sfx.Play("slam");
            AndroidBridge.Vibrate(80, 220);
        }
    }

    // ---------------------------------------------------------------- the wrong ideas

    private void Retry()
    {
        if (Over || wonAt >= 0f || GameUI.PopupOpen) return;
        value = 0f;
        stuck = holding = false;
        status.text = "";
        Say(retryLines[retries++ % retryLines.Length], 2.5f);
    }

    private void Cancel()
    {
        if (Over || wonAt >= 0f || GameUI.PopupOpen) return;
        finished = true;
        if (GameManager.Instance != null) GameManager.Instance.GameOver("You cancelled happiness. At " + Mathf.FloorToInt(value) + "%.");
    }

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    private void Draw()
    {
        float width = BarWidth * Mathf.Clamp01(value / 100f);
        float strain = holding && value > 99f ? (value - 99f) * 5f : 0f;
        fill.sizeDelta = new Vector2(width, 90f);
        fill.anchoredPosition = new Vector2(-BarWidth * 0.5f, 80f + Mathf.Sin(Time.time * 60f) * strain);
        grip.anchoredPosition = new Vector2(-BarWidth * 0.5f + width, fill.anchoredPosition.y);
        grip.gameObject.SetActive(width > 80f);
        percent.text = value > 99f && value < 100f ? value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "%" : Mathf.FloorToInt(value) + "%";
        if (Time.time > talkUntil) talk.text = "";
    }
}
