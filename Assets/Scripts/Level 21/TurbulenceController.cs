using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Hold to climb, let go to sink, through a gorge that keeps getting narrower. The storm at the end can't be flown
/// through: the real phone has to be switched to airplane mode. The only clues are the crossed out phone on the
/// cabin sign and, after a few crashes in the storm, one of the death messages.
/// Everything visible is built here in code.
/// In the Editor and in test builds, hold Space to climb and C for airplane mode.
/// </summary>
public class TurbulenceController : MonoBehaviour
{
    [Header("Difficulty")]
    public float startSpeed = 360f;
    public float extraSpeed = 110f;
    public float climb = 1500f;
    public float sink = 1350f;
    public float topVertical = 620f;
    public float gustForce = 700f;
    public float gapBonus = 0f; // Added to every gap. Above 0 is easier

    private const float StormAt = 10200f, StormLimit = 9f, PlaneX = -300f;
    private const string SeenOffKey = "L21_SeenOff", StormDeathsKey = "L21_StormDeaths";

    // Distance, middle of the gorge, gap
    private static readonly Vector3[] course =
    {
        new Vector3(0, 0, 640), new Vector3(900, 0, 600), new Vector3(1500, 130, 540), new Vector3(2200, -150, 510), new Vector3(2900, 160, 480),
        new Vector3(3500, -60, 460), new Vector3(4200, -200, 450), new Vector3(4900, 40, 430), new Vector3(5500, 190, 420), new Vector3(6200, -60, 410),
        new Vector3(6800, 80, 400), new Vector3(7400, -170, 390), new Vector3(8100, 50, 380), new Vector3(8700, 180, 370), new Vector3(9400, -40, 350),
        new Vector3(10000, 0, 380), new Vector3(10300, 0, 460),
    };
    private static readonly Vector2[] gusts = { new Vector2(2600, 1), new Vector2(4500, -1), new Vector2(6500, 1), new Vector2(7800, -1), new Vector2(9100, 1) };

    private static readonly string[] crashLines = { "The mountain did not move. You did.", "You had one job. UP or DOWN.", "Gravity says hi.", "The passengers want their money back.", "That was a mountain. They are quite big." };
    private static readonly string[] stormLines = { "The storm always wins.", "So close to the airport.", "Nobody flies through that. Nobody." };
    private const string PhoneLine = "Your phone killed everyone on board.";

    private enum State { Ready, Flying, Calm, Crashed, Done }
    private State state = State.Ready;

    private RectTransform canvasRect, world, plane, signs;
    private GorgeGraphic gorge;
    private Image sky, flash;
    private Text distanceText, talk;
    private readonly RectTransform[] clouds = new RectTransform[5];
    private readonly RectTransform[] streaks = new RectTransform[26];
    private readonly RectTransform[] bits = new RectTransform[14];
    private AudioSource engine;

    private float distance, height, speedY, storm, stormTime, calmTime, crashTime, nextFlash, nextCheck, wind;
    private bool airplaneMode, trusted;
    private string reason;

#if UNITY_EDITOR
    public static int testHold = -1, testAirplane = -1; // Lets an Editor test fly the plane
    public float TestDistance => distance;
    public float TestHeight => height;
    public float TestSpeed => speedY;
#endif

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Build();
        CheckPhone();
        Draw();
    }

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Flight", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        sky = GameUI.Box("Sky", canvasRect, Vector2.zero, Vector2.zero, Color.white);
        GameUI.Fill(sky.gameObject, canvasRect);
        world = GameUI.Place(new GameObject("World"), canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), Vector2.zero);

        for (int i = 0; i < clouds.Length; i++) clouds[i] = GameUI.Picture("cloud", world, Vector2.zero, new Vector2(260f, 130f) * (0.7f + 0.15f * i)).rectTransform;

        GameObject rocks = new GameObject("Gorge");
        gorge = rocks.AddComponent<GorgeGraphic>();
        gorge.raycastTarget = false;
        GameUI.Place(rocks, world, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(canvasRect.rect.width, canvasRect.rect.height + 200f));
        gorge.edge = Edge;

        for (int i = 0; i < streaks.Length; i++) streaks[i] = GameUI.Box("Wind", world, Vector2.zero, new Vector2(110f, 6f), new Color(1f, 1f, 1f, 0.5f)).rectTransform;
        plane = GameUI.Picture("plane", world, Vector2.zero, new Vector2(192f, 104f)).rectTransform;
        for (int i = 0; i < bits.Length; i++)
        {
            bits[i] = GameUI.Box("Bit", world, Vector2.zero, new Vector2(22f, 22f), i % 3 == 0 ? GameUI.Red : i % 3 == 1 ? GameUI.Yellow : GameUI.Cream).rectTransform;
            bits[i].gameObject.SetActive(false);
        }

        flash = GameUI.Box("Lightning", canvasRect, Vector2.zero, Vector2.zero, Color.clear);
        GameUI.Fill(flash.gameObject, canvasRect);

        Text title = GameUI.Label("LAND THE PLANE", canvasRect, Vector2.zero, new Vector2(620f, 90f), 56, GameUI.Cream);
        FromTop(title.rectTransform, 215f);
        Outlined(title);
        signs = GameUI.Picture("cabin_signs", canvasRect, Vector2.zero, new Vector2(336f, 120f)).rectTransform;
        FromTop(signs, 325f);
        distanceText = GameUI.Label("", canvasRect, Vector2.zero, new Vector2(620f, 60f), 40, GameUI.Yellow);
        FromTop(distanceText.rectTransform, 425f);
        Outlined(distanceText);
        talk = GameUI.Label("", world, new Vector2(0f, -200f), new Vector2(900f, 130f), 52, GameUI.Cream);
        Outlined(talk);

        engine = gameObject.AddComponent<AudioSource>();
        engine.clip = Resources.Load<AudioClip>("Sfx/engine");
        engine.loop = true;
        engine.volume = 0.22f;
        if (engine.clip != null) engine.Play();
    }

    // ---------------------------------------------------------------- the real airplane mode

    private void CheckPhone()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.2f;

        // A phone that is always in airplane mode must not win by accident, so it counts only after it was seen off once
        int mode = ReadAirplaneMode();
        if (mode == 0 && !trusted)
        {
            trusted = true;
            PlayerPrefs.SetInt(SeenOffKey, 1);
        }
        else if (!trusted) trusted = mode < 0 || PlayerPrefs.GetInt(SeenOffKey, 0) == 1;
        airplaneMode = mode != 0 && trusted; // A phone that can't tell counts as on, so nobody gets stuck here
    }

    private static int ReadAirplaneMode()
    {
#if UNITY_EDITOR
        if (testAirplane >= 0) return testAirplane;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.cKey.isPressed) return 1;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        return AndroidBridge.AirplaneMode();
#else
        return 0;
#endif
    }

    // Opening the quick settings covers the game. The plane waits, otherwise nobody could reach the switch in time
    private void OnApplicationFocus(bool focused)
    {
#if !UNITY_EDITOR
        if (!focused) Hold();
#endif
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Hold();
    }

    private void Hold()
    {
        if (state != State.Flying) return;
        state = State.Ready;
        speedY = 0f;
    }

    // ---------------------------------------------------------------- flying

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        if (GameUI.PopupOpen || AdsManager.IsShowing) Hold();
        else
        {
            if (state == State.Ready || state == State.Flying) CheckPhone();
            if (airplaneMode && distance >= StormAt && (state == State.Flying || state == State.Ready)) ClearSky();
            if (state == State.Ready && Pressed(true)) state = State.Flying;
            if (state == State.Flying) Fly(dt);
            else if (state == State.Calm) Land(dt);
            else if (state == State.Crashed && Time.time > crashTime + 0.55f) Die();
        }
        Draw();
    }

    private static bool Pressed(bool now)
    {
#if UNITY_EDITOR
        if (testHold >= 0) return testHold == 1;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed) return true;
#endif
        if (Pointer.current == null || GameUI.IsPointerOverUI()) return false;
        return now ? Pointer.current.press.wasPressedThisFrame : Pointer.current.press.isPressed;
    }

    private void Fly(float dt)
    {
        float speed = startSpeed + extraSpeed * Mathf.Clamp01(distance / 9000f);
        float push = Pressed(false) ? climb : -sink;

        wind = 0f;
        foreach (Vector2 gust in gusts)
            if (distance >= gust.x && distance < gust.x + speed * 0.3f) wind = gust.y * gustForce;

        if (distance >= StormAt && !airplaneMode)
        {
            stormTime += dt;
            storm = Mathf.Clamp01(stormTime / 2f);
            // Starts as something that feels possible and ends far stronger than the plane
            float force = Mathf.Lerp(500f, 5200f, Mathf.Clamp01((stormTime - 1f) / 4.5f));
            wind = force * Mathf.Sign(Mathf.Sin(stormTime * 5.3f) + 0.6f * Mathf.Sin(stormTime * 11.9f));
            if (stormTime > StormLimit) { Lightning(0.5f); Crash(); return; }
            if (Time.time > nextFlash)
            {
                nextFlash = Time.time + Random.Range(1.4f, 2.4f);
                Lightning(0.3f);
            }
        }

        float limit = topVertical * (1f + storm);
        speedY = Mathf.Clamp(speedY + (push + wind) * dt, -limit, limit);
        height += speedY * dt;
        distance += speed * dt;

        for (int i = -1; i <= 1; i++)
        {
            Edge(PlaneX + i * 60f, out float bottom, out float top);
            if (height + 24f > top || height - 24f < bottom) { Crash(); return; }
        }
    }

    /// <summary>Lower and upper rock edge at a position on the screen, from its middle.</summary>
    private void Edge(float x, out float bottom, out float top)
    {
        float at = Mathf.Max(0f, distance + x - PlaneX);
        Vector3 to = course[course.Length - 1], from = to;
        for (int i = 1; i < course.Length; i++)
            if (at < course[i].x) { from = course[i - 1]; to = course[i]; break; }
        float t = to.x > from.x ? Mathf.SmoothStep(0f, 1f, (at - from.x) / (to.x - from.x)) : 1f;
        float middle = Mathf.Lerp(from.y, to.y, t), half = (Mathf.Lerp(from.z, to.z, t) + gapBonus) * 0.5f + calmTime * 260f;
        bottom = middle - half;
        top = middle + half;
    }

    private void Lightning(float strength)
    {
        flash.color = new Color(1f, 1f, 1f, strength);
        Sfx.Play("thunder", 0.8f);
        AndroidBridge.Vibrate(60, 160);
    }

    private void Crash()
    {
        bool inStorm = stormTime > 0f;
        if (inStorm)
        {
            int count = PlayerPrefs.GetInt(StormDeathsKey, 0) + 1;
            PlayerPrefs.SetInt(StormDeathsKey, count);
            reason = count >= 3 && count % 3 == 0 ? PhoneLine : stormLines[(count - 1) % stormLines.Length];
        }
        else reason = crashLines[Random.Range(0, crashLines.Length)];

        state = State.Crashed;
        crashTime = Time.time;
        engine.Stop();
        Sfx.Play("slam");
        plane.gameObject.SetActive(false);
        foreach (RectTransform bit in bits) bit.gameObject.SetActive(true);
    }

    private void Die()
    {
        state = State.Done;
        if (GameManager.Instance != null) GameManager.Instance.GameOver(reason);
    }

    private void ClearSky()
    {
        state = State.Calm;
        wind = 0f;
        Sfx.Play("ding");
    }

    private void Land(float dt)
    {
        calmTime += dt;
        storm = Mathf.MoveTowards(storm, 0f, dt * 1.2f);
        speedY = Mathf.MoveTowards(speedY, 0f, dt * 2500f);
        height = Mathf.Lerp(height + speedY * dt, 0f, dt * 2f);
        distance += (startSpeed + extraSpeed) * dt;
        if (calmTime < 2.4f) return;
        state = State.Done;
        if (GameManager.Instance != null) GameManager.Instance.WinLevel();
    }

    // ---------------------------------------------------------------- drawing

    private static readonly Color32 morning = new Color32(96, 140, 190, 255), stormy = new Color32(30, 30, 48, 255), sunny = new Color32(130, 196, 232, 255);

    private void Draw()
    {
        float calm = Mathf.Clamp01(calmTime), shake = state == State.Flying ? storm * 9f : 0f, now = Time.time;
        // The sky already darkens on the way to the storm
        float dark = Mathf.Max(storm, Mathf.Clamp01((distance - 7000f) / 3200f) * 0.6f * (1f - calm));
        sky.color = Color.Lerp(Color.Lerp(morning, stormy, dark), sunny, calm);
        flash.color = Color.Lerp(flash.color, Color.clear, Time.deltaTime * 5f);
        gorge.shade = 1f - dark * 0.45f;
        gorge.SetVerticesDirty();

        world.anchoredPosition = new Vector2(0f, -90f) + new Vector2(Mathf.Sin(now * 47f), Mathf.Sin(now * 53f)) * shake;
        plane.anchoredPosition = new Vector2(PlaneX, height + (state == State.Ready ? Mathf.Sin(now * 3f) * 6f : 0f));
        plane.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(speedY * 0.035f, -28f, 28f));

        float width = canvasRect.rect.width + 400f;
        for (int i = 0; i < clouds.Length; i++)
            clouds[i].anchoredPosition = new Vector2(width * 0.5f - Mathf.Repeat(distance * (0.25f + 0.06f * i) + i * 330f, width), -210f + i * 110f);

        // Wind: slanted lines that show which way it pushes
        for (int i = 0; i < streaks.Length; i++)
        {
            bool show = wind != 0f && (state == State.Flying) && i < (storm > 0f ? streaks.Length : 12);
            streaks[i].gameObject.SetActive(show);
            if (!show) continue;
            float along = Mathf.Repeat(now * 1.7f + i * 0.381f, 1f);
            streaks[i].anchoredPosition = new Vector2(-520f + Mathf.Repeat(i * 173f, 1040f), Mathf.Lerp(-330f, 330f, wind > 0f ? along : 1f - along));
            streaks[i].localRotation = Quaternion.Euler(0f, 0f, wind > 0f ? 105f : 75f);
        }

        if (state == State.Crashed || (state == State.Done && crashTime > 0f))
        {
            float t = Mathf.Min(now - crashTime, 0.8f);
            for (int i = 0; i < bits.Length; i++)
            {
                float angle = i * 2.4f;
                bits[i].anchoredPosition = new Vector2(PlaneX, height) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (300f + i * 22f) * t + new Vector2(0f, -600f * t * t);
                bits[i].localScale = Vector3.one * Mathf.Clamp01(1.2f - t * 1.4f);
            }
        }

        // Never arrives while the storm is there: the last kilometre just gets longer
        float left = (StormAt - distance) / 1000f * 4f + 1f;
        if (distance >= StormAt) left = 1f / (1f + stormTime * 0.35f);
        distanceText.text = calmTime > 0f ? "LANDED. SOMEHOW." : left.ToString(left < 1f ? "0.00" : "0", System.Globalization.CultureInfo.InvariantCulture) + " KM TO THE AIRPORT";
        talk.text = state == State.Ready ? "HOLD TO CLIMB\nLET GO TO SINK" : "";
    }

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

/// <summary>Draws the rock above and below the gorge as pixel columns.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class GorgeGraphic : MaskableGraphic
{
    public delegate void EdgeAt(float x, out float bottom, out float top);
    public EdgeAt edge;
    public float shade = 1f;

    private const float Column = 30f, Step = 8f;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (edge == null) return;
        Rect rect = rectTransform.rect;
        Color32 rock = Shade(58, 48, 66), inner = Shade(44, 36, 52), rim = Shade(196, 188, 176);
        for (float x = rect.xMin; x < rect.xMax; x += Column)
        {
            edge(x + Column * 0.5f, out float bottom, out float top);
            bottom = Mathf.Round(bottom / Step) * Step;
            top = Mathf.Round(top / Step) * Step;
            Quad(mesh, x, rect.yMin, bottom - 70f, inner);
            Quad(mesh, x, bottom - 70f, bottom - 14f, rock);
            Quad(mesh, x, bottom - 14f, bottom, rim);
            Quad(mesh, x, top, top + 14f, rim);
            Quad(mesh, x, top + 14f, top + 70f, rock);
            Quad(mesh, x, top + 70f, rect.yMax, inner);
        }
    }

    private Color32 Shade(byte r, byte g, byte b) => new Color32((byte)(r * shade), (byte)(g * shade), (byte)(b * shade), 255);

    private static void Quad(VertexHelper mesh, float x, float low, float high, Color32 color)
    {
        if (high <= low) return;
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(x, low), color, Vector4.zero);
        mesh.AddVert(new Vector3(x, high), color, Vector4.zero);
        mesh.AddVert(new Vector3(x + Column, high), color, Vector4.zero);
        mesh.AddVert(new Vector3(x + Column, low), color, Vector4.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
