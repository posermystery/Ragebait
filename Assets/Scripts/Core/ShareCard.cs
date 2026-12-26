using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws a 1080x1350 picture, a shame card or a fake certificate, and opens the phone's share sheet.</summary>
public static class ShareCard
{
    private const int Width = 1080, Height = 1350;

    private static readonly string[] deathLines =
    {
        "I am not okay.", "The game is unfair. I am also bad.", "Send help. Or a better brain.", "My phone survived. Barely.", "Skill issue confirmed."
    };
    /// <summary>The shame card, from the death screen.</summary>
    public static void ShareDeath(int level, int levelDeaths)
        => Send(RenderDeath(level, levelDeaths), "Ragebait Level " + level + " has killed me " + Times(levelDeaths) + ".");

    /// <summary>The certificate for finishing the whole game.</summary>
    public static void ShareGame(int levels, int deaths)
        => Send(RenderGame(levels, deaths), "I survived all " + levels + " levels of Ragebait. It only took " + Deaths(deaths) + ".");

    private static void Send(Texture2D picture, string text)
    {
        string folder = Path.Combine(Application.temporaryCachePath, "share");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "ragebait.png");
        File.WriteAllBytes(path, picture.EncodeToPNG());
        Object.Destroy(picture);

        text += " Your turn: " + RatePrompt.StoreUrl;
        AndroidBridge.ShareImage(path, text);
#if !UNITY_ANDROID || UNITY_EDITOR
        Debug.Log("Share card saved to " + path + "\n" + text);
        GameUI.Toast("Share works on the phone. Picture saved.");
#endif
    }

    private static string Deaths(int n) => n == 0 ? "zero deaths" : n == 1 ? "1 death" : n + " deaths";
    private static string Times(int n) => n == 1 ? "once" : n + " times";

    public static Texture2D RenderDeath(int level, int levelDeaths) => Draw(t => Shame(t, level, levelDeaths));

    public static Texture2D RenderGame(int levels, int deaths) => Draw(t => Certificate(t, levels, deaths));

    private static void Shame(Transform t, int level, int levelDeaths)
    {
        GameUI.Picture("sharebg", t, Vector2.zero, new Vector2(Width, Height));
        GameUI.Picture("king", t, new Vector2(0f, 270f), new Vector2(430f, 499f));
        Outlined("LEVEL " + level, t, new Vector2(0f, 590f), new Vector2(900f, 110f), 88, Color.white);
        Outlined(levelDeaths.ToString(), t, new Vector2(0f, -110f), new Vector2(1000f, 270f), 250, GameUI.Yellow);
        Outlined(levelDeaths == 1 ? "DEATH" : "DEATHS", t, new Vector2(0f, -285f), new Vector2(980f, 120f), 96, Color.white);
        Outlined(deathLines[Random.Range(0, deathLines.Length)], t, new Vector2(0f, -395f), new Vector2(940f, 80f), 44, GameUI.Cream);
        GameUI.Box("Strip", t, new Vector2(0f, -585f), new Vector2(Width, 180f), GameUI.Ink);
        GameUI.Label("<color=#E41420>RAGE</color>BAIT", t, new Vector2(0f, -559f), new Vector2(900f, 100f), 84, Color.white);
        GameUI.Label("The unfair troll game. Free on Google Play.", t, new Vector2(0f, -633f), new Vector2(900f, 50f), 32, GameUI.Yellow);
    }

    private static void Certificate(Transform t, int levels, int deaths)
    {
        GameUI.Box("Back", t, Vector2.zero, new Vector2(Width, Height), GameUI.Ink);
        GameUI.Box("Rim", t, new Vector2(0f, 62f), new Vector2(1030f, 1175f), GameUI.Yellow);
        GameUI.Box("Paper", t, new Vector2(0f, 62f), new Vector2(1006f, 1151f), GameUI.Cream);
        GameUI.Box("Line", t, new Vector2(0f, 62f), new Vector2(966f, 1111f), GameUI.Ink);
        GameUI.Box("Paper", t, new Vector2(0f, 62f), new Vector2(956f, 1101f), GameUI.Cream);
        for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
                GameUI.Box("Corner", t, new Vector2(x * 480f, 62f + y * 552f), new Vector2(44f, 44f), GameUI.Red);

        GameUI.Label("CERTIFICATE", t, new Vector2(0f, 510f), new Vector2(860f, 140f), 122, GameUI.Ink);
        GameUI.Label("of questionable skill", t, new Vector2(0f, 420f), new Vector2(860f, 60f), 46, GameUI.Red);
        Plain("This proves, against all evidence, that", t, 330f, 44);
        GameUI.Label("THE OWNER OF THIS PHONE", t, new Vector2(0f, 262f), new Vector2(860f, 70f), 56, GameUI.Ink);
        GameUI.Box("Underline", t, new Vector2(0f, 218f), new Vector2(800f, 6f), GameUI.Ink);
        Plain("has somehow beaten", t, 168f, 44);
        GameUI.Label("ALL " + levels + " LEVELS", t, new Vector2(0f, 82f), new Vector2(860f, 120f), 104, GameUI.Ink);
        Plain("after only", t, 0f, 44);
        GameUI.Label(deaths == 0 ? "0 DEATHS" : Deaths(deaths).ToUpper(), t, new Vector2(0f, -92f), new Vector2(860f, 140f), 120, GameUI.Red);
        Plain("Official rank: " + Rank(deaths / Mathf.Max(1, levels)), t, -195f, 48);

        // Signature, stamp and royal seal
        GameUI.Label("The King", t, new Vector2(-290f, -345f), new Vector2(330f, 80f), 58, GameUI.Ink).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 7f);
        GameUI.Box("Signature", t, new Vector2(-290f, -398f), new Vector2(320f, 5f), GameUI.Ink);
        Plain("Judge and jury", t, -430f, 34).rectTransform.anchoredPosition = new Vector2(-290f, -430f);
        GameUI.Picture("king", t, new Vector2(320f, -362f), new Vector2(205f, 238f));
        Image stamp = GameUI.Box("Stamp", t, new Vector2(25f, -345f), new Vector2(250f, 130f), GameUI.Red);
        GameUI.Box("StampInside", stamp.transform, Vector2.zero, new Vector2(234f, 114f), GameUI.Cream);
        GameUI.Label("100%\nFAKE", stamp.transform, Vector2.zero, new Vector2(220f, 104f), 44, GameUI.Red);
        stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);

        GameUI.Label("<color=#E41420>RAGE</color>BAIT", t, new Vector2(0f, -575f), new Vector2(900f, 70f), 60, Color.white);
        GameUI.Label("Get your own. Free on Google Play.", t, new Vector2(0f, -635f), new Vector2(900f, 44f), 32, GameUI.Yellow);
    }

    private static string Rank(int deathsPerLevel)
    {
        if (deathsPerLevel == 0) return "Definitely cheating";
        if (deathsPerLevel <= 5) return "Barely competent";
        if (deathsPerLevel <= 15) return "Slow learner";
        if (deathsPerLevel <= 40) return "Professional victim";
        return "Medical mystery";
    }

    private static Text Plain(string text, Transform parent, float y, int fontSize)
    {
        Text label = GameUI.Label(text, parent, new Vector2(0f, y), new Vector2(860f, 64f), fontSize, GameUI.Ink);
        label.font = GameUI.BodyFont;
        return label;
    }

    private static Texture2D Draw(System.Action<Transform> content)
    {
        // A private camera and canvas far away from the level
        GameObject cameraObject = new GameObject("ShareCamera");
        cameraObject.transform.position = new Vector3(5000f, 5000f, 0f);
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = Height * 0.5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 1 << 5;
        camera.farClipPlane = 100f;
        camera.enabled = false;

        RenderTexture target = RenderTexture.GetTemporary(Width, Height, 24, RenderTextureFormat.ARGB32);
        camera.targetTexture = target;

        GameObject root = new GameObject("ShareCanvas");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(Width, Height);
        rootRect.position = cameraObject.transform.position + Vector3.forward * 10f;

        content(root.transform);

        foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 5;
        Canvas.ForceUpdateCanvases();
        camera.Render();

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = target;
        Texture2D picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        picture.Apply();
        RenderTexture.active = previous;

        camera.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        root.SetActive(false);
        Object.Destroy(root);
        Object.Destroy(cameraObject);
        return picture;
    }

    private static void Outlined(string text, Transform parent, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        Text label = GameUI.Label(text, parent, position, size, fontSize, color);
        Outline outline = label.gameObject.AddComponent<Outline>();
        outline.effectColor = GameUI.Ink;
        float thickness = Mathf.Clamp(fontSize * 0.06f, 4f, 11f);
        outline.effectDistance = new Vector2(thickness, thickness);
        Shadow shadow = label.gameObject.AddComponent<Shadow>();
        shadow.effectColor = GameUI.Ink;
        shadow.effectDistance = new Vector2(0f, -thickness * 1.8f);
    }
}
