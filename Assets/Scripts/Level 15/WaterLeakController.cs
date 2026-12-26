using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The phone is full of water and it runs out through a hole exactly where the real charging port is.
/// Plugging in a charger closes the hole and wins. Everything visible is built here in code.
/// In the Editor and in test builds, hold C instead of plugging in a charger.
/// </summary>
public class WaterLeakController : MonoBehaviour
{
    [Header("Old visuals, switched off")]
    public Image waterImage;
    public ParticleSystem leakBubbles;

    [Header("Game Rules")]
    public float secondsUntilEmpty = 40f; // Long enough to go and find a charger

    private static readonly string[] pokeLines =
    {
        "Nice finger. Wrong shape.", "Your thumb is not waterproof.", "It needs something that fits.", "Stop poking it. It's shy."
    };

    private const float PortHeight = 75f; // Middle of the hole, from the bottom edge of the screen

    private RectTransform canvasRect, plug;
    private WaterSurface water;
    private Text amount, talk;
    private AudioSource pour;
    private readonly List<Streak> streaks = new List<Streak>();

    private float left = 1f;          // Water left, 0 to 1
    private float flow = 1f;          // How strongly it runs out right now, 0 to 1
    private float pluggedTime, nextCheck, talkUntil;
    private bool plugged, finished;
    private bool waitForUnplug;       // Was already charging when the level began
    private int poke;

    private class Streak
    {
        public RectTransform rect;
        public Image image;
        public Vector2 position;
        public float speed;
    }

    private void Start()
    {
        if (waterImage != null) waterImage.gameObject.SetActive(false);
        if (leakBubbles != null) leakBubbles.gameObject.SetActive(false);
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;

        Build();

        // Someone who dies here, plugs in and restarts has understood it. Only a player who
        // happens to be charging on the very first try must take the cable out once.
        plugged = IsPluggedIn();
        waitForUnplug = plugged && PlayerPrefs.GetInt("Deaths_L15", 0) == 0;
        if (waitForUnplug)
        {
            plugged = false;
            Say("Something is already stuck in there. Take it out first.", 6f);
        }
    }

    private void Build()
    {
        Canvas canvas = GameUI.NewCanvas("Water", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        water = new GameObject("WaterSurface").AddComponent<WaterSurface>();
        water.raycastTarget = false;
        GameUI.Fill(water.gameObject, canvas.transform);

        for (int i = 0; i < 90; i++)
        {
            Image image = GameUI.Box("Streak", canvas.transform, Vector2.zero, new Vector2(10f, 40f), Color.white);
            Streak streak = new Streak { rect = image.rectTransform, image = image };
            streak.rect.anchorMin = streak.rect.anchorMax = new Vector2(0.5f, 0f);
            Respawn(streak);
            streaks.Add(streak);
        }

        RectTransform port = GameUI.Picture("port", canvas.transform, Vector2.zero, new Vector2(280f, 100f)).rectTransform;
        port.anchorMin = port.anchorMax = new Vector2(0.5f, 0f);
        port.anchoredPosition = new Vector2(0f, PortHeight);

        plug = GameUI.Picture("plug", canvas.transform, Vector2.zero, new Vector2(280f, 450f)).rectTransform;
        plug.anchorMin = plug.anchorMax = new Vector2(0.5f, 0f);
        plug.anchoredPosition = new Vector2(0f, -300f);

        Text title = Outlined("STOP THE WATER\nFROM LEAKING", canvas.transform, 74, GameUI.Cream, new Vector2(900f, 200f));
        FromTop(title, 420f);
        amount = Outlined("", canvas.transform, 46, GameUI.Yellow, new Vector2(900f, 70f));
        FromTop(amount, 560f);
        talk = Outlined("", canvas.transform, 42, GameUI.Cream, new Vector2(900f, 120f));
        talk.rectTransform.anchorMin = talk.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        talk.rectTransform.anchoredPosition = new Vector2(0f, 330f);

        pour = gameObject.AddComponent<AudioSource>();
        pour.clip = Resources.Load<AudioClip>("Sfx/water");
        pour.loop = true;
        pour.volume = 0.5f;
        if (pour.clip != null) pour.Play();
    }

    private void Update()
    {
        bool over = finished || (GameManager.Instance != null && GameManager.Instance.isGameOver);

        if (!over && !GameUI.PopupOpen)
        {
            CheckPlug();
            if (plugged)
            {
                pluggedTime += Time.deltaTime;
                if (pluggedTime >= 1.3f)
                {
                    finished = true;
                    if (GameManager.Instance != null) GameManager.Instance.WinLevel();
                }
            }
            else
            {
                left = Mathf.Max(0f, left - Time.deltaTime / secondsUntilEmpty);
                Poke();
                if (left <= 0f)
                {
                    finished = true;
                    if (GameManager.Instance != null) GameManager.Instance.GameOver("The water completely leaked out! You completely failed to stop the leak.");
                }
            }
        }

        flow = Mathf.MoveTowards(flow, plugged || left <= 0f ? 0f : 1f, Time.deltaTime * 5f);
        pour.volume = 0.5f * flow;
        plug.anchoredPosition = Vector2.Lerp(plug.anchoredPosition, new Vector2(0f, plugged ? -100f : -300f), 1f - Mathf.Exp(-16f * Time.deltaTime));
        water.Set(left, flow);
        MoveStreaks();
        amount.text = "Water left: " + Mathf.CeilToInt(left * 100f) + "%";
        if (Time.time > talkUntil) talk.text = "";
    }

    private void CheckPlug()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.15f;

        bool now = IsPluggedIn();
        if (waitForUnplug)
        {
            if (now) return;
            waitForUnplug = false;
            Say("Better. Now stop the leak.", 3f);
        }
        if (now && !plugged)
        {
            Sfx.Play("slam");
            AndroidBridge.Vibrate(60, 220);
        }
        if (!now) pluggedTime = 0f;
        plugged = now;
    }

    private static bool IsPluggedIn()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (AndroidBridge.IsPluggedIn()) return true;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        return Keyboard.current != null && Keyboard.current.cKey.isPressed;
#else
        return false;
#endif
    }

    // Holding a finger on the hole does nothing, but it gets a comment
    private void Poke()
    {
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame || GameUI.IsPointerOverUI()) return;
        Vector2 point = Pointer.current.position.ReadValue() * (canvasRect.rect.width / Screen.width);
        if (point.y > 330f || Mathf.Abs(point.x - canvasRect.rect.width * 0.5f) > 260f) return;
        Say(pokeLines[poke++ % pokeLines.Length], 2.2f);
        Sfx.Play("click");
    }

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    // ---------------------------------------------------------------- water being pulled into the hole

    private void Respawn(Streak streak)
    {
        float top = Mathf.Max(260f, left * SurfaceTop() * 0.75f);
        streak.position = new Vector2(Random.Range(-0.5f, 0.5f) * canvasRect.rect.width, Random.Range(180f, top));
        streak.speed = Random.Range(0.7f, 1.3f);
    }

    private float SurfaceTop() => canvasRect.rect.height * WaterSurface.FullHeight;

    private void MoveStreaks()
    {
        float reach = canvasRect.rect.height * 0.6f;
        foreach (Streak streak in streaks)
        {
            Vector2 toHole = new Vector2(0f, PortHeight) - streak.position;
            float distance = toHole.magnitude;
            Vector2 direction = toHole / Mathf.Max(1f, distance);
            // Swirl a little on the way, faster the closer it gets
            Vector2 swirl = new Vector2(-direction.y, direction.x) * 0.35f * Mathf.Clamp01(distance / 500f);
            float speed = streak.speed * Mathf.Lerp(1500f, 160f, Mathf.Clamp01(distance / reach));
            Vector2 step = (direction + swirl) * speed * flow * Time.deltaTime;
            streak.position += step;
            if (distance < 45f || step.magnitude > distance) Respawn(streak);

            float near = 1f - Mathf.Clamp01(distance / reach);
            bool wet = streak.position.y < left * SurfaceTop() - 20f;
            streak.rect.anchoredPosition = streak.position;
            streak.rect.sizeDelta = new Vector2(Mathf.Lerp(8f, 13f, near), Mathf.Lerp(14f, 110f, near * near));
            streak.rect.localRotation = Quaternion.FromToRotation(Vector3.up, direction + swirl);
            streak.image.color = new Color(0.8f, 0.95f, 1f, wet ? flow * Mathf.Lerp(0.05f, 0.9f, near) : 0f);
        }
    }

    // ---------------------------------------------------------------- text

    private static Text Outlined(string text, Transform parent, int size, Color color, Vector2 box)
    {
        Text label = GameUI.Label(text, parent, Vector2.zero, box, size, color);
        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = GameUI.Ink;
        outline.effectDistance = new Vector2(4f, -4f);
        return label;
    }

    private static void FromTop(Text label, float distance)
    {
        label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        label.rectTransform.anchoredPosition = new Vector2(0f, -distance);
    }
}

/// <summary>Flat water with a moving wave on top and a whirlpool dent over the hole when it gets low.</summary>
[RequireComponent(typeof(CanvasRenderer))] // Without it nothing is drawn
public class WaterSurface : MaskableGraphic
{
    public const float FullHeight = 0.93f; // Of the screen, when nothing has leaked yet

    private static readonly Color32 Deep = new Color32(18, 62, 150, 255);
    private static readonly Color32 Shallow = new Color32(42, 128, 220, 255);
    private static readonly Color32 Back = new Color32(28, 90, 180, 255);
    private static readonly Color32 Foam = new Color32(196, 236, 255, 255);

    private float level = 1f, pull = 1f;

    public void Set(float newLevel, float newPull)
    {
        level = newLevel;
        pull = newPull;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (level <= 0f) return;
        Strip(mesh, 22f, 1.3f, 2.4f, Back, Deep);
        Strip(mesh, 0f, -1.9f, 0f, Foam, Foam);
        Strip(mesh, -12f, -1.9f, 0f, Shallow, Deep);
    }

    private void Strip(VertexHelper mesh, float lift, float speed, float phase, Color32 top, Color32 bottom)
    {
        Rect r = rectTransform.rect;
        const int columns = 54;
        float surface = r.height * FullHeight * level, wave = Mathf.Min(16f, surface * 0.2f), time = Time.time;
        for (int i = 0; i <= columns; i++)
        {
            float x = r.width * i / columns, side = (x - r.width * 0.5f) / 170f;
            float y = surface + lift + Mathf.Sin(x * 0.011f + time * speed + phase) * wave + Mathf.Sin(x * 0.023f - time * speed * 0.7f) * wave * 0.4f;
            // The closer the surface comes to the hole, the deeper the dent
            y -= pull * Mathf.Exp(-side * side) * Mathf.Clamp01(1f - surface / 700f) * surface * 0.55f;
            y = Mathf.Max(0f, y);
            int v = mesh.currentVertCount;
            mesh.AddVert(new Vector3(r.xMin + x, r.yMin), bottom, Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin + x, r.yMin + y), top, Vector2.zero);
            if (i == 0) continue;
            mesh.AddTriangle(v - 2, v - 1, v + 1);
            mesh.AddTriangle(v - 2, v + 1, v);
        }
    }
}
