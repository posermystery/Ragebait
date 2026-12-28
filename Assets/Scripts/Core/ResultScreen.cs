using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// What the player sees after dying or winning: the king says something rude, in the same style as the main menu.
/// A tap anywhere except the buttons continues; GameManager handles that.
/// </summary>
public static class ResultScreen
{
    /// <param name="message">What the king says. A last paragraph in brackets becomes the "tap to..." line.</param>
    public static GameObject Show(bool won, string title, string reason, string message, int level, int levelDeaths)
    {
        // Over the level and its buttons, but under the home and hint buttons (9999)
        Canvas canvas = GameUI.NewCanvas("ResultScreen", 9990);
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = (float)Screen.width / Screen.height > 1080f / 1920f ? 1f : 0f;
        Transform t = canvas.transform;

        Image dim = new GameObject("Dim").AddComponent<Image>();
        dim.color = new Color(GameUI.Night.r, GameUI.Night.g, GameUI.Night.b, 0.985f);
        dim.raycastTarget = false;
        GameUI.Fill(dim.gameObject, t);

        GameUI.Label(title, t, new Vector2(0f, 548f), new Vector2(940f, 150f), 124, won ? GameUI.Yellow : GameUI.Red);
        if (reason != null)
        {
            Text why = GameUI.Label(reason, t, new Vector2(0f, 405f), new Vector2(900f, 140f), 44, GameUI.Cream);
            why.font = GameUI.BodyFont;
        }

        string tapLine = "Tap to restart...";
        int split = message.LastIndexOf("\n\n(");
        if (split >= 0)
        {
            tapLine = message.Substring(split + 3).TrimEnd(')');
            message = message.Substring(0, split);
        }

        float height = reason != null ? 350f : 490f; // Winners get longer speeches
        // Speech bubble with a pixel tail down to the king
        Image bubble = GameUI.Box("Bubble", t, new Vector2(0f, height * 0.5f - 45f), new Vector2(900f, height), GameUI.Cream);
        for (int i = 0; i < 5; i++)
            GameUI.Box("Tail", bubble.transform, new Vector2(-250f - i * 7f, -height * 0.5f - 6f - i * 12f), new Vector2(64f - i * 13f, 12f), GameUI.Cream);
        Text speech = GameUI.Label(message, bubble.transform, Vector2.zero, new Vector2(820f, height - 50f), 54, GameUI.Ink);
        if (message.Length > 110) speech.font = GameUI.BodyFont; // Long speeches are easier to read in the lighter font

        GameUI.Picture("king", t, new Vector2(-275f, -235f), new Vector2(250f, 290f));
        GameUI.Label(levelDeaths.ToString(), t, new Vector2(150f, -205f), new Vector2(480f, 140f), 120, GameUI.Yellow);
        GameUI.Label((levelDeaths == 1 ? "death" : "deaths") + " on level " + level, t, new Vector2(150f, -300f), new Vector2(480f, 50f), 34, GameUI.Teeth);

        // Winners go straight on. The certificate waits at the end of the game.
        if (!won)
        {
            Button share = GameUI.StickerButton("SHARE MY SHAME", t, new Vector2(0f, -480f), new Vector2(620f, 120f),
                GameUI.Red, Color.white, () => ShareCard.ShareDeath(level, levelDeaths), "share");
            GameUI.BlockTaps((RectTransform)share.transform);
        }

        Text tap = GameUI.Label(tapLine, t, new Vector2(0f, won ? -480f : -625f), new Vector2(940f, 60f), won ? 46 : 40, GameUI.Cream);

        GameSystems.Run(GameUI.PopIn(bubble.rectTransform));
        GameSystems.Run(Pulse(tap));
        return canvas.gameObject;
    }

    private static IEnumerator Pulse(Text text)
    {
        while (text != null)
        {
            Color color = text.color;
            color.a = 0.7f + 0.3f * Mathf.Cos(Time.unscaledTime * 4f);
            text.color = color;
            yield return null;
        }
    }
}
