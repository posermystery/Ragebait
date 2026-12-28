using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Twelve orders in a row. Only the ones that start with "KING SAYS" may be obeyed; the player has to find that out.
/// The last order is a copy of the winning screen that says "Tap to continue" without "King says": tapping it kills,
/// waiting wins. The traps always come at the same place, only the colours change.
/// The quiet clue: the king's mouth is open only when he really speaks. Everything visible is built here in code.
/// </summary>
public class KingSaysController : MonoBehaviour
{
    private enum Who { King, Nobody, Queen }

    private class Order
    {
        public readonly Who who; public readonly bool tapKing; public readonly float seconds;
        public Order(Who who, bool tapKing, float seconds) { this.who = who; this.tapKing = tapKing; this.seconds = seconds; }
    }

    private static readonly Order[] orders =
    {
        new Order(Who.King, false, 2.5f),
        new Order(Who.King, false, 2.5f),
        new Order(Who.Nobody, false, 2f),
        new Order(Who.King, false, 2f),
        new Order(Who.King, true, 2f),
        new Order(Who.King, false, 2f),
        new Order(Who.Nobody, false, 1.7f),
        new Order(Who.King, false, 1.7f),
        new Order(Who.Queen, false, 1.7f),
        new Order(Who.Nobody, true, 1.4f),
        new Order(Who.King, false, 1.4f),
    };

    private const float FakeSeconds = 3f, FakeGrace = 0.5f, GapSeconds = 0.45f, IntroSeconds = 1.6f;
    private const int KingTarget = 3;
    private static readonly string[] colourNames = { "RED", "YELLOW", "BLUE" };
    private static readonly Color[] colours = { GameUI.Red, GameUI.Yellow, new Color32(58, 124, 226, 255) };
    private static readonly string[] praise = { "GOOD.", "OBEDIENT.", "HMPH.", "FINE.", "NOT BAD." };

    private enum State { Intro, Order, Gap, Fake, Done }
    private State state = State.Intro;

    private RectTransform canvasRect, stage, bubble, bar;
    private RawImage king;
    private Text prefix, command, count;
    private GameObject fakeWin;
    private int index = -1, target;
    private float left = IntroSeconds;

    private int Total => orders.Length + 1; // The fake win is the last order

#if UNITY_EDITOR
    public string TestState => state.ToString(); // Lets an Editor test play
    public int TestIndex => index;
    public int TestTarget => target;
    public bool TestReal => orders[index].who == Who.King;
    public string TestText => prefix.text + " " + command.text;
    public void TestTap(int button) => Tap(button);
    public void TestTapAnywhere() => TapOnFake();
#endif

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Build();
        Speak("", "LISTEN TO ME.", true);
        bar.gameObject.SetActive(false);
    }

    // ---------------------------------------------------------------- building

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("KingSays", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();
        Image back = GameUI.Box("Night", canvasRect, Vector2.zero, Vector2.zero, new Color32(58, 26, 66, 255));
        GameUI.Fill(back.gameObject, canvasRect);

        FromTop(GameUI.Label("OBEY THE KING", canvasRect, Vector2.zero, new Vector2(620f, 90f), 56, GameUI.Cream).rectTransform, 215f);
        count = GameUI.Label("", canvasRect, Vector2.zero, new Vector2(400f, 60f), 40, GameUI.Yellow);
        FromTop(count.rectTransform, 295f);

        // The king and his bubble, in the room between the title and the buttons
        const float top = 390f, bottom = 390f, needed = 780f;
        float scale = Mathf.Min(1.15f, (canvasRect.rect.height - top - bottom) / needed);
        stage = GameUI.Place(new GameObject("Stage"), canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0f, (bottom - top) * 0.5f), Vector2.zero);
        stage.localScale = Vector3.one * Mathf.Max(0.4f, scale);

        bubble = GameUI.Box("Bubble", stage, new Vector2(0f, 235f), new Vector2(860f, 290f), GameUI.Cream).rectTransform;
        for (int i = 0; i < 5; i++) GameUI.Box("Tail", bubble, new Vector2(-i * 7f, -151f - i * 12f), new Vector2(64f - i * 13f, 12f), GameUI.Cream);
        prefix = GameUI.Label("", bubble, new Vector2(0f, 85f), new Vector2(800f, 70f), 50, GameUI.Ink);
        command = GameUI.Label("", bubble, new Vector2(0f, 5f), new Vector2(800f, 110f), 88, GameUI.Ink);
        bar = GameUI.Box("Time", bubble, new Vector2(0f, -110f), new Vector2(780f, 26f), GameUI.Red).rectTransform;

        king = GameUI.Picture("king_awake", stage, new Vector2(0f, -185f), new Vector2(330f, 383f));
        king.raycastTarget = true;
        king.gameObject.AddComponent<TouchPad>().onDown = () => Tap(KingTarget);

        for (int i = 0; i < 3; i++)
        {
            int button = i;
            Image pad = GameUI.Box(colourNames[i], canvasRect, Vector2.zero, new Vector2(325f, 230f), GameUI.Ink, true);
            pad.rectTransform.anchorMin = pad.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            pad.rectTransform.anchoredPosition = new Vector2((i - 1) * 345f, 220f);
            GameUI.Box("Face", pad.transform, Vector2.zero, new Vector2(311f, 216f), colours[i]);
            GameUI.Label(colourNames[i], pad.transform, Vector2.zero, new Vector2(280f, 90f), 54, i == 1 ? GameUI.Ink : GameUI.Cream);
            pad.gameObject.AddComponent<PressSquash>();
            pad.gameObject.AddComponent<TouchPad>().onDown = () => Tap(button);
        }
    }

    private void Speak(string who, string what, bool mouthOpen)
    {
        prefix.text = who;
        command.text = what;
        king.texture = GameUI.Tex(mouthOpen ? "king_awake" : "king_silent");
    }

    // ---------------------------------------------------------------- playing

    private void Update()
    {
        count.text = Mathf.Max(0, state == State.Order ? index : index + 1) + " / " + Total;
        if (state == State.Done || GameUI.PopupOpen || AdsManager.IsShowing) return;

        if (state == State.Fake && FakeSeconds - left > FakeGrace && Pointer.current != null
            && Pointer.current.press.wasPressedThisFrame && !GameUI.IsPointerOverUI())
        {
            TapOnFake();
            return;
        }

        left -= Mathf.Min(Time.deltaTime, 0.1f);
        if (state == State.Order) bar.localScale = new Vector3(Mathf.Clamp01(left / orders[index].seconds), 1f, 1f);
        if (left > 0f) return;

        if (state == State.Order)
        {
            if (orders[index].who == Who.King) Die("The King does not wait.");
            else Obeyed(); // Right: nobody important said that
        }
        else if (state == State.Fake)
        {
            state = State.Done;
            Destroy(fakeWin);
            if (GameManager.Instance != null) GameManager.Instance.WinLevel();
        }
        else NextOrder();
    }

    private void NextOrder()
    {
        index++;
        if (index >= orders.Length)
        {
            state = State.Fake;
            left = FakeSeconds;
            stage.gameObject.SetActive(false); // It would shine through
            if (GameManager.Instance != null) fakeWin = GameManager.Instance.ShowFakeWin();
            return;
        }

        Order order = orders[index];
        if (order.tapKing) target = KingTarget;
        else target = (target + Random.Range(1, 3)) % 3; // Never the same colour twice in a row
        state = State.Order;
        left = order.seconds;
        Speak(order.who == Who.King ? "KING SAYS:" : order.who == Who.Queen ? "QUEEN SAYS:" : "",
            order.tapKing ? "TAP ME" : "TAP " + colourNames[target], order.who == Who.King);
        bar.gameObject.SetActive(true);
        bar.localScale = Vector3.one;
        StartCoroutine(GameUI.PopIn(bubble));
        Sfx.Play("flip", 0.6f);
    }

    private void Tap(int button)
    {
        if (state != State.Order || GameUI.PopupOpen || AdsManager.IsShowing) return;
        Who who = orders[index].who;
        if (who == Who.Queen) Die("Wrong monarch.");
        else if (who == Who.Nobody) Die("Did the King say that?");
        else if (button != target) Die("That is not what the King said.");
        else Obeyed();
    }

    private void TapOnFake()
    {
        if (state == State.Fake) Die("Did the King say that?");
    }

    private void Obeyed()
    {
        state = State.Gap;
        left = GapSeconds;
        bar.gameObject.SetActive(false);
        Speak("", praise[Random.Range(0, praise.Length)], false);
        Sfx.Play("ding", 0.5f);
    }

    private void Die(string reason)
    {
        state = State.Done;
        if (fakeWin != null) Destroy(fakeWin);
        stage.gameObject.SetActive(false);
        Sfx.Play("slam");
        if (GameManager.Instance != null) GameManager.Instance.GameOver(reason);
    }

    private static void FromTop(RectTransform rect, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -distance);
    }
}
