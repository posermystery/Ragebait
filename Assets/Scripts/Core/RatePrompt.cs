using System;
using UnityEngine;

/// <summary>
/// After 5 finished levels: one funny card, then Google Play's own rating popup.
/// Google's rules for that popup: don't ask "do you like it / will you give 5 stars" first and don't
/// offer a reward for rating. So the card only tells the story and has a single button.
/// </summary>
public static class RatePrompt
{
    private const string AskedKey = "RateAsked";
    private const int LevelsNeeded = 5;
    public const string StoreUrl = "https://play.google.com/store/apps/details?id=com.uaresoft.ragebait";

    public static bool ShouldShow()
    {
        int finished = PlayerPrefs.GetInt("UnlockedLevel", 1) - 1;
        return finished >= LevelsNeeded && PlayerPrefs.GetInt(AskedKey, 0) == 0;
    }

    public static void Show(Action done)
    {
        PlayerPrefs.SetInt(AskedKey, 1);
        PlayerPrefs.Save();

        Action finish = () =>
        {
            GameUI.ClosePopup();
            AndroidBridge.RequestReview();
            done();
        };

        RectTransform card = GameUI.OpenPopup(new Vector2(900f, 830f), finish);
        GameUI.Picture("king", card, new Vector2(0f, 240f), new Vector2(215f, 250f));
        GameUI.Label("HI, I'M SANSKAR. A STUDENT.", card, new Vector2(0f, 70f), new Vector2(780f, 70f), 46, GameUI.Red);
        GameUI.Label("My budget: zero.\nMy sleep: also zero.\n\nYour rating really helps.", card, new Vector2(0f, -90f), new Vector2(770f, 230f), 44, GameUI.Ink);
        GameUI.StickerButton("OKAY, STUDENT", card, new Vector2(0f, -305f), new Vector2(640f, 130f), GameUI.Yellow, GameUI.Ink, finish);
    }

    public static void OpenStorePage() => Application.OpenURL(StoreUrl);
}
