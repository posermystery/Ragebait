using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// New version on Google Play: the main menu lets Google show its small update popup. When the download is done,
/// a bar at the bottom of the menu offers the restart. Levels are never interrupted.
/// </summary>
public static class UpdatePrompt
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public static bool PretendReady; // Set to true to see the bar without Google Play
#endif

    private static bool Ready
    {
        get
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (PretendReady) return true;
#endif
            return AndroidBridge.UpdateReady();
        }
    }

    /// <summary>Run by the main menu for as long as it is open.</summary>
    public static IEnumerator Watch(Transform mainScreen, bool ask)
    {
        if (ask) AndroidBridge.CheckForUpdate();
        while (!Ready) yield return new WaitForSecondsRealtime(1f);

        Image bar = GameUI.Box("UpdateBar", mainScreen, Vector2.zero, new Vector2(1000f, 150f), GameUI.Yellow, true);
        bar.rectTransform.anchorMin = bar.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        GameUI.Box("Face", bar.transform, Vector2.zero, new Vector2(988f, 138f), GameUI.Plate);
        Text text = GameUI.Label("New version is ready.\nFresh pain included.", bar.transform, new Vector2(-165f, 0f), new Vector2(600f, 110f), 36, GameUI.Cream);
        text.alignment = TextAnchor.MiddleLeft;
        GameUI.StickerButton("RESTART", bar.transform, new Vector2(335f, 0f), new Vector2(270f, 96f), GameUI.Yellow, GameUI.Ink, AndroidBridge.InstallUpdate);

        for (float t = 0f; t < 1f; t += GameUI.FrameTime / 0.25f)
        {
            bar.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(-90f, 95f, 1f - (1f - t) * (1f - t)));
            yield return null;
        }
        bar.rectTransform.anchoredPosition = new Vector2(0f, 95f);
    }
}
