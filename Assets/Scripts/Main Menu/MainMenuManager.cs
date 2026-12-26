using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class LevelData
{
    public string levelTitle;
    public Sprite levelThumbnail;
}

/// <summary>
/// The main menu. All screens are built here in code when the scene starts; the older objects under the
/// Canvas are switched off. Texts, level names and thumbnails still come from the Inspector.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("Texts")]
    [TextArea] public string tauntMessage = "Adjust Difficulty? Hah! What did you think this was, a fair game? Deal with it or quit.";

    [Header("Levels")]
    public int totalLevels = 20;
    public LevelData[] levelDataList; // Assign level names and thumbnails here in Inspector

    private const string InfoText =
        "Hi, I'm Sanskar, the developer of this game.\n\nThis project started out as my college assignment while I was learning Unity. " +
        "After spending countless hours getting enraged over fixing endless bugs in my code, I decided it was only fair to pass that frustration on to someone else.\n\n" +
        "So, I built this game with one simple goal: to ragebait all of you. Enjoy the suffering!";

    private string[] quotes = { "Git Gud!" };
    private RectTransform canvasRect;
    private GameObject mainPanel, levelPanel, settingsPanel, infoPanel, openPanel, privacyButton;
    private RectTransform king;
    private Text speech;
    private float kingSquash;

    private int Unlocked => Mathf.Max(1, PlayerPrefs.GetInt("UnlockedLevel", 1));

    private void Start()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        canvasRect = (RectTransform)transform;

        SplashTextAnimator splash = GetComponentInChildren<SplashTextAnimator>(true);
        if (splash != null && splash.funnyQuotes.Length > 0) quotes = splash.funnyQuotes;
        foreach (Transform old in transform) old.gameObject.SetActive(false);

        // Phones: always 1080 wide, taller screens just get more space. Tablets: always 1920 tall.
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.matchWidthOrHeight = (float)Screen.width / Screen.height > 1080f / 1920f ? 1f : 0f;
        Canvas.ForceUpdateCanvases();

        BuildBackground();
        BuildMain();
        BuildLevels();
        BuildSettings();
        BuildInfo();
        Open(mainPanel);

        // A tap that ended the last level must not press a menu button
        StartCoroutine(BlockInputBriefly());
    }

    private IEnumerator BlockInputBriefly()
    {
        GraphicRaycaster raycaster = GetComponent<GraphicRaycaster>();
        raycaster.enabled = false;
        yield return new WaitForSecondsRealtime(0.1f);
        raycaster.enabled = true;
        bool asked = DailyRoast.AskOnce();
        StartCoroutine(UpdatePrompt.Watch(mainPanel.transform, !asked)); // Never two questions at once
    }

    private void Update()
    {
        if (king == null) return;
        kingSquash = Mathf.MoveTowards(kingSquash, 0f, Time.unscaledDeltaTime * 4f);
        king.anchoredPosition = new Vector2(-255f, 575f + Mathf.Sin(Time.unscaledTime * 1.8f) * 8f);
        king.localScale = new Vector3(1f + kingSquash * 0.12f, 1f - kingSquash * 0.14f, 1f);
    }

    // ---------------------------------------------------------------- screens

    private void BuildBackground()
    {
        GameObject night = new GameObject("Night");
        night.AddComponent<Image>().color = GameUI.Night;
        GameUI.Fill(night, transform);

        RawImage pattern = new GameObject("Pattern").AddComponent<RawImage>();
        pattern.texture = GameUI.Tex("pattern");
        pattern.color = new Color(1f, 1f, 1f, 0.010f);
        pattern.raycastTarget = false;
        GameUI.Fill(pattern.gameObject, transform);
        pattern.uvRect = new Rect(0f, 0f, canvasRect.rect.width / 480f, canvasRect.rect.height / 480f);
        ScrollBackground scroll = pattern.gameObject.AddComponent<ScrollBackground>();
        scroll.bgImage = pattern;
        scroll.scrollSpeedX = 0.012f;
        scroll.scrollSpeedY = 0.012f;

        // The menu sits inside the same mouth that bites shut between levels
        int count = Mathf.CeilToInt(canvasRect.rect.width / 67.5f) + 2;
        for (int side = -1; side <= 1; side += 2)
        {
            RectTransform row = GameUI.TeethRow(transform, side, count, 67.5f, 84f).rectTransform;
            row.anchorMin = row.anchorMax = new Vector2(0.5f, side > 0 ? 1f : 0f);
            row.anchoredPosition = new Vector2(0f, side * -40f);
        }
    }

    private GameObject NewPanel(string panelName)
    {
        GameObject panel = new GameObject(panelName);
        GameUI.Fill(panel, transform);
        panel.AddComponent<CanvasGroup>();
        panel.SetActive(false);
        return panel;
    }

    private void BuildMain()
    {
        mainPanel = NewPanel("MainScreen");
        Transform t = mainPanel.transform;

        // The king. Tap him for another insult.
        RawImage kingImage = GameUI.Picture("king", t, Vector2.zero, new Vector2(330f, 383f));
        kingImage.raycastTarget = true;
        king = kingImage.rectTransform;
        Button poke = kingImage.gameObject.AddComponent<Button>();
        poke.transition = Selectable.Transition.None;
        poke.onClick.AddListener(() => { kingSquash = 1f; Sfx.Play("click"); NewQuote(); });

        Image bubble = GameUI.Box("Bubble", t, new Vector2(185f, 645f), new Vector2(500f, 170f), GameUI.Cream);
        for (int i = 0; i < 4; i++) // Pixel tail towards his mouth
            GameUI.Box("Tail", bubble.transform, new Vector2(-256f - i * 12f, -26f - i * 6f), new Vector2(12f, 48f - i * 12f), GameUI.Cream);
        speech = GameUI.Label("", bubble.transform, Vector2.zero, new Vector2(450f, 140f), 40, GameUI.Ink);
        NewQuote();

        GameUI.Label("RAGEBAIT", t, new Vector2(0f, 258f), new Vector2(1000f, 200f), 168, new Color32(92, 10, 20, 255));
        GameUI.Label("<color=#E41420>RAGE</color>BAIT", t, new Vector2(0f, 272f), new Vector2(1000f, 200f), 168, GameUI.Cream);
        GameUI.Label("The Art of Frustration", t, new Vector2(0f, 150f), new Vector2(900f, 60f), 38, GameUI.Yellow);

        int next = NextLevel();
        Button start = MenuButton("START (OR DON'T)", t, -20f, 190f, ClickStartGame, true);
        MoveLabel(start, 24f, 90f);
        GameUI.Label("Level " + next + ": " + LevelName(next), start.transform, new Vector2(0f, -46f), new Vector2(680f, 50f), 32, GameUI.Ink);

        MenuButton("LEVEL SELECT", t, -205f, 130f, () => Open(levelPanel));
        MenuButton("DIFFICULTY", t, -360f, 130f, () => Open(settingsPanel));

        // Whoever beat every level can look at the certificate again
        bool finished = Unlocked > totalLevels;
        float gap = finished ? 200f : 230f, x = finished ? -300f : -230f;
        SmallButton("info", "ABOUT", t, x, () => Open(infoPanel));
        if (finished) SmallButton("award", "AWARD", t, x += gap, () => Ending.Show(totalLevels, null));
        SmallButton("star", "RATE", t, x += gap, RatePrompt.OpenStorePage);
        SmallButton("exit", "EXIT", t, x + gap, ClickExit);

        int deaths = PlayerPrefs.GetInt("DeathCount", 0);
        string line = deaths == 0 ? "No deaths yet. Give it a minute." : deaths == 1 ? "1 death so far. It begins." : deaths + " deaths so far. Impressive.";
        GameUI.Label(line, t, new Vector2(0f, -765f), new Vector2(900f, 50f), 32, GameUI.Teeth);
    }

    private void BuildLevels()
    {
        levelPanel = NewPanel("LevelScreen");
        int beaten = Mathf.Min(Unlocked - 1, totalLevels);
        Header(levelPanel.transform, "PICK YOUR PAIN", beaten + " of " + totalLevels + " beaten");

        // Scroll area between the header and the back button
        GameObject view = new GameObject("Scroll");
        RectTransform viewRect = GameUI.Fill(view, levelPanel.transform);
        viewRect.offsetMin = new Vector2(0f, 330f);
        viewRect.offsetMax = new Vector2(0f, -400f);
        view.AddComponent<Image>().color = Color.clear; // So a drag between the cards scrolls too
        view.AddComponent<RectMask2D>();

        GameObject content = new GameObject("Content");
        RectTransform contentRect = GameUI.Place(content, view.transform, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(980f, 0f));
        contentRect.pivot = new Vector2(0.5f, 1f);
        GridLayoutGroup grid = content.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(465f, 420f);
        grid.spacing = new Vector2(34f, 34f);
        grid.childAlignment = TextAnchor.UpperCenter;
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        int rows = Mathf.CeilToInt(totalLevels / 2f);
        contentRect.sizeDelta = new Vector2(980f, rows * 454f - 34f);

        ScrollRect scroll = view.AddComponent<ScrollRect>();
        scroll.content = contentRect;
        scroll.viewport = viewRect;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 40f;

        for (int level = 1; level <= totalLevels; level++) LevelCard(content.transform, level);

        // Start at the row the player is on
        float hidden = Mathf.Max(0f, contentRect.sizeDelta.y - (canvasRect.rect.height - 730f));
        contentRect.anchoredPosition = new Vector2(0f, Mathf.Clamp((NextLevel() - 1) / 2 * 454f - 200f, 0f, hidden));

        BackButton(levelPanel.transform);
    }

    private void LevelCard(Transform parent, int level)
    {
        bool open = level <= Unlocked;
        bool isNext = level == Unlocked;

        Image card = GameUI.Box("Level" + level, parent, Vector2.zero, new Vector2(465f, 420f), isNext ? GameUI.Yellow : open ? GameUI.Grey : GameUI.Plate, true);
        GameUI.Box("Face", card.transform, Vector2.zero, new Vector2(453f, 408f), GameUI.Plate);

        Sprite sprite = level <= levelDataList.Length ? levelDataList[level - 1].levelThumbnail : null;
        if (sprite != null)
        {
            RawImage picture = new GameObject("Picture").AddComponent<RawImage>();
            picture.texture = sprite.texture;
            picture.raycastTarget = false;
            picture.color = open ? Color.white : new Color(0.22f, 0.2f, 0.22f, 1f);
            GameUI.Place(picture.gameObject, card.transform, new Vector2(0.5f, 0.5f), new Vector2(0f, 64f), new Vector2(441f, 268f));
            // Fill the frame without stretching. Very tall pictures show their bottom, where the buttons are.
            float shape = (float)sprite.texture.width / sprite.texture.height, frame = 441f / 268f;
            float w = Mathf.Min(1f, frame / shape), h = Mathf.Min(1f, shape / frame);
            picture.uvRect = new Rect((1f - w) * 0.5f, h < 0.5f ? 0f : (1f - h) * 0.5f, w, h);
        }
        if (!open) GameUI.Picture("lock", card.transform, new Vector2(0f, 64f), new Vector2(120f, 120f));

        Text title = GameUI.Label(level + ". " + LevelName(level), card.transform, new Vector2(0f, -112f), new Vector2(415f, 56f), 36, open ? GameUI.Cream : GameUI.Grey);
        title.alignment = TextAnchor.MiddleLeft;

        int deaths = PlayerPrefs.GetInt("Deaths_L" + level, 0);
        string status = !open ? "Locked" : isNext ? "Up next" : "Beaten";
        if (deaths > 0) status += ", " + deaths + (deaths == 1 ? " death" : " deaths");
        Text info = GameUI.Label(status, card.transform, new Vector2(0f, -164f), new Vector2(415f, 40f), 26, isNext ? GameUI.Yellow : GameUI.Grey);
        info.alignment = TextAnchor.MiddleLeft;
        if (open && !isNext) info.color = GameUI.Teeth;

        if (!open) return;
        Button button = card.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        card.gameObject.AddComponent<PressSquash>();
        button.onClick.AddListener(() => { Sfx.Play("click"); LoadLevel(level); });
    }

    private void BuildSettings()
    {
        settingsPanel = NewPanel("SettingsScreen");
        Transform t = settingsPanel.transform;
        Header(t, "DIFFICULTY", null);

        Body(tauntMessage, t, new Vector2(0f, 420f), new Vector2(860f, 260f), 50);
        AddToggle("SOUND", 200f, () => GameSettings.SoundOn, on => GameSettings.SoundOn = on);
        AddToggle("MUSIC", 50f, () => GameSettings.MusicOn, on => GameSettings.MusicOn = on);
        AddToggle("VIBRATION", -100f, () => GameSettings.VibrationOn, on => { GameSettings.VibrationOn = on; AndroidBridge.Vibrate(60, 200); });
        AddToggle("DAILY ROAST", -250f, () => GameSettings.NotificationsOn, DailyRoast.Switch);
        MenuButton("RATE THIS MESS", t, -440f, 130f, RatePrompt.OpenStorePage);
        privacyButton = MenuButton("AD PRIVACY", t, -590f, 110f, AdsManager.ShowPrivacyChoices).gameObject;
        privacyButton.SetActive(false); // Shown by Open, only where the law needs it
        BackButton(t);
    }

    private void AddToggle(string label, float y, System.Func<bool> get, System.Action<bool> set)
    {
        Image row = GameUI.Box(label, settingsPanel.transform, new Vector2(0f, y), new Vector2(860f, 136f), GameUI.Plate);
        Text name = GameUI.Label(label, row.transform, new Vector2(-110f, 0f), new Vector2(560f, 90f), 46, GameUI.Cream);
        name.alignment = TextAnchor.MiddleLeft;

        Text state = null;
        Image face = null;
        System.Action refresh = () =>
        {
            state.text = get() ? "ON" : "OFF";
            state.color = get() ? GameUI.Ink : GameUI.Cream;
            face.color = get() ? GameUI.Yellow : GameUI.Grey;
        };
        Button button = GameUI.StickerButton("ON", row.transform, new Vector2(300f, 0f), new Vector2(200f, 100f), GameUI.Yellow, GameUI.Ink, () => { set(!get()); refresh(); });
        state = button.GetComponentInChildren<Text>();
        face = button.transform.Find("Face").GetComponent<Image>();
        refresh();
    }

    private void BuildInfo()
    {
        infoPanel = NewPanel("InfoScreen");
        Transform t = infoPanel.transform;
        Header(t, "WHO DID THIS?", null);
        GameUI.Picture("king", t, new Vector2(0f, 430f), new Vector2(230f, 267f));
        Body(InfoText, t, new Vector2(0f, -100f), new Vector2(860f, 760f), 46);
        BackButton(t);
    }

    // ---------------------------------------------------------------- pieces

    private static void Header(Transform parent, string title, string small)
    {
        Text big = GameUI.Label(title, parent, Vector2.zero, new Vector2(980f, 110f), 80, GameUI.Cream);
        FromTop(big.rectTransform, 225f);
        if (small == null) return;
        Text label = GameUI.Label(small, parent, Vector2.zero, new Vector2(900f, 50f), 34, GameUI.Yellow);
        FromTop(label.rectTransform, 315f);
    }

    private static void FromTop(RectTransform rect, float distance)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -distance);
    }

    private static void Body(string text, Transform parent, Vector2 position, Vector2 size, int fontSize)
    {
        Text body = GameUI.Label(text, parent, position, size, fontSize, GameUI.Teeth);
        body.font = GameUI.BodyFont;
        body.lineSpacing = 1.08f;
    }

    private Button MenuButton(string text, Transform parent, float y, float height, System.Action onClick, bool main = false)
        => GameUI.StickerButton(text, parent, new Vector2(0f, y), new Vector2(760f, height),
            main ? GameUI.Yellow : GameUI.Plate, main ? GameUI.Ink : GameUI.Cream, onClick, null, main ? GameUI.Ink : GameUI.Grey);

    private static void MoveLabel(Button button, float y, float height)
    {
        Text label = button.GetComponentInChildren<Text>();
        label.resizeTextMaxSize = 62;
        label.rectTransform.anchoredPosition = new Vector2(0f, y);
        label.rectTransform.sizeDelta = new Vector2(700f, height);
    }

    private static void SmallButton(string icon, string label, Transform parent, float x, System.Action onClick)
    {
        Button button = GameUI.IconButton(label, icon, parent, Vector2.zero, onClick);
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, -555f);
        rect.sizeDelta = new Vector2(140f, 140f);
        ((RectTransform)rect.Find("Icon")).sizeDelta = new Vector2(108f, 108f);
        GameUI.Label(label, parent, new Vector2(x, -655f), new Vector2(220f, 40f), 28, GameUI.Teeth);
    }

    private void BackButton(Transform parent)
    {
        Button back = GameUI.StickerButton("BACK", parent, Vector2.zero, new Vector2(460f, 130f), GameUI.Yellow, GameUI.Ink, () => Open(mainPanel));
        RectTransform rect = (RectTransform)back.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 210f);
    }

    private void NewQuote()
    {
        string old = speech.text;
        for (int i = 0; i < 5 && (speech.text == old || i == 0); i++) speech.text = quotes[Random.Range(0, quotes.Length)];
    }

    // ---------------------------------------------------------------- actions

    private void Open(GameObject panel)
    {
        if (openPanel != null) openPanel.SetActive(false);
        openPanel = panel;
        if (panel == settingsPanel) privacyButton.SetActive(AdsManager.PrivacyChoicesNeeded);
        panel.SetActive(true);
        StartCoroutine(FadeIn(panel.GetComponent<CanvasGroup>()));
    }

    private static IEnumerator FadeIn(CanvasGroup group)
    {
        for (float t = 0f; t < 1f; t += GameUI.FrameTime / 0.14f)
        {
            group.alpha = t;
            yield return null;
        }
        group.alpha = 1f;
    }

    /// <summary>For the phone's back button. Returns false if the main menu itself is showing.</summary>
    public bool CloseOpenPanel()
    {
        if (openPanel == mainPanel) return false;
        Open(mainPanel);
        return true;
    }

    private string LevelName(int level) => level <= levelDataList.Length ? levelDataList[level - 1].levelTitle : "Unknown";

    /// <summary>The level START opens. Level 1 again once everything is beaten.</summary>
    private int NextLevel() => Unlocked <= totalLevels && Application.CanStreamedLevelBeLoaded("Level" + Unlocked) ? Unlocked : 1;

    private void ClickStartGame() => LoadLevel(NextLevel());

    private void ClickExit()
    {
        Debug.Log("Exiting Game...");
        Application.Quit();
    }

    private void LoadLevel(int levelNumber)
    {
        string sceneName = "Level" + levelNumber;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning("Level " + levelNumber + " is not built yet!");
            return;
        }
        if (TransitionManager.Instance != null) TransitionManager.Instance.LoadLevelWithNumber(sceneName, levelNumber, false);
        else SceneManager.LoadScene(sceneName);
    }
}
