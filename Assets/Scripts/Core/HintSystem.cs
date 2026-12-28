using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The lightbulb at the side of every level. One ad buys the hint for that level;
/// after that the same hint can be read again for free, and a second button offers to skip the level for another ad.
/// </summary>
public static class HintSystem
{
    // Index 0 = Level 1
    private static readonly string[] hints =
    {
        "The last orbit before the golden one throws you BACKWARDS. On that one, tap when you're facing away from the gold.",
        "The gap is the trap. The pipes are not as solid as they look. Fly straight INTO a pipe.",
        "Everything to the right wants you dead. Who said the exit was on the right? Walk LEFT from the start.",
        "Grab the centre first. Then build two lines at the same time. It can only block one of them.",
        "Who told you there's a limit on jumps? Keep tapping in the air until you leave the top of the screen.",
        "Go straight at every apple. Brush past one without eating it and an extra apple drops behind you. Eat all the extras too, or you can't win.",
        "The smallest circle is not one of the big buttons. Read the question again and look closely at the letter i.",
        "Read the terms, tick the box, go back. Now the two buttons have swapped jobs. Press the one that says Decline.",
        "Forget the baskets. The hoop is upside down, so turn your PHONE upside down.",
        "Press the button, then ignore both doors. Walk back to the pit, drop in and hug the RIGHT wall on the way down.",
        "Do nothing. Really. Put the phone down and don't touch the screen until it reaches 100%.",
        "Roll until one die shows a 6. Now HOLD that die with one finger and roll the other one.",
        "Red ball means the controls are flipped. Tilt the opposite way until it turns back. It swaps every 5 seconds.",
        "On the last hit the needle suddenly speeds up near the target. Let that burst go past, then tap on the next round.",
        "Look where the hole is. What do you normally push into your phone right there? Go and get your charger.",
        "Don't touch him and forget the alarm. How do you wake a heavy sleeper? Shake him. The whole PHONE. When he rolls over, keep shaking.",
        "The MUTE button on the screen is a lie. Your phone has a real one. Use the volume keys on its side and go all the way down to zero.",
        "Stop chasing it. Take your finger off the screen and wait. In a few seconds it gets lonely and comes back. Then press it.",
        "Waiting worked in Level 11. Not here. Put your finger on the bar and pull it to the right yourself. If it slips, pull again.",
        "Nobody passes the picture test. Read the small line at the bottom of the card and tell the truth.",
        "No pilot can beat that storm. Look at the signs above the plane. What do they ask you to do with your PHONE on a real flight? Already on? Switch it off and on again.",
        "The switch in the room is dead, but your PHONE can make light. Pull down the settings and slide the screen brightness all the way up. Already full? Turn it down, then up again.",
        "The keeper dives on every single shot, so the corners are always his. Shoot straight at HIM. He will not be there anymore.",
        "Only obey orders that start with KING SAYS. If it just says TAP RED, keep your hands off. The Queen does not count. And that is true until the very end, even when you think you have won.",
        "Three seconds are never enough, so stop the time. Put your finger on the CLOCK and hold it until it breaks. Then solve the questions slowly. Now you may even use a calculator.",
    };

    private static string Key(int level) => "HintOwned_" + level;
    public static bool HasHint(int level) => level >= 1 && level <= hints.Length;
    public static bool Owned(int level) => PlayerPrefs.GetInt(Key(level), 0) == 1;

    private static RawImage icon;
    private static int iconLevel;
    private static GameObject skipButton;

    public static GameObject CreateButton(Transform canvas, int level)
    {
        if (!HasHint(level)) return null;

        // Sits under the home button, on the edge, away from the play area
        Button button = GameUI.IconButton("HintButton", Owned(level) ? "hint" : "hint_ad", canvas, new Vector2(-100f, -245f), () => Open(level));
        icon = button.transform.Find("Icon").GetComponent<RawImage>();
        iconLevel = level;
        skipButton = null;
        if (Owned(level)) ShowSkipButton(canvas, level);
        return button.gameObject;
    }

    // ---------------------------------------------------------------- skipping a level

    /// <summary>Only after the hint, and only while the next level is still locked.</summary>
    private static bool CanSkip(int level) =>
        Owned(level) && PlayerPrefs.GetInt("UnlockedLevel", 1) <= level && Application.CanStreamedLevelBeLoaded("Level" + (level + 1));

    private static void ShowSkipButton(Transform canvas, int level)
    {
        if (skipButton != null || !CanSkip(level)) return;
        skipButton = GameUI.IconButton("SkipButton", "skip_ad", canvas, new Vector2(-100f, -385f), () => OpenSkip(level)).gameObject;
    }

    public static void HideSkipButton()
    {
        if (skipButton != null) skipButton.SetActive(false);
    }

    private static void OpenSkip(int level)
    {
        if (GameUI.PopupOpen) return;
        if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning) return;

        RectTransform card = GameUI.OpenPopup(new Vector2(880f, 920f), GameUI.ClosePopup);
        GameUI.Picture("skip_ad", card, new Vector2(0f, 295f), new Vector2(210f, 210f));
        GameUI.Label("GIVING UP?", card, new Vector2(0f, 135f), new Vector2(780f, 90f), 66, GameUI.Ink);
        GameUI.Label("Even the hint didn't help? Watch one ad and I'll open Level " + (level + 1) + ". I will remember this.", card, new Vector2(0f, 5f), new Vector2(740f, 170f), 36, GameUI.Grey);
        GameUI.StickerButton("WATCH AD, SKIP LEVEL", card, new Vector2(0f, -160f), new Vector2(720f, 130f), GameUI.Yellow, GameUI.Ink, () => WatchSkip(level));
        GameUI.StickerButton("NO, ONE MORE TRY", card, new Vector2(0f, -310f), new Vector2(720f, 110f), GameUI.Cream, GameUI.Ink, GameUI.ClosePopup);
    }

    private static void WatchSkip(int level)
    {
        GameUI.ClosePopup();
        AdsManager.ShowRewarded(result =>
        {
            if (result == AdResult.Skipped) GameUI.Toast("No ad, no skip. Back to suffering.");
            else if (result == AdResult.NotAvailable) GameUI.Toast("No ad right now. Check your internet and try again.");
            else if (GameManager.Instance != null && GameManager.Instance.currentLevelNumber == level) GameManager.Instance.SkipLevel();
        });
    }

    // ---------------------------------------------------------------- the hint

    public static void Open(int level)
    {
        if (GameUI.PopupOpen) return;
        if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning) return;
        if (Owned(level)) { ShowHint(level, null); return; }

        RectTransform card = GameUI.OpenPopup(new Vector2(880f, 860f), GameUI.ClosePopup);
        GameUI.Picture("hint_ad", card, new Vector2(0f, 265f), new Vector2(210f, 210f));
        GameUI.Label("STUCK ALREADY?", card, new Vector2(0f, 105f), new Vector2(780f, 90f), 66, GameUI.Ink);
        GameUI.Label("Watch one short ad and I'll tell you the trick for this level. Your dignity is not included.", card, new Vector2(0f, -25f), new Vector2(740f, 170f), 36, GameUI.Grey);
        GameUI.StickerButton("WATCH AD, GET HINT", card, new Vector2(0f, -190f), new Vector2(720f, 130f), GameUI.Yellow, GameUI.Ink, () => Watch(level));
        GameUI.StickerButton("NO, I'M A PRO", card, new Vector2(0f, -335f), new Vector2(720f, 110f), GameUI.Cream, GameUI.Ink, GameUI.ClosePopup);
    }

    private static void Watch(int level)
    {
        GameUI.ClosePopup();
        AdsManager.ShowRewarded(result =>
        {
            if (result == AdResult.Skipped)
            {
                GameUI.Toast("No ad, no hint. Fair deal.");
                return;
            }
            PlayerPrefs.SetInt(Key(level), 1);
            PlayerPrefs.Save();
            GameStats.HintUnlocked(level, PlayerPrefs.GetInt("Deaths_L" + level, 0));
            if (icon != null && iconLevel == level)
            {
                icon.texture = GameUI.Tex("hint");
                ShowSkipButton(icon.canvas.transform, level);
            }
            ShowHint(level, result == AdResult.NotAvailable ? "No ad showed up, so this one's on me." : null);
        });
    }

    private static void ShowHint(int level, string note)
    {
        Sfx.Play("hint");
        RectTransform card = GameUI.OpenPopup(new Vector2(880f, 900f), GameUI.ClosePopup);
        GameUI.Picture("hint", card, new Vector2(20f, 300f), new Vector2(190f, 190f));
        GameUI.Label("LEVEL " + level + " HINT", card, new Vector2(0f, 150f), new Vector2(780f, 90f), 62, GameUI.Red);
        GameUI.Label(hints[level - 1], card, new Vector2(0f, -60f), new Vector2(750f, 310f), 42, GameUI.Ink);
        if (note != null) GameUI.Label(note, card, new Vector2(0f, -245f), new Vector2(740f, 50f), 28, GameUI.Grey);
        GameUI.StickerButton("GOT IT", card, new Vector2(0f, -345f), new Vector2(560f, 130f), GameUI.Yellow, GameUI.Ink, GameUI.ClosePopup);
    }
}
