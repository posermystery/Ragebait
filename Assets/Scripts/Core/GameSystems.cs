using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Created automatically when the game starts and lives in every scene.
/// Applies the saved settings, starts ads and handles the phone's back button.
/// </summary>
public class GameSystems : MonoBehaviour
{
    private static GameSystems instance;
    private float quitArmedUntil = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        GameObject go = new GameObject("GameSystems");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameSystems>();
        GameSettings.Apply();
        AdsManager.Init();
        DailyRoast.Refresh();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) DailyRoast.Refresh();
    }

    public static void Run(IEnumerator routine)
    {
        if (instance != null) instance.StartCoroutine(routine);
    }

    private void Update()
    {
        AdsManager.Tick();

        // Android reports its back button as Escape
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
    }

    private void Back()
    {
        if (AdsManager.IsShowing) return;
        if (GameUI.PopupOpen) { GameUI.PopupBack(); return; }
        if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning) return;

        if (SceneManager.GetActiveScene().name != "MainMenu")
        {
            GameManager.GoToMainMenu();
            return;
        }

        MainMenuManager menu = FindAnyObjectByType<MainMenuManager>();
        if (menu != null && menu.CloseOpenPanel()) return;

        if (Time.unscaledTime < quitArmedUntil)
        {
            Application.Quit();
            return;
        }
        quitArmedUntil = Time.unscaledTime + 2f;
        GameUI.Toast("Press back again to ragequit");
    }
}
