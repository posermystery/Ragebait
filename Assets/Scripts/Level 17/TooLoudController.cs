using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// A boombox is waking up the baby. The MUTE button on the screen is a trick and only makes it louder.
/// Turning the real phone volume down to zero wins. Everything visible is built here in code.
/// In the Editor and in test builds, hold C to turn the volume to zero.
/// </summary>
public class TooLoudController : MonoBehaviour
{
    [Header("Game Rules")]
    public float secondsUntilAwake = 35f; // At full phone volume. Lower volume gives more time
    public float muteButtonPenalty = 0.12f;

    private static readonly string[] muteLines = { "Muted! Just kidding. LOUDER!", "Oops. That was the bass button.", "This button is just a drawing.", "You still trust me?" };
    private static readonly string[] boxLines = { "It has no off button. I looked.", "Hands off my mixtape.", "Hitting it won't help." };

    private RectTransform canvasRect, content, baby, box, fill;
    private RawImage babyFace;
    private Text amount, talk;
    private AudioSource music;
    private readonly RectTransform[] bits = new RectTransform[16];
    private Vector2 babyHome, boxHome;

    private float awake;            // 0 is fast asleep, 1 is crying
    private float boost;            // Extra shaking after the MUTE button
    private int volume = 100;       // Of the phone, 0 to 100. -1 if it can't be read
    private float nextCheck, silentTime, talkUntil;
    private bool waitForNoise;      // The phone was already silent when the level began
    private bool finished;
    private float criedAt = -1f;    // The crying is shown for a moment before the death screen
    private int mutes, pokes;

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        BackgroundMusic.SetQuiet(true); // Only the boombox plays here
        Build();

        // Whoever died here and restarts in silence has understood it. Only a player whose
        // phone is always silent must turn it up once on the very first try.
        volume = ReadVolume();
        waitForNoise = volume == 0 && PlayerPrefs.GetInt("Deaths_L17", 0) == 0;
        if (waitForNoise) Say("Your phone is already silent? Boring. Turn it UP first.", 8f);
    }

    private void OnDestroy() => BackgroundMusic.SetQuiet(false);

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Nursery", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        Image wall = GameUI.Box("Wall", canvasRect, Vector2.zero, Vector2.zero, new Color32(62, 54, 92, 255));
        GameUI.Fill(wall.gameObject, canvasRect);
        FromTop(GameUI.Label("DON'T WAKE THE BABY", canvasRect, Vector2.zero, new Vector2(660f, 90f), 56, GameUI.Cream), 230f);

        // Shrinks a little on short screens such as tablets
        content = GameUI.Place(new GameObject("Content"), canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), Vector2.zero);
        content.localScale = Vector3.one * Mathf.Min(1f, canvasRect.rect.height / 1850f);

        amount = GameUI.Label("", content, new Vector2(0f, 640f), new Vector2(800f, 60f), 40, GameUI.Yellow);
        GameUI.Box("Bar", content, new Vector2(0f, 585f), new Vector2(620f, 34f), GameUI.Ink);
        Image bar = GameUI.Box("Fill", content, new Vector2(-304f, 585f), new Vector2(0f, 22f), GameUI.Red);
        fill = bar.rectTransform;
        fill.pivot = new Vector2(0f, 0.5f);

        for (int i = 0; i < bits.Length; i++) bits[i] = GameUI.Box("Noise", content, Vector2.zero, new Vector2(18f, 18f), GameUI.Yellow).rectTransform;

        babyHome = new Vector2(0f, 335f);
        babyFace = GameUI.Picture("baby_sleep", content, babyHome, new Vector2(440f, 416f));
        baby = babyFace.rectTransform;
        boxHome = new Vector2(0f, -100f);
        box = GameUI.Picture("boombox", content, boxHome, new Vector2(600f, 368f)).rectTransform;

        talk = GameUI.Label("", content, new Vector2(0f, -365f), new Vector2(960f, 110f), 44, GameUI.Cream);

        // Looks like the answer, but isn't
        GameUI.StickerButton("MUTE", content, new Vector2(0f, -530f), new Vector2(520f, 150f), GameUI.Yellow, GameUI.Ink, FakeMute);

        music = gameObject.AddComponent<AudioSource>();
        music.clip = Resources.Load<AudioClip>("Sfx/boombox");
        music.loop = true;
        music.volume = 0.75f;
        if (music.clip != null) music.Play();
    }

    private void Update()
    {
        bool over = finished || (GameManager.Instance != null && GameManager.Instance.isGameOver);
        if (!over && !GameUI.PopupOpen)
        {
            CheckVolume();
            if (!waitForNoise)
            {
                if (volume == 0)
                {
                    silentTime += Time.deltaTime;
                    if (silentTime > 1.5f)
                    {
                        finished = true;
                        if (GameManager.Instance != null) GameManager.Instance.WinLevel();
                    }
                }
                else
                {
                    silentTime = 0f;
                    float loud = volume < 0 ? 1f : Mathf.Lerp(0.35f, 1f, volume / 100f);
                    awake += loud * Time.deltaTime / secondsUntilAwake;
                }
            }
            Poke();
            if (awake >= 1f) WakeUp();
        }
        if (criedAt >= 0f && Time.time > criedAt + 1.1f) Die();
        Draw(over);
    }

    // ---------------------------------------------------------------- the real volume

    private void CheckVolume()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.1f;

        int now = ReadVolume();
        if (waitForNoise && now != 0)
        {
            waitForNoise = false;
            Say("Much better. Oh no, the baby!", 3f);
        }
        else if (!waitForNoise && now == 0 && volume != 0) Say("Shhh...", 5f);
        else if (!waitForNoise && now > 0 && volume > now) Say("Hey. Who is turning me down?", 1.5f);
        volume = now;
    }

    private static int ReadVolume()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.cKey.isPressed) return 0;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        return AndroidBridge.MediaVolume();
#else
        return 60;
#endif
    }

    // ---------------------------------------------------------------- the wrong ideas

    private void FakeMute()
    {
        if (finished || GameUI.PopupOpen || volume == 0 || (GameManager.Instance != null && GameManager.Instance.isGameOver)) return;
        if (volume < 0)
        {
            volume = 0; // This phone does not tell us its volume, so nobody gets stuck here
            finished = true;
            if (GameManager.Instance != null) GameManager.Instance.WinLevel();
            return;
        }
        awake += muteButtonPenalty;
        boost = 1f;
        music.pitch = Mathf.Min(1.3f, music.pitch + 0.06f);
        Say(muteLines[mutes++ % muteLines.Length], 2.2f);
        AndroidBridge.Vibrate(60, 200);
    }

    private void Poke()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame || GameUI.IsPointerOverUI()) return;
        Vector2 point = Pointer.current.position.ReadValue();
        if (RectTransformUtility.RectangleContainsScreenPoint(baby, point))
        {
            awake += 0.15f;
            Say("Great idea. Poke the baby.", 2.2f);
        }
        else if (RectTransformUtility.RectangleContainsScreenPoint(box, point)) Say(boxLines[pokes++ % boxLines.Length], 2.2f);
    }

    private void WakeUp()
    {
        finished = true;
        awake = 1f;
        music.Stop();
        babyFace.texture = GameUI.Tex("baby_cry");
        Sfx.Play("cry");
        AndroidBridge.Vibrate(200, 200);
        Say("WAAAAAAAH!", 3f);
        criedAt = Time.time;
    }

    private void Die()
    {
        criedAt = -1f;
        if (GameManager.Instance != null) GameManager.Instance.GameOver("The baby is awake. Now nobody sleeps. Ever again.");
    }

    // ---------------------------------------------------------------- drawing

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    private void Draw(bool over)
    {
        boost = Mathf.MoveTowards(boost, 0f, Time.deltaTime * 0.8f);
        bool silent = volume == 0 || over;
        float loud = silent ? 0f : Mathf.Clamp01(Mathf.Abs(volume) / 100f) * 0.7f + 0.3f + boost;

        float beat = Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 2.5f)); // 150 beats a minute, like the song
        box.localScale = new Vector3(1f + (1f - beat) * 0.05f * loud, 1f + beat * 0.07f * loud, 1f);
        box.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 31f) * 1.6f * loud);
        baby.anchoredPosition = babyHome + new Vector2(Mathf.Sin(Time.time * 43f), Mathf.Sin(Time.time * 37f)) * (criedAt >= 0f ? 12f : silent ? 0f : Mathf.Lerp(1f, 11f, awake));

        for (int i = 0; i < bits.Length; i++)
        {
            float life = Mathf.Repeat(Time.time * 0.9f + i * 0.37f, 1f), angle = i * 2.4f + Mathf.Floor(Time.time * 0.9f + i * 0.37f);
            Vector2 from = boxHome + new Vector2(i % 2 == 0 ? -170f : 170f, -30f);
            bits[i].anchoredPosition = from + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Lerp(110f, 420f, life);
            bits[i].localScale = Vector3.one * (silent ? 0f : (1f - life) * (0.8f + loud));
            bits[i].localRotation = Quaternion.Euler(0f, 0f, life * 200f);
        }

        fill.sizeDelta = new Vector2(608f * Mathf.Clamp01(awake), 22f);
        amount.text = "Baby is " + Mathf.FloorToInt(Mathf.Clamp01(awake) * 100f) + "% awake";
        if (Time.time > talkUntil) talk.text = "";
    }

    private static void FromTop(Text label, float distance)
    {
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -distance);
    }
}
