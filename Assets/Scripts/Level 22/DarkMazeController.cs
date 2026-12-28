using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// A maze in complete darkness: every wall kills and none can be seen. Turning up the real screen brightness
/// shows them, and then it is an easy walk. The maze is always the same. Everything visible is built here in code.
/// In the Editor and in test builds, hold C for full brightness.
/// </summary>
public class DarkMazeController : MonoBehaviour
{
    public float dragSpeed = 1.1f; // How far the ball moves for every bit the finger moves

    private const int Columns = 5, Rows = 7, MazeNumber = 16; // Another number is another maze
    private const float Cell = 180f, HalfWall = 8f, BallRadius = 20f, TopSpace = 465f;
    private const int DarkBelow = 65, BrightFrom = 90, NeededRise = 12;
    private const string LowestKey = "L22_Lowest", DeathsKey = "L22_DarkDeaths";

    private static readonly string[] switchLines = { "Click. Nothing.", "The bulb is dead.", "Still dead.", "You need a brighter idea." };
    private static readonly string[] darkLines = { "That was a wall.", "Another wall. They are everywhere.", "Have you tried looking?" };
    private const string ClueLine = "The maze is fine. Your screen is too dim for it.";

    private RectTransform canvasRect, field, ball, exit;
    private MazeGraphic walls;
    private Image floor;
    private Text talk;
    private bool[,] wallRight, wallUp;  // To the right of a cell, above a cell
    private readonly List<Vector2> path = new List<Vector2>();

    private int brightness, lowest;
    private float light, nextCheck, talkUntil;
    private int clicks;
    private Vector2 position, lastPointer;
    private bool dragging, finished;

#if UNITY_EDITOR
    public static int testBrightness = -1; // Lets an Editor test play
    public List<Vector2> TestPath => path;
    public Vector2 TestPosition => position;
    public float TestLight => light;
    public bool TestWallsDrawn => walls.gameObject.activeInHierarchy && walls.color.a > 0f;
    public void TestMove(Vector2 step) { if (!finished) Move(step); }
#endif

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = Color.black;
        Canvas canvas = GameUI.NewCanvas("Maze", 5);
        canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();
        Generate();
        Build();

        lowest = PlayerPrefs.GetInt(LowestKey, 101);
        CheckBrightness();
        light = Target();
        Draw();
    }

    // ---------------------------------------------------------------- the real brightness

    private void CheckBrightness()
    {
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.2f;
        brightness = ReadBrightness();
        if (brightness < 0 || brightness >= lowest) return;
        lowest = brightness;
        PlayerPrefs.SetInt(LowestKey, lowest);
    }

    /// <summary>
    /// 0 is total darkness. The brightness has to go UP: a phone that was at full brightness all along
    /// stays dark until it was turned down and up again.
    /// </summary>
    private float Target()
    {
        if (brightness < 0) return 1f; // This phone does not tell us, so nobody gets stuck here
        if (brightness < lowest + NeededRise) return 0f;
        return Mathf.InverseLerp(DarkBelow, BrightFrom, brightness);
    }

    private static int ReadBrightness()
    {
#if UNITY_EDITOR
        if (testBrightness >= 0) return testBrightness;
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.cKey.isPressed) return 100;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
        return AndroidBridge.Brightness();
#else
        return 40;
#endif
    }

    // ---------------------------------------------------------------- the maze

    private static readonly Vector2Int[] sides = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
    private Vector2Int StartCell => Vector2Int.zero;
    private Vector2Int ExitCell => new Vector2Int(Columns - 1, Rows - 1);

    private void Generate()
    {
        Carve();
        List<Vector2Int> way = Solve(StartCell, ExitCell);
        path.Clear();
        foreach (Vector2Int cell in way) path.Add(Middle(cell));
    }

    private void Carve()
    {
        wallRight = new bool[Columns, Rows];
        wallUp = new bool[Columns, Rows];
        System.Random random = new System.Random(MazeNumber); // Same numbers every time, so the same maze
        bool[,] seen = new bool[Columns, Rows];
        for (int x = 0; x < Columns; x++) for (int y = 0; y < Rows; y++) wallRight[x, y] = wallUp[x, y] = true;

        Stack<Vector2Int> stack = new Stack<Vector2Int>();
        stack.Push(StartCell);
        seen[0, 0] = true;
        List<Vector2Int> free = new List<Vector2Int>();
        while (stack.Count > 0)
        {
            Vector2Int cell = stack.Peek();
            free.Clear();
            foreach (Vector2Int side in sides) if (Inside(cell + side) && !seen[cell.x + side.x, cell.y + side.y]) free.Add(side);
            if (free.Count == 0) { stack.Pop(); continue; }
            Vector2Int go = free[random.Next(free.Count)];
            if (go.x != 0) wallRight[Mathf.Min(cell.x, cell.x + go.x), cell.y] = false;
            else wallUp[cell.x, Mathf.Min(cell.y, cell.y + go.y)] = false;
            cell += go;
            seen[cell.x, cell.y] = true;
            stack.Push(cell);
        }
    }

    private List<Vector2Int> Solve(Vector2Int from, Vector2Int to)
    {
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int> { { from, from } };
        Queue<Vector2Int> open = new Queue<Vector2Int>();
        open.Enqueue(from);
        while (open.Count > 0)
        {
            Vector2Int cell = open.Dequeue();
            if (cell == to) break;
            foreach (Vector2Int side in sides)
                if (Open(cell, side) && !cameFrom.ContainsKey(cell + side)) { cameFrom[cell + side] = cell; open.Enqueue(cell + side); }
        }
        List<Vector2Int> result = new List<Vector2Int> { to };
        while (result[result.Count - 1] != from) result.Add(cameFrom[result[result.Count - 1]]);
        result.Reverse();
        return result;
    }

    private bool Inside(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Columns && cell.y < Rows;

    private bool Open(Vector2Int cell, Vector2Int side)
    {
        if (!Inside(cell) || !Inside(cell + side)) return false;
        return side.x != 0 ? !wallRight[Mathf.Min(cell.x, cell.x + side.x), cell.y] : !wallUp[cell.x, Mathf.Min(cell.y, cell.y + side.y)];
    }

    /// <summary>Middle of a cell. The lower left corner of the maze is at 0, 0.</summary>
    private static Vector2 Middle(Vector2Int cell) => new Vector2((cell.x + 0.5f) * Cell, (cell.y + 0.5f) * Cell);

    private bool HitsWall(Vector2 point)
    {
        Vector2Int cell = new Vector2Int(Mathf.FloorToInt(point.x / Cell), Mathf.FloorToInt(point.y / Cell));
        if (!Inside(cell)) return true;
        const float reach = BallRadius + HalfWall;
        Vector2 inCell = point - new Vector2(cell.x, cell.y) * Cell;
        if (inCell.x < reach && !Open(cell, Vector2Int.left)) return true;
        if (inCell.x > Cell - reach && !Open(cell, Vector2Int.right)) return true;
        if (inCell.y < reach && !Open(cell, Vector2Int.down)) return true;
        if (inCell.y > Cell - reach && !Open(cell, Vector2Int.up)) return true;
        // The ends of the walls around the corners
        Vector2 corner = new Vector2(inCell.x < Cell * 0.5f ? 0f : Cell, inCell.y < Cell * 0.5f ? 0f : Cell);
        return (inCell - corner).sqrMagnitude < reach * reach;
    }

    // ---------------------------------------------------------------- building

    private void Build()
    {
        Image back = GameUI.Box("Dark", canvasRect, Vector2.zero, Vector2.zero, Color.black);
        GameUI.Fill(back.gameObject, canvasRect);

        Text title = GameUI.Label("FIND THE EXIT", canvasRect, Vector2.zero, new Vector2(600f, 90f), 56, GameUI.Cream);
        FromTop(title.rectTransform, 215f);
        // Looks like the answer, but isn't
        RectTransform lightSwitch = (RectTransform)GameUI.StickerButton("LIGHT", canvasRect, Vector2.zero, new Vector2(300f, 100f), GameUI.Grey, GameUI.Cream, FakeSwitch).transform;
        FromTop(lightSwitch, 325f);
        GameUI.BlockTaps(lightSwitch); // Pressing it must not drag the ball
        talk = GameUI.Label("", canvasRect, Vector2.zero, new Vector2(700f, 50f), 34, GameUI.Yellow);
        FromTop(talk.rectTransform, 418f);

        Vector2 size = new Vector2(Columns, Rows) * Cell;
        float space = canvasRect.rect.height - TopSpace;
        float scale = Mathf.Min(1f, (space - 40f) / size.y); // Smaller on short screens such as tablets
        field = GameUI.Place(new GameObject("Field"), canvasRect, new Vector2(0.5f, 0f), new Vector2(-size.x * 0.5f * scale, (space - size.y * scale) * 0.5f), Vector2.zero);
        field.localScale = Vector3.one * scale;

        floor = GameUI.Box("Floor", field, size * 0.5f, size, Color.clear);
        GameObject lines = new GameObject("Walls");
        walls = lines.AddComponent<MazeGraphic>();
        walls.raycastTarget = false;
        GameUI.Place(lines, field, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        AddWalls();

        exit = GameUI.Picture("exit_door", field, Middle(ExitCell), new Vector2(88f, 104f)).rectTransform;
        ball = GameUI.Picture("glow_ball", field, Vector2.zero, new Vector2(48f, 48f)).rectTransform;

        position = Middle(StartCell);
        Say("DRAG TO MOVE", 4f);
    }

    private void AddWalls()
    {
        float width = Columns * Cell, height = Rows * Cell;
        walls.lines.Add(new Rect(-HalfWall, -HalfWall, width + HalfWall * 2f, HalfWall * 2f));
        walls.lines.Add(new Rect(-HalfWall, -HalfWall, HalfWall * 2f, height + HalfWall * 2f));
        for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
            {
                if (wallRight[x, y]) walls.lines.Add(new Rect((x + 1) * Cell - HalfWall, y * Cell - HalfWall, HalfWall * 2f, Cell + HalfWall * 2f));
                if (wallUp[x, y]) walls.lines.Add(new Rect(x * Cell - HalfWall, (y + 1) * Cell - HalfWall, Cell + HalfWall * 2f, HalfWall * 2f));
            }
    }

    private void FakeSwitch()
    {
        if (finished) return;
        Say(light > 0f ? "That wasn't me." : switchLines[clicks++ % switchLines.Length], 2.2f);
    }

    // ---------------------------------------------------------------- playing

    private void Update()
    {
        bool blocked = finished || GameUI.PopupOpen || AdsManager.IsShowing;
        if (!blocked)
        {
            CheckBrightness();
            light = Mathf.MoveTowards(light, Target(), Mathf.Min(Time.deltaTime, 1f / 30f) * 2.5f);
            Drag();
        }
        else dragging = false;
        Draw();
    }

    private void Drag()
    {
        if (Pointer.current == null) return;
        Vector2 pointer = Pointer.current.position.ReadValue();
        if (Pointer.current.press.wasPressedThisFrame) dragging = !GameUI.IsPointerOverUI();
        else if (!Pointer.current.press.isPressed) dragging = false;
        else if (dragging) Move((pointer - lastPointer) / field.lossyScale.x * dragSpeed);
        lastPointer = pointer;
    }

    private void Move(Vector2 step)
    {
        // In small steps, so a fast finger can't jump through a wall
        int parts = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / 6f));
        for (int i = 0; i < parts; i++)
        {
            position += step / parts;
            if (HitsWall(position)) { Die(WallReason()); return; }
            if (Vector2.Distance(position, exit.anchoredPosition) < 42f) { Win(); return; }
        }
    }

    private string WallReason()
    {
        if (light > 0.3f) return "You could SEE that wall.";
        int count = PlayerPrefs.GetInt(DeathsKey, 0) + 1;
        PlayerPrefs.SetInt(DeathsKey, count);
        return count >= 4 && count % 4 == 0 ? ClueLine : darkLines[(count - 1) % darkLines.Length];
    }

    private void Die(string reason)
    {
        if (finished) return;
        finished = true;
        Sfx.Play("slam");
        if (GameManager.Instance != null) GameManager.Instance.GameOver(reason);
    }

    private void Win()
    {
        finished = true;
        if (GameManager.Instance != null) GameManager.Instance.WinLevel();
    }

    // ---------------------------------------------------------------- drawing

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    private void Draw()
    {
        // Without light the walls are not drawn at all, so not even a trace can be seen
        bool lit = light > 0f;
        if (walls.gameObject.activeSelf != lit) walls.gameObject.SetActive(lit);
        if (floor.gameObject.activeSelf != lit) floor.gameObject.SetActive(lit);
        if (lit)
        {
            walls.color = new Color(0.98f, 0.95f, 0.88f, light);
            floor.color = new Color(0.24f, 0.2f, 0.36f, light);
        }

        ball.anchoredPosition = position;
        ball.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 5f) * 0.05f);
        exit.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 3f) * 0.04f);
        if (Time.time > talkUntil) talk.text = "";
    }

    private static void FromTop(RectTransform rect, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -distance);
    }
}

/// <summary>All walls of the maze in one drawing.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public class MazeGraphic : MaskableGraphic
{
    public readonly List<Rect> lines = new List<Rect>();

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        foreach (Rect line in lines)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(line.xMin, line.yMin), color, Vector4.zero);
            mesh.AddVert(new Vector3(line.xMin, line.yMax), color, Vector4.zero);
            mesh.AddVert(new Vector3(line.xMax, line.yMax), color, Vector4.zero);
            mesh.AddVert(new Vector3(line.xMax, line.yMin), color, Vector4.zero);
            mesh.AddTriangle(first, first + 1, first + 2);
            mesh.AddTriangle(first + 2, first + 3, first);
        }
    }
}
