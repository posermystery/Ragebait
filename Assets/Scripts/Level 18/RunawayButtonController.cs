using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The button runs away from every touch. Leave it alone for a few seconds and it gets lonely,
/// comes to the middle and lets itself be pressed. Everything visible is built here in code.
/// </summary>
public class RunawayButtonController : MonoBehaviour
{
    [Header("Game Rules")]
    public float patience = 5f;        // Seconds without any touch until the button comes back
    public int tapsUntilGiveUp = 6;    // Then the GIVE UP button appears, which is a trap
    public int tapsUntilDeath = 20;

    private static readonly string[] runLines =
    {
        "Too slow.", "Missed me.", "Is that your best finger?", "I do cardio.", "Nope.", "Boundaries, please.", "Stalker.", "My turn to be alone."
    };

    private enum Mood { Running, Coming, Waiting, Pressed }

    private RectTransform canvasRect, button, giveUp;
    private readonly RectTransform[] pupils = new RectTransform[2];
    private Text talk, counter, face;
    private Mood mood = Mood.Running;
    private Vector2 position, target, finger;
    private float calm, talkUntil, pressedAt;
    private int taps;
    private bool peeked, finished;

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Canvas canvas = GameUI.NewCanvas("Chase", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        FromTop(GameUI.Label("PRESS THE BUTTON", canvasRect, Vector2.zero, new Vector2(780f, 90f), 66, GameUI.Cream), 230f);
        counter = GameUI.Label("Easy, right?", canvasRect, Vector2.zero, new Vector2(780f, 60f), 40, GameUI.Yellow);
        FromTop(counter, 310f);

        Image edge = GameUI.Box("RunawayButton", canvasRect, Vector2.zero, new Vector2(400f, 210f), GameUI.Cream);
        button = edge.rectTransform;
        GameUI.Box("Face", button, Vector2.zero, new Vector2(384f, 194f), GameUI.Red);
        for (int i = 0; i < 2; i++)
        {
            Image eye = GameUI.Box("Eye", button, new Vector2(i == 0 ? -62f : 62f, 42f), new Vector2(76f, 66f), GameUI.Cream);
            pupils[i] = GameUI.Box("Pupil", eye.transform, Vector2.zero, new Vector2(28f, 32f), GameUI.Ink).rectTransform;
        }
        face = GameUI.Label("PRESS ME", button, new Vector2(0f, -46f), new Vector2(350f, 70f), 50, GameUI.Cream);
        talk = GameUI.Label("", canvasRect, Vector2.zero, new Vector2(620f, 60f), 40, GameUI.Cream);

        position = target = new Vector2(0f, 0f);
        finger = new Vector2(0f, -600f);
    }

    private void Update()
    {
        bool over = finished || (GameManager.Instance != null && GameManager.Instance.isGameOver);
        if (!over && !GameUI.PopupOpen) Play();
        Draw();
    }

    private void Play()
    {
        if (mood == Mood.Pressed)
        {
            if (Time.time < pressedAt + 0.9f) return;
            finished = true;
            if (GameManager.Instance != null) GameManager.Instance.WinLevel();
            return;
        }

        bool down = false, tapped = false;
        if (Pointer.current != null && !GameUI.IsPointerOverUI())
        {
            tapped = Pointer.current.press.wasPressedThisFrame;
            down = tapped || Pointer.current.press.isPressed;
            if (down) finger = (Pointer.current.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f) * (canvasRect.rect.width / Screen.width);
        }

        if (tapped && mood == Mood.Waiting && OnButton(finger))
        {
            mood = Mood.Pressed;
            pressedAt = Time.time;
            face.text = "FINE.";
            Say("You got me.", 3f);
            Sfx.Play("slam");
            AndroidBridge.Vibrate(60, 200);
            return;
        }

        if (tapped) Missed();
        if (finished) return;

        if (down)
        {
            if (mood != Mood.Running) Scare();
            else if ((finger - position).magnitude < 330f) RunFrom(finger);
            calm = 0f;
            peeked = false;
        }
        else calm += Time.deltaTime;

        if (mood == Mood.Running && calm > patience * 0.5f && !peeked && taps > 0)
        {
            peeked = true;
            Say("...are you still there?", 2.4f);
        }
        if (mood == Mood.Running && calm >= patience && taps > 0) // It has to run away at least once
        {
            mood = Mood.Coming;
            target = Vector2.zero;
            Say("Hey. Why did you stop?", 2.5f);
        }

        float speed = mood == Mood.Coming ? 420f : 4600f;
        position = Vector2.MoveTowards(position, target, speed * Time.deltaTime);
        if (mood == Mood.Coming && position == target)
        {
            mood = Mood.Waiting;
            Say("Okay, fine. Press me. I'm bored.", 60f);
        }
    }

    private void Missed()
    {
        taps++;
        counter.text = taps + (taps == 1 ? " tap. " : " taps. ") + "0 hits.";
        if (taps >= tapsUntilDeath)
        {
            finished = true;
            if (GameManager.Instance != null) GameManager.Instance.GameOver("You chased a button " + taps + " times. It got a restraining order.");
            return;
        }
        if (mood == Mood.Running) Say(runLines[(taps - 1) % runLines.Length], 1.6f);
        if (taps == tapsUntilGiveUp)
        {
            Button trap = GameUI.StickerButton("GIVE UP", canvasRect, Vector2.zero, new Vector2(420f, 130f), GameUI.Yellow, GameUI.Ink, GiveUp);
            giveUp = (RectTransform)trap.transform;
            giveUp.anchorMin = giveUp.anchorMax = new Vector2(0.5f, 0f);
            giveUp.anchoredPosition = new Vector2(0f, 150f);
            GameUI.BlockTaps(giveUp);
        }
    }

    private void Scare()
    {
        mood = Mood.Running;
        Say("AH! Too soon!", 1.6f);
        RunFrom(finger);
    }

    // The farthest of a few random places, so it never runs under the finger
    private void RunFrom(Vector2 from)
    {
        float x = canvasRect.rect.width * 0.5f - 230f, top = canvasRect.rect.height * 0.5f - 560f, bottom = -canvasRect.rect.height * 0.5f + 380f;
        float best = -1f;
        for (int i = 0; i < 8; i++)
        {
            Vector2 place = new Vector2(Random.Range(-x, x), Random.Range(bottom, top));
            float distance = (place - from).magnitude;
            if (distance <= best) continue;
            best = distance;
            target = place;
        }
        Sfx.Play("whoosh", 0.5f);
    }

    private void GiveUp()
    {
        if (finished || mood == Mood.Pressed || GameUI.PopupOpen || (GameManager.Instance != null && GameManager.Instance.isGameOver)) return;
        finished = true;
        if (GameManager.Instance != null) GameManager.Instance.GameOver("You gave up. The button is telling everyone.");
    }

    private bool OnButton(Vector2 point) => Mathf.Abs(point.x - position.x) < 215f && Mathf.Abs(point.y - position.y) < 120f;

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    private void Draw()
    {
        bool moving = mood == Mood.Running && position != target;
        button.anchoredPosition = position + (mood == Mood.Waiting ? new Vector2(0f, Mathf.Sin(Time.time * 3f) * 8f) : Vector2.zero);
        button.localRotation = Quaternion.Euler(0f, 0f, moving ? Mathf.Sin(Time.time * 40f) * 9f : 0f);
        button.localScale = mood == Mood.Pressed ? new Vector3(1.08f, 0.8f, 1f) : Vector3.one;

        // Looks at the finger while running, and straight at the player when it is lonely
        Vector2 look = mood == Mood.Running ? Vector2.ClampMagnitude((finger - position) * 0.1f, 1f) : Vector2.zero;
        foreach (RectTransform pupil in pupils) pupil.anchoredPosition = new Vector2(look.x * 20f, look.y * 14f);

        // The line follows the button but always stays on the screen
        float side = Mathf.Max(0f, canvasRect.rect.width * 0.5f - 330f);
        talk.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(position.x, -side, side), position.y + 150f);
        if (Time.time > talkUntil) talk.text = "";
    }

    private static void FromTop(Text label, float distance)
    {
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -distance);
    }
}
