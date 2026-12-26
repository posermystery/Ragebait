using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "I am NOT a robot" opens picture tests that can't be passed: every tap changes the pictures.
/// The way out is the small line at the bottom of the card: "I am a robot".
/// Everything visible is built here in code.
/// </summary>
public class CaptchaController : MonoBehaviour
{
    private static readonly string[] tasks =
    {
        "Select all boxes\nwith a KING", "Select all boxes\nWITHOUT a king", "Select the box\nI am thinking of"
    };
    private static readonly string[] hopLines = { "He moved.", "Too slow. He moved again.", "Kings don't sit still.", "Look again." };
    private static readonly string[] others = { "baby_sleep", "boombox", "star", "award", "lock" };

    private const int Boxes = 9;

    private RectTransform content, first, card;
    private Text task, talk;
    private RawImage tick;
    private readonly RawImage[] pictures = new RawImage[Boxes];
    private readonly Image[] edges = new Image[Boxes];
    private readonly string[] names = new string[Boxes];
    private readonly bool[] chosen = new bool[Boxes];
    private int round, hops;
    private float talkUntil, wonAt = -1f;
    private bool finished;

    private void Start()
    {
        if (Camera.main != null) Camera.main.backgroundColor = GameUI.Night;
        Canvas canvas = GameUI.NewCanvas("Captcha", 5);
        RectTransform canvasRect = (RectTransform)canvas.transform;
        Canvas.ForceUpdateCanvases();

        Text title = GameUI.Label("ONE QUICK CHECK", canvasRect, Vector2.zero, new Vector2(700f, 90f), 62, GameUI.Cream);
        title.rectTransform.anchorMin = title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -230f);

        content = GameUI.Place(new GameObject("Content"), canvasRect, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), Vector2.zero);
        content.localScale = Vector3.one * Mathf.Min(1f, canvasRect.rect.height / 1900f);
        talk = GameUI.Label("", content, new Vector2(0f, -700f), new Vector2(940f, 110f), 44, GameUI.Yellow);

        // The harmless looking first question
        first = Card("FirstCard", new Vector2(860f, 260f));
        GameUI.Box("TickEdge", first, new Vector2(-300f, 0f), new Vector2(130f, 130f), GameUI.Ink);
        GameUI.Box("Tick", first, new Vector2(-300f, 0f), new Vector2(114f, 114f), Color.white);
        GameUI.Label("I am NOT a robot", first, new Vector2(80f, 0f), new Vector2(560f, 120f), 54, GameUI.Ink);
        Tap(first, OpenTest);
    }

    private static RectTransform Card(string name, Vector2 size, Transform parent)
    {
        Image edge = GameUI.Box(name, parent, Vector2.zero, size, GameUI.Yellow, true);
        GameUI.Box("Paper", edge.transform, Vector2.zero, size - new Vector2(16f, 16f), GameUI.Cream);
        return edge.rectTransform;
    }

    private RectTransform Card(string name, Vector2 size) => Card(name, size, content);

    private static void Tap(RectTransform rect, System.Action action)
    {
        Button button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => { Sfx.Play("click"); action(); });
    }

    // ---------------------------------------------------------------- the picture test

    private void OpenTest()
    {
        if (Busy) return;
        first.gameObject.SetActive(false);
        Say("Robots say that too. Prove it.", 3f);

        card = Card("TestCard", new Vector2(900f, 1230f));
        GameUI.Box("Header", card, new Vector2(0f, 502f), new Vector2(860f, 186f), GameUI.Red);
        task = GameUI.Label("", card, new Vector2(0f, 502f), new Vector2(800f, 160f), 58, GameUI.Cream);
        for (int i = 0; i < Boxes; i++)
        {
            int index = i;
            Vector2 at = new Vector2((i % 3 - 1) * 280f, 260f - i / 3 * 280f);
            edges[i] = GameUI.Box("PictureBox" + i, card, at, new Vector2(264f, 264f), GameUI.Ink, true);
            GameUI.Box("Back", edges[i].transform, Vector2.zero, new Vector2(240f, 240f), new Color32(112, 104, 140, 255));
            pictures[i] = GameUI.Picture("king", edges[i].transform, Vector2.zero, new Vector2(180f, 180f));
            Tap(edges[i].rectTransform, () => Choose(index));
        }
        GameUI.StickerButton("VERIFY", card, new Vector2(235f, -520f), new Vector2(380f, 130f), GameUI.Red, GameUI.Cream, Verify);

        // The answer. Small, but in plain sight the whole time
        Image honest = GameUI.Box("HonestLine", card, new Vector2(-215f, -520f), new Vector2(410f, 130f), Color.clear, true);
        GameUI.Box("SmallEdge", honest.transform, new Vector2(-160f, 0f), new Vector2(52f, 52f), GameUI.Grey);
        GameUI.Box("SmallTick", honest.transform, new Vector2(-160f, 0f), new Vector2(42f, 42f), Color.white);
        tick = GameUI.Picture("star", honest.transform, new Vector2(-160f, 0f), new Vector2(48f, 48f));
        tick.enabled = false;
        GameUI.Label("I am a robot", honest.transform, new Vector2(40f, 0f), new Vector2(310f, 60f), 36, GameUI.Grey);
        Tap(honest.rectTransform, Confess);

        NewRound();
    }

    private void NewRound()
    {
        task.text = tasks[round];
        List<int> order = new List<int>();
        for (int i = 0; i < Boxes; i++) order.Insert(Random.Range(0, order.Count + 1), i);
        int kings = round == 1 ? 5 : 3;
        for (int n = 0; n < Boxes; n++)
        {
            chosen[order[n]] = false;
            Show(order[n], n < kings ? "king" : others[Random.Range(0, others.Length)]);
        }
    }

    private void Show(int box, string picture)
    {
        names[box] = picture;
        Texture2D texture = GameUI.Tex(picture);
        pictures[box].texture = texture;
        float scale = 190f / Mathf.Max(texture.width, texture.height);
        pictures[box].rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * scale;
        edges[box].color = chosen[box] ? GameUI.Yellow : GameUI.Ink;
    }

    private void Choose(int box)
    {
        if (Busy) return;
        chosen[box] = !chosen[box];

        if (chosen[box] && round == 0 && names[box] == "king")
        {
            // The King hops to a box that isn't selected and leaves something else behind
            List<int> free = new List<int>();
            for (int i = 0; i < Boxes; i++) if (!chosen[i] && names[i] != "king") free.Add(i);
            string left = others[Random.Range(0, others.Length)];
            if (free.Count > 0)
            {
                int to = free[Random.Range(0, free.Count)];
                left = names[to];
                Show(to, "king");
            }
            Show(box, left);
            Hop();
        }
        else if (chosen[box] && round == 1 && names[box] != "king")
        {
            Show(box, "king");
            Hop();
        }
        else Show(box, names[box]);
    }

    private void Hop()
    {
        Sfx.Play("flip");
        Say(hopLines[hops++ % hopLines.Length], 1.8f);
    }

    private void Verify()
    {
        if (Busy) return;
        round++;
        AndroidBridge.Vibrate(50, 170);
        if (round >= tasks.Length)
        {
            finished = true;
            if (GameManager.Instance != null) GameManager.Instance.GameOver("You failed a robot test three times. Even robots pass that.");
            return;
        }
        Sfx.Play("fail", 0.6f);
        Say(round == 1 ? "Wrong. That was embarrassing. Next one." : "Wrong again. Last chance, human.", 3f);
        NewRound();
    }

    private void Confess()
    {
        if (Busy) return;
        wonAt = Time.time;
        tick.enabled = true;
        Say("Finally. Some honesty.", 5f);
        Sfx.Play("slam");
        AndroidBridge.Vibrate(80, 220);
    }

    // ---------------------------------------------------------------- the rest

    private bool Busy => finished || wonAt >= 0f || GameUI.PopupOpen || (GameManager.Instance != null && GameManager.Instance.isGameOver);

    private void Say(string text, float seconds)
    {
        talk.text = text;
        talkUntil = Time.time + seconds;
    }

    private void Update()
    {
        if (Time.time > talkUntil) talk.text = "";
        if (finished || wonAt < 0f || Time.time < wonAt + 1.2f || GameUI.PopupOpen) return;
        finished = true;
        if (GameManager.Instance != null) GameManager.Instance.WinLevel();
    }
}
