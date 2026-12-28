using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Three penalties in a row against a keeper who saves every ball aimed at a corner. He always dives,
/// so the only way to score is to shoot straight at him. The targets in the corners are bait.
/// Everything visible is built here in code.
/// </summary>
public class PenaltyController : MonoBehaviour
{
    [Header("Difficulty")]
    public int goalsNeeded = 3;
    public float middle = 115f;      // How far from the centre still counts as straight at him
    public float flightTime = 0.5f;

    // Everything stands in a world 1000 wide, with its origin at the bottom centre
    private const float LineY = 800f, GoalHalf = 400f, GoalHeight = 330f, KeeperY = LineY + 140f;
    private const string LossesKey = "L23_Losses";
    private static readonly Vector2 Spot = new Vector2(0f, 230f);

    private static readonly string[] saveLines = { "TOO EASY.", "I SAW THAT COMING.", "MY GRANDMA SHOOTS HARDER." };
    private static readonly string[] goalLines = { "LUCKY.", "THE SUN WAS IN MY EYES." };
    private static readonly string[] lossLines = { "He read you like a book.", "Saved. Again.", "Nice corner. He was there first." };
    private const string ClueLine = "He never stays where he is.";

    private enum State { Aim, Flight, Saved, Wide, Goal, Done }
    private State state = State.Aim;

    private RectTransform canvasRect, world, ball, keeper, net;
    private RawImage head, body;
    private Text info, speech;
    private readonly List<Image> dots = new List<Image>();
    private readonly List<RectTransform> targets = new List<RectTransform>();

    private Vector2 pressedAt, target, diveTo;
    private float since, diveAngle;
    private int goals;
    private bool dragging, straight, wide;

#if UNITY_EDITOR
    public int TestGoals => goals; // Lets an Editor test play
    public bool TestReady => state == State.Aim;
    public void TestShoot(Vector2 swipe) => Shoot(swipe);
    public Vector2 TestScreen(Vector2 point) => world.TransformPoint(point);
#endif

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Build();
        NewBall();
        Draw();
    }

    // ---------------------------------------------------------------- building

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Penalty", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        // The goal has to fit under the title on every screen
        float height = canvasRect.rect.height, scale = Mathf.Min(1f, (height - 420f) / 1260f);
        Image back = GameUI.Box("Night", canvasRect, Vector2.zero, Vector2.zero, new Color32(34, 40, 66, 255));
        GameUI.Fill(back.gameObject, canvasRect);
        world = GameUI.Place(new GameObject("Field"), canvasRect, new Vector2(0.5f, 0f), new Vector2(0f, Mathf.Max(0f, (height - 420f - 1260f * scale) * 0.4f)), Vector2.zero);
        world.localScale = Vector3.one * scale;

        GameUI.Box("Grass", world, new Vector2(0f, -600f), new Vector2(4000f, 2900f), new Color32(52, 132, 66, 255));
        for (int i = 0; i < 4; i++) GameUI.Box("Stripe", world, new Vector2(0f, 740f - i * 300f), new Vector2(4000f, 150f), new Color32(60, 146, 74, 255));
        GameUI.Box("Line", world, new Vector2(0f, LineY), new Vector2(4000f, 10f), GameUI.Cream);
        GameUI.Box("Spot", world, Spot - new Vector2(0f, 48f), new Vector2(70f, 14f), GameUI.Cream);

        net = GameUI.Place(new GameObject("Net"), world, new Vector2(0.5f, 0.5f), new Vector2(0f, LineY), Vector2.zero);
        GameUI.Box("Inside", net, new Vector2(0f, GoalHeight * 0.5f), new Vector2(GoalHalf * 2f, GoalHeight), new Color(0f, 0f, 0f, 0.35f));
        Color thread = new Color(1f, 1f, 1f, 0.28f);
        for (int x = 1; x < 16; x++) GameUI.Box("Thread", net, new Vector2(-GoalHalf + x * 50f, GoalHeight * 0.5f), new Vector2(4f, GoalHeight), thread);
        for (int y = 1; y < 7; y++) GameUI.Box("Thread", net, new Vector2(0f, y * 47f), new Vector2(GoalHalf * 2f, 4f), thread);
        Vector2 post = new Vector2(20f, GoalHeight + 20f);
        GameUI.Box("Post", world, new Vector2(-GoalHalf - 10f, LineY + post.y * 0.5f), post, GameUI.Cream);
        GameUI.Box("Post", world, new Vector2(GoalHalf + 10f, LineY + post.y * 0.5f), post, GameUI.Cream);
        GameUI.Box("Bar", world, new Vector2(0f, LineY + GoalHeight + 10f), new Vector2(GoalHalf * 2f + 40f, 20f), GameUI.Cream);

        for (int side = -1; side <= 1; side += 2) targets.Add(GameUI.Picture("aim_target", world, new Vector2(side * 310f, LineY + 235f), new Vector2(110f, 110f)).rectTransform);

        keeper = GameUI.Place(new GameObject("Keeper"), world, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        body = GameUI.Picture("keeper_stand", keeper, new Vector2(0f, -50f), new Vector2(260f, 180f));
        head = GameUI.Picture("king", keeper, new Vector2(0f, 75f), new Vector2(125f, 145f));
        ball = GameUI.Picture("football", world, Vector2.zero, new Vector2(120f, 120f)).rectTransform;

        speech = GameUI.Label("", world, new Vector2(0f, LineY + GoalHeight + 65f), new Vector2(900f, 60f), 40, GameUI.Cream);
        info = GameUI.Label("", world, new Vector2(0f, 480f), new Vector2(960f, 130f), 60, GameUI.Yellow);
        Outlined(info);

        Text title = GameUI.Label("SCORE " + goalsNeeded + " GOALS", canvasRect, Vector2.zero, new Vector2(620f, 90f), 56, GameUI.Cream);
        FromTop(title.rectTransform, -40f, 215f);
        for (int i = 0; i < goalsNeeded; i++)
        {
            Image dot = GameUI.Box("Goal", canvasRect, Vector2.zero, new Vector2(46f, 46f), GameUI.Grey);
            FromTop(dot.rectTransform, -40f + (i - (goalsNeeded - 1) * 0.5f) * 66f, 300f);
            dots.Add(dot);
        }
    }

    private void NewBall()
    {
        state = State.Aim;
        since = 0f;
        dragging = false;
        ball.anchoredPosition = Spot;
        ball.localScale = Vector3.one;
        keeper.localRotation = Quaternion.identity;
        Pose(false);
        head.texture = GameUI.Tex(goals > 0 ? "king_angry" : "king");
        info.text = goals == 0 ? "SWIPE TO SHOOT" : "";
        speech.text = "";
        foreach (RectTransform ring in targets) ring.gameObject.SetActive(true);
    }

    private void Pose(bool dive)
    {
        // The diving picture is taller, for the arms. The feet stay in the same place
        body.texture = GameUI.Tex(dive ? "keeper_dive" : "keeper_stand");
        body.rectTransform.sizeDelta = new Vector2(260f, dive ? 300f : 180f);
        body.rectTransform.anchoredPosition = new Vector2(0f, dive ? 10f : -50f);
    }

    // ---------------------------------------------------------------- playing

    private void Update()
    {
        if (GameUI.PopupOpen || AdsManager.IsShowing)
        {
            dragging = false;
            return;
        }
        since += Mathf.Min(Time.deltaTime, 1f / 30f);
        if (state == State.Aim) Swipe();
        else if (state == State.Flight && since >= flightTime) Land();
        else if (state == State.Goal && since > 1.2f)
        {
            if (goals < goalsNeeded) NewBall();
            else
            {
                state = State.Done;
                if (GameManager.Instance != null) GameManager.Instance.WinLevel();
            }
        }
        else if ((state == State.Saved || state == State.Wide) && since > 0.9f) Die();
        Draw();
    }

    private void Swipe()
    {
        if (Pointer.current == null) return;
        Vector2 pointer = Pointer.current.position.ReadValue();
        if (Pointer.current.press.wasPressedThisFrame)
        {
            dragging = !GameUI.IsPointerOverUI();
            pressedAt = pointer;
        }
        else if (dragging && Pointer.current.press.wasReleasedThisFrame)
        {
            dragging = false;
            Shoot((pointer - pressedAt) / canvasRect.localScale.x);
        }
    }

    private void Shoot(Vector2 swipe)
    {
        if (state != State.Aim || swipe.y < 80f) return; // Taps and swipes backwards are no shots

        float high = LineY + 130f;
        float x = swipe.x / swipe.y * (high - Spot.y);
        straight = Mathf.Abs(x) <= middle;
        wide = Mathf.Abs(x) > GoalHalf - 25f;
        if (!straight && !wide) high = LineY + Random.Range(90f, 240f);
        target = new Vector2(Mathf.Clamp(x, -800f, 800f), high);

        // He dives after every ball. Only one that comes straight at him finds nobody there
        float side = straight ? (Random.value < 0.5f ? -1f : 1f) : Mathf.Sign(x);
        diveAngle = -side * 72f;
        Vector2 hands = straight || wide ? new Vector2(side * 350f, LineY + 150f) : target;
        diveTo = hands - (Vector2)(Quaternion.Euler(0f, 0f, diveAngle) * Vector3.up) * 135f;

        state = State.Flight;
        since = 0f;
        info.text = "";
        Pose(true);
        foreach (RectTransform ring in targets) ring.gameObject.SetActive(false);
        Sfx.Play("whoosh");
    }

    private void Land()
    {
        since = 0f;
        if (wide)
        {
            state = State.Wide;
            info.text = "WIDE!";
            speech.text = "WHERE ARE YOU GOING?";
            Sfx.Play("fail");
        }
        else if (straight)
        {
            state = State.Goal;
            speech.text = goalLines[Mathf.Min(goals, goalLines.Length - 1)];
            goals++;
            info.text = "GOAL!";
            Sfx.Play("ding");
        }
        else
        {
            state = State.Saved;
            info.text = "SAVED!";
            speech.text = saveLines[Random.Range(0, saveLines.Length)];
            Sfx.Play("slam");
        }
    }

    private void Die()
    {
        string reason = "You missed the whole goal.";
        if (state == State.Saved)
        {
            int count = PlayerPrefs.GetInt(LossesKey, 0) + 1;
            PlayerPrefs.SetInt(LossesKey, count);
            reason = count % 4 == 0 ? ClueLine : lossLines[Random.Range(0, lossLines.Length)];
        }
        state = State.Done;
        if (GameManager.Instance != null) GameManager.Instance.GameOver(reason);
    }

    // ---------------------------------------------------------------- drawing

    private void Draw()
    {
        for (int i = 0; i < dots.Count; i++) dots[i].color = i < goals ? GameUI.Yellow : GameUI.Grey;
        float now = Time.time;

        if (state == State.Aim)
        {
            // Light on his feet, but always in the middle of the goal
            keeper.anchoredPosition = new Vector2(Mathf.Sin(now * 2.6f) * 28f, KeeperY + Mathf.Abs(Mathf.Sin(now * 6f)) * 10f);
            foreach (RectTransform ring in targets) ring.localScale = Vector3.one * (1f + Mathf.Sin(now * 4f) * 0.08f);
            return;
        }

        if (state == State.Flight)
        {
            float part = Mathf.Clamp01(since / flightTime);
            float far = 1f - (1f - part) * (1f - part);
            ball.anchoredPosition = Vector2.Lerp(Spot, target, far);
            ball.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, far);
            ball.localRotation = Quaternion.Euler(0f, 0f, since * 900f);

            float dive = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.9f, part));
            keeper.anchoredPosition = Vector2.Lerp(new Vector2(0f, KeeperY), diveTo, dive);
            keeper.localRotation = Quaternion.Euler(0f, 0f, diveAngle * dive);
        }
        else if (state == State.Goal)
        {
            net.localScale = new Vector3(1f, 1f + Mathf.Sin(since * 30f) * 0.04f * Mathf.Max(0f, 1f - since * 2f), 1f);
            ball.anchoredPosition = Vector2.MoveTowards(ball.anchoredPosition, new Vector2(target.x, LineY + 40f), 500f * Time.deltaTime);
        }
    }

    private static void Outlined(Text label)
    {
        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = GameUI.Ink;
        outline.effectDistance = new Vector2(5f, -5f);
    }

    private static void FromTop(RectTransform rect, float x, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(x, -distance);
    }
}
