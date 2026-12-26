using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The King is asleep. Tapping him makes him angry (the third tap kills) and the alarm button only snoozes.
/// Shaking the real phone wakes him up and wins. Everything visible is built here in code.
/// In the Editor and in test builds, hold C instead of shaking.
/// </summary>
public class SleepingKingController : MonoBehaviour
{
    [Header("Game Rules")]
    public float shakeSeconds = 3.5f;   // Strong shaking needed to wake him from deep sleep
    public float weakestShake = 0.6f;   // In g. Below this it is just a hand moving
    public int pokesUntilDeath = 3;

    private static readonly string[] pokeLines = { "Touch me again. I dare you.", "One more poke and you lose your head." };
    private static readonly string[] snoozeLines = { "Snoozed. Five more minutes.", "Snoozed again. Good job.", "This button has never woken anyone.", "He owns the snooze button. Literally." };
    private static readonly string[] shakeLines = { "Mmh... is that an earthquake?", "Stop... I was winning...", "Who is moving my castle?" };

    private RectTransform canvasRect, king;
    private RawImage face;
    private Text amount, talk;
    private AudioSource snore;
    private readonly Text[] zzz = new Text[3];
    private Vector2 kingHome;

    private float sleep = 1f;      // 1 is deep sleep, 0 is awake
    private float shake;           // How hard the phone is shaken right now, 0 to about 2.5
    private float lastShake = -10f, angryUntil, talkUntil, wokeAt;
    private Vector3 gravity;
    private bool hasGravity, usedLastTrick, awake, finished;
    private int pokes, snoozes, shakeLine;

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        if (Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
        Build();
    }

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Bedroom", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();
        Transform t = canvas.transform;

        GameUI.Picture("pillow", t, new Vector2(0f, -30f), new Vector2(960f, 480f));
        kingHome = new Vector2(0f, 40f);
        face = GameUI.Picture("king_sleep", t, kingHome, new Vector2(560f, 650f));
        king = face.rectTransform;
        // The blanket always reaches the bottom edge, on short and on tall screens
        GameUI.Picture("blanket", t, new Vector2(0f, -200f - 600f), new Vector2(1200f, 1200f));

        for (int i = 0; i < zzz.Length; i++) zzz[i] = GameUI.Label("Z", t, Vector2.zero, new Vector2(160f, 160f), 110, GameUI.Cream);

        FromTop(GameUI.Label("WAKE THE KING", t, Vector2.zero, new Vector2(800f, 100f), 74, GameUI.Cream), 230f);
        amount = GameUI.Label("", t, Vector2.zero, new Vector2(800f, 60f), 42, GameUI.Yellow);
        FromTop(amount, 315f);
        // On the light folded edge of the blanket
        talk = GameUI.Label("", t, new Vector2(0f, -265f), new Vector2(1000f, 90f), 46, GameUI.Ink);

        // Looks like the answer, but isn't
        GameUI.StickerButton("RING THE ALARM", t, new Vector2(0f, -520f), new Vector2(660f, 150f), GameUI.Red, GameUI.Cream, Snooze);

        snore = gameObject.AddComponent<AudioSource>();
        snore.clip = Resources.Load<AudioClip>("Sfx/snore");
        snore.loop = true;
        snore.volume = 0.6f;
        if (snore.clip != null) snore.Play();
    }

    private void Update()
    {
        bool over = finished || (GameManager.Instance != null && GameManager.Instance.isGameOver);
        ReadShake();

        if (!over && !GameUI.PopupOpen)
        {
            if (awake)
            {
                if (Time.time > wokeAt + 1.4f)
                {
                    finished = true;
                    if (GameManager.Instance != null) GameManager.Instance.WinLevel();
                }
            }
            else
            {
                Shaking();
                Poke();
            }
        }
        Draw();
    }

    // ---------------------------------------------------------------- shaking

    private void ReadShake()
    {
        float now = 0f;
        if (Accelerometer.current != null)
        {
            Vector3 raw = Accelerometer.current.acceleration.ReadValue();
            if (raw != Vector3.zero)
            {
                // What stays the same is gravity and the way the phone is held. The rest is shaking.
                if (!hasGravity) { gravity = raw; hasGravity = true; }
                gravity = Vector3.Lerp(gravity, raw, 1f - Mathf.Exp(-3f * Time.deltaTime));
                now = (raw - gravity).magnitude;
            }
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.cKey.isPressed) now = 1.5f;
#endif
        // A shake passes through zero at both ends, so let the value fall slowly
        shake = Mathf.Max(Mathf.Min(now, 2.5f), shake - 6f * Time.deltaTime);
    }

    private void Shaking()
    {
        if (shake < weakestShake)
        {
            if (Time.time > lastShake + 0.7f) sleep = Mathf.Min(1f, sleep + 0.08f * Time.deltaTime); // Dozes off again
            return;
        }

        if (Time.time > lastShake + 1f) Say(shakeLines[shakeLine++ % shakeLines.Length], 1.6f);
        lastShake = Time.time;
        sleep -= shake / 1.5f * Time.deltaTime / shakeSeconds;

        // One last trick just before he wakes up
        if (sleep < 0.12f && !usedLastTrick)
        {
            usedLastTrick = true;
            sleep = 0.55f;
            Say("Nice try. Rolling over...", 2f);
            Sfx.Play("whoosh");
        }
        else if (sleep <= 0f)
        {
            sleep = 0f;
            awake = true;
            wokeAt = Time.time;
            snore.Stop();
            face.texture = GameUI.Tex("king_awake");
            Say("I'M UP! I'M UP!", 5f);
            Sfx.Play("slam");
            AndroidBridge.Vibrate(80, 220);
        }
    }

    // ---------------------------------------------------------------- the wrong ideas

    private void Poke()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame || GameUI.IsPointerOverUI()) return;
        Vector2 point = (Pointer.current.position.ReadValue() - new Vector2(Screen.width, Screen.height) * 0.5f) * (canvasRect.rect.width / Screen.width);
        if ((point - kingHome - new Vector2(0f, -40f)).magnitude > 270f || point.y < -200f) return;

        pokes++;
        sleep = 1f;
        angryUntil = Time.time + 1.3f;
        face.texture = GameUI.Tex("king_angry");
        AndroidBridge.Vibrate(40, 160);
        if (pokes >= pokesUntilDeath)
        {
            finished = true;
            snore.Stop();
            if (GameManager.Instance != null) GameManager.Instance.GameOver("You poked a sleeping King. Three times. He sleeps with an axe.");
            return;
        }
        Sfx.Play("flip");
        Say(pokeLines[Mathf.Min(pokes, pokeLines.Length) - 1], 2.5f);
    }

    private void Snooze()
    {
        if (awake || finished || GameUI.PopupOpen || (GameManager.Instance != null && GameManager.Instance.isGameOver)) return;
        sleep = 1f;
        Say(snoozeLines[snoozes++ % snoozeLines.Length], 2.5f);
    }

    // ---------------------------------------------------------------- drawing

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    private void Draw()
    {
        bool angry = Time.time < angryUntil;
        if (!awake && !finished) face.texture = GameUI.Tex(angry ? "king_angry" : "king_sleep");

        float breath = awake || angry ? 0f : Mathf.Sin(Time.time * 2.4f);
        king.localScale = new Vector3(1f + breath * 0.012f, 1f + breath * 0.022f, 1f);
        float jump = awake ? 70f * Mathf.Abs(Mathf.Sin((Time.time - wokeAt) * 9f)) * Mathf.Clamp01(1f - (Time.time - wokeAt)) : 0f;
        float shiver = finished ? 0f : (angry ? 6f : Mathf.Clamp01(shake - 0.3f) * 26f);
        king.anchoredPosition = kingHome + new Vector2(Mathf.Sin(Time.time * 47f) * shiver, Mathf.Sin(Time.time * 39f) * shiver * 0.5f + jump);
        king.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 41f) * shiver * 0.25f);

        for (int i = 0; i < zzz.Length; i++)
        {
            float life = Mathf.Repeat(Time.time * 0.32f + i / (float)zzz.Length, 1f);
            zzz[i].rectTransform.anchoredPosition = new Vector2(200f + life * 190f + Mathf.Sin(life * 9f) * 22f, 210f + life * 260f);
            zzz[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, life);
            float seen = awake || angry || finished ? 0f : Mathf.Sin(life * Mathf.PI);
            zzz[i].color = new Color(GameUI.Cream.r, GameUI.Cream.g, GameUI.Cream.b, seen);
        }

        amount.text = awake ? "AWAKE. AND FURIOUS." : "Asleep: " + Mathf.CeilToInt(sleep * 100f) + "%";
        if (Time.time > talkUntil) talk.text = "";
        snore.volume = angry ? 0f : 0.6f * Mathf.Lerp(0.3f, 1f, sleep);
    }

    private static void FromTop(Text label, float distance)
    {
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -distance);
    }
}
