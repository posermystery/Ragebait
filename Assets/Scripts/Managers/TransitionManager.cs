using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Level change: two dark panels with a small row of teeth close, the level name shows for a moment,
/// then they open on the new level. Kept quiet on purpose. About 1.2 seconds in total.
/// </summary>
public class TransitionManager : MonoBehaviour
{
    public static TransitionManager Instance { get; private set; }

    [Header("Old door objects (hidden, kept so the prefab stays valid)")]
    public RectTransform leftDoor;
    public RectTransform rightDoor;
    public Text levelText;

    [Header("Timing (seconds)")]
    public float closeTime = 0.28f;
    public float titleTime = 0.6f;
    public float openTime = 0.32f;

    [Header("Level Subtitles")]
    [Tooltip("Index 0 = Level 1, Index 1 = Level 2, etc. Leave blank for no subtitle.")]
    public string[] levelNames;

    private const float ToothWidth = 67.5f, ToothHeight = 84f;

    private bool isTransitioning = false;
    public bool IsTransitioning => isTransitioning;

    private RectTransform stage, topPanel, bottomPanel, king;
    private CanvasGroup title;
    private Image blocker;
    private Text bigText, smallText;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Canvas canvas = GetComponent<Canvas>();
        if (canvas != null) canvas.sortingOrder = 12000; // Above everything in a level

        if (leftDoor != null) leftDoor.gameObject.SetActive(false);
        if (rightDoor != null) rightDoor.gameObject.SetActive(false);
        if (levelText != null) levelText.gameObject.SetActive(false);
        Build();
    }

    private void Build()
    {
        stage = GameUI.Fill(new GameObject("Transition"), transform);

        blocker = new GameObject("Blocker").AddComponent<Image>();
        blocker.color = Color.clear; // Invisible, but stops taps while the animation runs
        GameUI.Fill(blocker.gameObject, stage);

        topPanel = BuildPanel("TopPanel", 1f);
        bottomPanel = BuildPanel("BottomPanel", -1f);

        RectTransform center = GameUI.Place(new GameObject("Title"), stage, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        title = center.gameObject.AddComponent<CanvasGroup>();
        title.blocksRaycasts = false;
        king = GameUI.Picture("king", center, new Vector2(0f, 210f), new Vector2(200f, 232f)).rectTransform;
        bigText = GameUI.Label("", center, new Vector2(0f, -145f), new Vector2(960f, 130f), 96, GameUI.Cream);
        smallText = GameUI.Label("", center, new Vector2(0f, -245f), new Vector2(900f, 70f), 44, GameUI.Yellow);

        stage.gameObject.SetActive(false);
    }

    private RectTransform BuildPanel(string name, float side)
    {
        // The panel's own position is its closing edge; everything lies above it (or below, for the bottom one)
        RectTransform panel = GameUI.Place(new GameObject(name), stage, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        GameUI.Box("Fill", panel, new Vector2(0f, side * (1000f + ToothHeight * 0.5f - 4f)), new Vector2(1700f, 2000f), GameUI.Night);

        GameUI.TeethRow(panel, side, 24, ToothWidth, ToothHeight);
        return panel;
    }

    // ---------------------------------------------------------------- public calls

    public void LoadScene(string sceneName, string textToDisplay)
    {
        if (isTransitioning) return;
        StartCoroutine(Play(() => SceneManager.LoadSceneAsync(sceneName), textToDisplay, ""));
    }

    public void LoadScene(int sceneIndex, string textToDisplay)
    {
        if (isTransitioning) return;
        StartCoroutine(Play(() => SceneManager.LoadSceneAsync(sceneIndex), textToDisplay, ""));
    }

    public void LoadLevelWithNumber(string sceneIdentifier, int levelNumber, bool isIndex = false)
    {
        if (isTransitioning) return;

        string levelName = "";
        if (levelNames != null && levelNumber >= 1 && levelNumber <= levelNames.Length) levelName = levelNames[levelNumber - 1] ?? "";

        StartCoroutine(Play(
            () => isIndex ? SceneManager.LoadSceneAsync(int.Parse(sceneIdentifier)) : SceneManager.LoadSceneAsync(sceneIdentifier),
            "LEVEL " + levelNumber, levelName));
    }

    // ---------------------------------------------------------------- the animation

    private IEnumerator Play(System.Func<AsyncOperation> load, string big, string small)
    {
        isTransitioning = true;
        blocker.raycastTarget = true;
        Time.timeScale = 0f; // Nothing in the level may move or kill the player meanwhile

        float open = ((RectTransform)transform).rect.height * 0.5f + ToothHeight;
        bigText.text = big;
        smallText.text = small;
        title.alpha = 0f;
        SetPanels(open);
        stage.gameObject.SetActive(true);

        // 1. Close
        for (float t = 0f; t < 1f; t += GameUI.FrameTime / closeTime)
        {
            SetPanels(Mathf.Lerp(open, 0f, t * t * (3f - 2f * t)));
            yield return null;
        }
        SetPanels(0f);
        Sfx.Play("chomp", 0.45f);

        AsyncOperation loading = load();
        loading.allowSceneActivation = false;

        // 2. The title fades in while the face settles into place
        for (float time = 0f; time < titleTime || loading.progress < 0.9f; time += GameUI.FrameTime)
        {
            float t = Mathf.Clamp01(time / 0.18f);
            title.alpha = t;
            king.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1f - (1f - t) * (1f - t));
            yield return null;
        }

        // 3. Switch the scene behind the closed panels
        loading.allowSceneActivation = true;
        while (!loading.isDone) yield return null;
        yield return null; // Let the new scene set itself up
        yield return null;

        // 4. Open
        bool running = false;
        for (float t = 0f; t < 1f; t += GameUI.FrameTime / openTime)
        {
            if (running && isTransitioning) yield break; // A new transition took over
            title.alpha = 1f - Mathf.Clamp01(t / 0.25f);
            float eased = t * t * (3f - 2f * t);
            SetPanels(Mathf.Lerp(0f, open, eased));
            if (!running && eased > 0.7f)
            {
                // Hand over control as soon as the level can be seen, not after the animation
                running = true;
                Resume();
            }
            yield return null;
        }

        if (!running) Resume();
        if (!isTransitioning) stage.gameObject.SetActive(false); // Unless a new one already started
    }

    private void Resume()
    {
        blocker.raycastTarget = false;
        if (!GameUI.PopupOpen) Time.timeScale = 1f;
        isTransitioning = false;
    }

    private void SetPanels(float distance)
    {
        topPanel.anchoredPosition = new Vector2(0f, distance);
        bottomPanel.anchoredPosition = new Vector2(0f, -distance);
    }
}
