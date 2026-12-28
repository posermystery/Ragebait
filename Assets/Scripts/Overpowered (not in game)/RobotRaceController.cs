using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// A 100 metre race against a robot that waits just before the line and always steps over it first.
/// Switching on the phone's battery saver slows the robot down, then the race is easy.
/// The clues are the battery on its chest and, after every third defeat, one of the death messages.
/// NOT IN THE GAME: finished, but left out on purpose. Its scene is Overpowered.unity. Before it goes in, the scene needs
/// the name LevelNN, its own currentLevelNumber, and these texts:
/// Hint: "Look at the battery on his chest. It is YOUR battery he is using up. Switch on the battery saver of your PHONE. Unplug the charger first. Already on? Switch it off and on again."
/// Win: "You could not outrun a robot, so you starved him. Very sporty. Your phone can have its power back now."
/// Everything visible is built here in code. In the Editor and in test builds, run with the arrow keys
/// and hold C for the battery saver.
/// </summary>
public class RobotRaceController : MonoBehaviour
{
    [Header("Running")]
    public float pushPerTap = 1.1f;  // Metres per second gained by a right tap
    public float topSpeed = 10f;
    public float slowdown = 0.9f;    // Part of the speed lost every second
    public float robotLead = 5.5f;

    private const float Track = 100f, WaitsAt = 94f, DashFrom = 97f, Metre = 60f, PlayerX = -260f;
    private const string SeenOffKey = "L23_SeenOff", LossesKey = "L23_Losses";

    private static readonly string[] taunts = { "Take your time.", "Are you coming?", "I can wait.", "Is that your top speed?" };
    private static readonly string[] slowLines = { "So... tired...", "Must... save... energy...", "Why... are we... slow..." };
    private static readonly string[] lossLines = { "The robot won. By one step.", "He waited for you. And still won.", "Second place. Out of two." };
    private const string ClueLine = "He runs on YOUR battery.";

    private enum State { Ready, Running, Lost, Done }
    private State state = State.Ready;

    private RectTransform canvasRect, world, runner, robot, finish;
    private RawImage runnerPicture, robotPicture;
    private Text distanceText, info, speech;
    private readonly RectTransform[] marks = new RectTransform[6];
    private readonly Text[] markTexts = new Text[6];

    private float at, speed, robotAt, robotSpeed, stumbleUntil, nextCheck, nextTaunt, infoUntil, lostAt, slow;
    private int lastSide, taunt; // -1 left, 1 right
    private bool saver, trusted, dashing;

#if UNITY_EDITOR
    public static int testSaver = -1; // Lets an Editor test race
    public float TestAt => at;
    public float TestRobotAt => robotAt;
    public void TestTap(int side) => Tap(side);
#endif

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Build();
        CheckPhone();
        Draw();
    }

    // ---------------------------------------------------------------- the real battery saver

    private void CheckPhone()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.25f;

        // A phone that always saves battery must not win by accident, so it counts only after it was seen off once
        int mode = ReadSaver();
        if (mode == 0 && !trusted)
        {
            trusted = true;
            PlayerPrefs.SetInt(SeenOffKey, 1);
        }
        else if (!trusted) trusted = mode < 0 || PlayerPrefs.GetInt(SeenOffKey, 0) == 1;

        bool now = mode != 0 && trusted; // A phone that can't tell counts as on, so nobody gets stuck here
        if (now && !saver)
        {
            taunt = 0;
            nextTaunt = 0f;
            Sfx.Play("flip");
        }
        saver = now;
    }

    private static int ReadSaver()
    {
#if UNITY_EDITOR
        if (testSaver >= 0) return testSaver;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.cKey.isPressed) return 1;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        return AndroidBridge.BatterySaver();
#else
        return 0;
#endif
    }

    // ---------------------------------------------------------------- building

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Race", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();
        float width = canvasRect.rect.width;

        Image back = GameUI.Box("Night", canvasRect, Vector2.zero, Vector2.zero, new Color32(38, 34, 58, 255));
        GameUI.Fill(back.gameObject, canvasRect);
        world = GameUI.Place(new GameObject("Track"), canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), Vector2.zero);

        GameUI.Box("Lanes", world, new Vector2(0f, -10f), new Vector2(width, 440f), new Color32(158, 62, 48, 255));
        for (int i = 0; i < 3; i++) GameUI.Box("Line", world, new Vector2(0f, 210f - 220f * i), new Vector2(width, 8f), GameUI.Cream);
        for (int i = 0; i < marks.Length; i++)
        {
            marks[i] = GameUI.Box("Mark", world, Vector2.zero, new Vector2(6f, 440f), new Color(1f, 1f, 1f, 0.22f)).rectTransform;
            markTexts[i] = GameUI.Label("", marks[i], new Vector2(0f, -250f), new Vector2(160f, 50f), 30, GameUI.Teeth);
        }
        finish = GameUI.Place(new GameObject("Finish"), world, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 11; y++) GameUI.Box("Check", finish, new Vector2(20f + x * 40f, 190f - y * 40f), new Vector2(40f, 40f), (x + y) % 2 == 0 ? GameUI.Cream : GameUI.Ink);

        robotPicture = GameUI.Picture("robot_a", world, Vector2.zero, new Vector2(168f, 204f));
        robot = robotPicture.rectTransform;
        runnerPicture = GameUI.Picture("runner_a", world, Vector2.zero, new Vector2(132f, 150f));
        runner = runnerPicture.rectTransform;
        speech = GameUI.Label("", world, Vector2.zero, new Vector2(520f, 60f), 36, GameUI.Cream);
        Outlined(speech);

        Text title = GameUI.Label("BEAT THE ROBOT", canvasRect, Vector2.zero, new Vector2(620f, 90f), 56, GameUI.Cream);
        FromTop(title.rectTransform, 215f);
        distanceText = GameUI.Label("", canvasRect, Vector2.zero, new Vector2(620f, 60f), 40, GameUI.Yellow);
        FromTop(distanceText.rectTransform, 295f);
        info = GameUI.Label("TAP LEFT, RIGHT, LEFT, RIGHT", world, new Vector2(0f, -330f), new Vector2(960f, 70f), 42, GameUI.Yellow);

        Pad("LEFT", -1);
        Pad("RIGHT", 1);
    }

    /// <summary>Reacts when the finger lands, not when it leaves. That matters when tapping fast with two thumbs.</summary>
    private void Pad(string text, int side)
    {
        Image pad = GameUI.Box(text, canvasRect, Vector2.zero, new Vector2(480f, 260f), GameUI.Ink, true);
        pad.rectTransform.anchorMin = pad.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        pad.rectTransform.anchoredPosition = new Vector2(side * 260f, 250f);
        GameUI.Box("Face", pad.transform, Vector2.zero, new Vector2(466f, 246f), side < 0 ? GameUI.Red : GameUI.Yellow);
        GameUI.Label(text, pad.transform, Vector2.zero, new Vector2(420f, 120f), 72, side < 0 ? GameUI.Cream : GameUI.Ink);
        pad.gameObject.AddComponent<PressSquash>();
        pad.gameObject.AddComponent<TouchPad>().onDown = () => Tap(side);
        GameUI.BlockTaps(pad.rectTransform);
    }

    // ---------------------------------------------------------------- the race

    private void Tap(int side)
    {
        if (GameUI.PopupOpen || AdsManager.IsShowing || Time.time < stumbleUntil) return;
        if (state == State.Ready)
        {
            state = State.Running;
            info.text = "";
            Sfx.Play("whoosh");
        }
        if (state != State.Running) return;

        if (side == lastSide)
        {
            speed *= 0.4f;
            stumbleUntil = Time.time + 0.35f;
            info.text = side < 0 ? "RIGHT. The other right." : "LEFT. The other left.";
            infoUntil = Time.time + 1.2f;
            Sfx.Play("fall", 0.5f);
            lastSide = 0;
            return;
        }
        lastSide = side;
        speed = Mathf.Min(topSpeed, speed + pushPerTap);
        Sfx.Play("click", 0.35f);
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        if (!GameUI.PopupOpen && !AdsManager.IsShowing)
        {
            if (state == State.Ready || state == State.Running) CheckPhone();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.leftArrowKey.wasPressedThisFrame) Tap(-1);
            if (Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame) Tap(1);
#endif
            if (state == State.Running) Race(dt);
            else if (state == State.Lost && Time.time > lostAt + 0.9f) Die();
        }
        Draw();
    }

    private void Race(float dt)
    {
        speed = Mathf.Max(0f, speed - speed * slowdown * dt);
        at += speed * dt;

        float before = robotAt;
        if (saver)
        {
            dashing = false;
            robotAt += speed * 0.2f * dt; // Slower than any player, so even a slow one wins now
            slow = Mathf.MoveTowards(slow, 1f, dt * 2f);
        }
        else
        {
            slow = Mathf.MoveTowards(slow, 0f, dt * 2f);
            if (at >= DashFrom) dashing = true;
            if (dashing) robotAt += 34f * dt;
            else robotAt = Mathf.MoveTowards(robotAt, Mathf.Max(robotAt, Mathf.Min(WaitsAt, at + robotLead)), 14f * dt);
            if (robotAt < Track) at = Mathf.Min(at, Track - 0.6f); // One step short, every time
        }
        robotSpeed = (robotAt - before) / Mathf.Max(dt, 0.001f);

        if (!saver && robotAt >= Track) Lose();
        else if (at >= Track)
        {
            state = State.Done;
            if (GameManager.Instance != null) GameManager.Instance.WinLevel();
        }
        Talk();
    }

    private void Talk()
    {
        if (saver ? Time.time < nextTaunt : robotAt < WaitsAt || dashing || Time.time < nextTaunt) return;
        string[] lines = saver ? slowLines : taunts;
        speech.text = lines[taunt++ % lines.Length];
        nextTaunt = Time.time + 2.5f;
    }

    private void Lose()
    {
        state = State.Lost;
        lostAt = Time.time;
        robotAt = Track + 1.5f;
        robotSpeed = speed = 0f;
        speech.text = "HA. HA. HA.";
        Sfx.Play("fail");
    }

    private void Die()
    {
        state = State.Done;
        int count = PlayerPrefs.GetInt(LossesKey, 0) + 1;
        PlayerPrefs.SetInt(LossesKey, count);
        if (GameManager.Instance != null) GameManager.Instance.GameOver(count % 3 == 0 ? ClueLine : lossLines[UnityEngine.Random.Range(0, lossLines.Length)]);
    }

    // ---------------------------------------------------------------- drawing

    private void Draw()
    {
        float now = Time.time;
        runner.anchoredPosition = new Vector2(PlayerX, -95f + Mathf.Abs(Mathf.Sin(at * 1.6f)) * 16f * Mathf.Clamp01(speed));
        runnerPicture.texture = GameUI.Tex(speed > 0.3f && Mathf.Repeat(at * 0.5f, 1f) > 0.5f ? "runner_b" : "runner_a");
        runner.localRotation = Quaternion.Euler(0f, 0f, now < stumbleUntil ? -38f : -speed * 0.8f);

        float robotX = X(robotAt);
        bool winner = state == State.Lost;
        robot.anchoredPosition = new Vector2(robotX, 125f + (winner ? Mathf.Abs(Mathf.Sin(now * 9f)) * 40f : Mathf.Abs(Mathf.Sin(robotAt * 1.4f)) * 12f * Mathf.Clamp01(robotSpeed) * (1f - slow)));
        robotPicture.texture = GameUI.Tex(slow > 0.5f ? "robot_slow" : robotSpeed > 0.3f && Mathf.Repeat(robotAt * 0.5f, 1f) > 0.5f ? "robot_b" : "robot_a");
        robot.localRotation = Quaternion.Euler(0f, 0f, slow * (-9f + Mathf.Sin(now * 2f) * 3f));

        // Its words stay on the screen, also when it is far behind
        speech.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(robotX, -270f, 270f), 275f);
        if (state == State.Running && !saver && robotAt < WaitsAt) speech.text = "";

        finish.anchoredPosition = new Vector2(X(Track), 0f);
        int first = Mathf.Max(0, Mathf.FloorToInt((at - 6f) / 5f));
        for (int i = 0; i < marks.Length; i++)
        {
            int metres = (first + i) * 5;
            marks[i].gameObject.SetActive(metres < Track);
            marks[i].anchoredPosition = new Vector2(X(metres), -10f);
            markTexts[i].text = metres % 10 == 0 ? metres + " M" : "";
        }

        distanceText.text = Mathf.CeilToInt(Mathf.Max(0f, Track - at)) + " M TO GO";
        if (state == State.Running && now > infoUntil) info.text = "";
    }

    private float X(float metres) => PlayerX + (metres - at) * Metre;

    private static void Outlined(Text label)
    {
        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = GameUI.Ink;
        outline.effectDistance = new Vector2(4f, -4f);
    }

    private static void FromTop(RectTransform rect, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -distance);
    }
}
