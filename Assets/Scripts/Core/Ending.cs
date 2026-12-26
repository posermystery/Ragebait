using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The end of the game: a fake certificate for beating every level, with the total number of deaths.</summary>
public static class Ending
{
    private static Texture2D picture;

    /// <param name="onClose">Runs when the player leaves the certificate. May be null.</param>
    public static void Show(int levels, Action onClose)
    {
        int deaths = PlayerPrefs.GetInt("DeathCount", 0);
        Action close = () =>
        {
            GameUI.ClosePopup();
            onClose?.Invoke();
        };

        if (picture != null) UnityEngine.Object.Destroy(picture);
        picture = ShareCard.RenderGame(levels, deaths);

        RectTransform card = GameUI.OpenPopup(new Vector2(960f, 1640f), close);
        GameUI.Label("YOU BEAT THE GAME", card, new Vector2(0f, 720f), new Vector2(860f, 90f), 74, GameUI.Red);
        GameUI.Label("Here is your very real reward.", card, new Vector2(0f, 650f), new Vector2(860f, 50f), 34, GameUI.Ink);

        RawImage image = new GameObject("Certificate").AddComponent<RawImage>();
        image.texture = picture;
        image.raycastTarget = false;
        GameUI.Place(image.gameObject, card, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(824f, 1030f));

        GameUI.StickerButton("SHARE IT", card, new Vector2(0f, -525f), new Vector2(700f, 130f), GameUI.Red, Color.white, () => ShareCard.ShareGame(levels, deaths), "share");
        GameUI.StickerButton(onClose != null ? "MAIN MENU" : "CLOSE", card, new Vector2(0f, -690f), new Vector2(700f, 130f), GameUI.Yellow, GameUI.Ink, close);
        Sfx.Play("hint");
    }
}
