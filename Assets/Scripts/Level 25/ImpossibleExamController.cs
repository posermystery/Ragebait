using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// A maths exam with three seconds for every question. Nobody can do that, but the clock on the wall can be grabbed:
/// holding a finger on it stops the hand, and after a moment it breaks for good. Then there is all the time in the world.
/// The questions are new on every try, so they can't be worked out in advance. Everything visible is built here in code.
/// </summary>
public class ImpossibleExamController : MonoBehaviour
{
    [Header("Difficulty")]
    public int questions = 3;
    public float secondsPerQuestion = 3f;
    public float holdToBreak = 0.6f;

    private const string LossesKey = "L25_Losses";
    private const string ClueLine = "If only someone could stop the clock.";
    private static readonly string[] lateLines = { "Time is up. Pens down.", "Too slow. Everyone else is done.", "The bell rang. You did not." };

    private enum State { Intro, Question, Gap, Done }
    private State state = State.Intro;

    private RectTransform canvasRect, stage, clock, hand;
    private RawImage king;
    private Text count, question, remark;
    private readonly Text[] optionTexts = new Text[4];
    private readonly int[] options = new int[4];

    private int answer, solved;
    private float left = 1.4f, held, brokenFor;
    private bool grabbed, broken;

#if UNITY_EDITOR
    public string TestState => state.ToString(); // Lets an Editor test play
    public bool TestBroken => broken;
    public float TestLeft => left;
    public int TestAnswer => answer;
    public int TestSolved => solved;
    public string TestQuestion => question.text + " " + string.Join(",", options);
    public Vector2 TestClock => clock.position;
    public void TestChoose(bool right) { for (int i = 0; i < 4; i++) if (options[i] == answer == right) { Choose(i); return; } }
    public void TestAppPause() => OnApplicationPause(true);
#endif

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Build();
        question.text = "SIT DOWN.";
        remark.text = "The exam starts now.";
    }

    // ---------------------------------------------------------------- building

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Exam", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();
        Image back = GameUI.Box("Wall", canvasRect, Vector2.zero, Vector2.zero, new Color32(70, 58, 84, 255));
        GameUI.Fill(back.gameObject, canvasRect);

        FromTop(GameUI.Label("MATH EXAM", canvasRect, Vector2.zero, new Vector2(620f, 90f), 56, GameUI.Cream).rectTransform, 215f);
        count = GameUI.Label("", canvasRect, Vector2.zero, new Vector2(500f, 60f), 38, GameUI.Yellow);
        FromTop(count.rectTransform, 290f);

        // Everything else stands on one stage of 1000 x 1000 that fits below the title on every screen
        const float top = 330f, bottom = 50f;
        float scale = Mathf.Min(1.05f, (canvasRect.rect.height - top - bottom) / 1000f);
        stage = GameUI.Place(new GameObject("Stage"), canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0f, (bottom - top) * 0.5f), Vector2.zero);
        stage.localScale = Vector3.one * scale;

        king = GameUI.Picture("king", stage, new Vector2(-270f, 350f), new Vector2(240f, 278f));
        RawImage face = GameUI.Picture("exam_clock", stage, new Vector2(250f, 345f), new Vector2(290f, 290f));
        clock = face.rectTransform;
        face.raycastTarget = true;
        face.gameObject.AddComponent<TouchPad>().onDown = () => grabbed = true;
        hand = GameUI.Place(new GameObject("Hand"), clock, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameUI.Box("Needle", hand, new Vector2(0f, 42f), new Vector2(12f, 110f), GameUI.Red);
        GameUI.Box("Tip", hand, new Vector2(0f, 92f), new Vector2(32f, 32f), GameUI.Red);
        GameUI.Box("Middle", clock, Vector2.zero, new Vector2(26f, 26f), GameUI.Ink);

        GameUI.Box("Frame", stage, new Vector2(0f, 60f), new Vector2(960f, 270f), new Color32(132, 84, 46, 255));
        GameUI.Box("Board", stage, new Vector2(0f, 60f), new Vector2(924f, 234f), new Color32(34, 78, 60, 255));
        question = GameUI.Label("", stage, new Vector2(0f, 90f), new Vector2(860f, 130f), 100, GameUI.Cream);
        remark = GameUI.Label("", stage, new Vector2(0f, -15f), new Vector2(860f, 50f), 34, GameUI.Yellow);

        for (int i = 0; i < 4; i++)
        {
            int option = i;
            Button button = GameUI.StickerButton("?", stage, new Vector2(i % 2 == 0 ? -245f : 245f, i < 2 ? -190f : -385f), new Vector2(470f, 165f), GameUI.Cream, GameUI.Ink, () => Choose(option));
            optionTexts[i] = button.GetComponentInChildren<Text>();
            optionTexts[i].resizeTextMaxSize = optionTexts[i].fontSize = 68;
        }
    }

    // ---------------------------------------------------------------- the exam

    private void NewQuestion()
    {
        int a, b;
        do { a = Random.Range(23, 100); b = Random.Range(23, 100); } while (a % 10 < 2 || b % 10 < 2 || a == b || a * b % 10 == 0);
        answer = a * b;
        question.text = a + " x " + b + " = ?";

        // One wrong answer ends with the same digit, so looking only at the last digit is not enough
        int sign = Random.value < 0.5f ? -1 : 1;
        options[0] = answer;
        options[1] = answer + sign * 10 * Random.Range(4, 13);
        options[2] = answer - sign * (10 * Random.Range(4, 10) + Random.Range(1, 5));
        options[3] = answer + sign * (10 * Random.Range(14, 22) + Random.Range(1, 5));
        for (int i = 3; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            (options[i], options[other]) = (options[other], options[i]);
        }
        for (int i = 0; i < 4; i++) optionTexts[i].text = options[i].ToString();

        state = State.Question;
        left = secondsPerQuestion;
        if (!broken) remark.text = "";
        Sfx.Play("flip", 0.6f);
    }

    private void Choose(int option)
    {
        if (state != State.Question || GameUI.PopupOpen || AdsManager.IsShowing) return;
        if (options[option] != answer)
        {
            Die("Wrong. It was " + answer + ".");
            return;
        }
        solved++;
        Sfx.Play("ding");
        question.text = answer + ".";
        remark.text = broken ? "Hmph. Correct." : "A lucky guess.";
        state = State.Gap;
        left = solved < questions ? 0.8f : 0.6f;
    }

    private void Update()
    {
        count.text = "QUESTION " + Mathf.Min(solved + 1, questions) + " / " + questions;
        if (GameUI.PopupOpen || AdsManager.IsShowing || state == State.Done)
        {
            grabbed = false;
            return;
        }
        float dt = Mathf.Min(Time.deltaTime, 0.1f);

        if (state == State.Question && !broken)
        {
            if (grabbed && Pointer.current != null && Pointer.current.press.isPressed) Hold(dt);
            else
            {
                grabbed = false;
                held = 0f;
                king.texture = GameUI.Tex("king");
                left -= dt;
                if (left <= 0f)
                {
                    TooLate();
                    return;
                }
            }
        }
        else if (state != State.Question)
        {
            grabbed = false;
            left -= dt;
            if (left <= 0f)
            {
                if (solved < questions) NewQuestion();
                else
                {
                    state = State.Done;
                    stage.gameObject.SetActive(false);
                    if (GameManager.Instance != null) GameManager.Instance.WinLevel();
                }
            }
        }
        DrawClock(dt);
    }

    private void Hold(float dt)
    {
        if (held == 0f)
        {
            king.texture = GameUI.Tex("king_angry");
            remark.text = "Hands off my clock!";
        }
        held += dt;
        if (held < holdToBreak) return;
        broken = true;
        king.texture = GameUI.Tex("king_awake");
        remark.text = "You broke TIME. Take as long as you want.";
        Sfx.Play("slam");
        AndroidBridge.Vibrate(60, 200);
    }

    private void DrawClock(float dt)
    {
        if (broken)
        {
            // The hand falls down and swings until it hangs still
            brokenFor += dt;
            hand.localRotation = Quaternion.Euler(0f, 0f, 180f + Mathf.Cos(brokenFor * 7f) * 60f * Mathf.Exp(-brokenFor * 1.6f));
            clock.localRotation = Quaternion.Euler(0f, 0f, -9f);
            return;
        }
        float part = state == State.Question ? 1f - left / secondsPerQuestion : 0f;
        float shake = held > 0f ? Mathf.Sin(Time.time * 70f) * 4f : 0f;
        hand.localRotation = Quaternion.Euler(0f, 0f, -360f * part + shake);
    }

    private void TooLate()
    {
        int losses = PlayerPrefs.GetInt(LossesKey, 0) + 1;
        PlayerPrefs.SetInt(LossesKey, losses);
        Die(losses % 4 == 0 ? ClueLine : lateLines[Random.Range(0, lateLines.Length)]);
    }

    private void Die(string reason)
    {
        state = State.Done;
        stage.gameObject.SetActive(false); // It would shine through the result screen
        if (GameManager.Instance != null) GameManager.Instance.GameOver(reason);
    }

    /// <summary>Leaving the game to use a calculator does not help: there is a new question afterwards.</summary>
    private void OnApplicationPause(bool paused)
    {
        if (!paused || broken || state != State.Question || GameUI.PopupOpen || AdsManager.IsShowing) return;
        NewQuestion();
        remark.text = "No cheating. New question.";
    }

    private static void FromTop(RectTransform rect, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -distance);
    }
}
