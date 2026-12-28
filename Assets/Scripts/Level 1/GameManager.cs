using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    /// <summary>True if the current tap belongs to MENU, hint, share or an open popup and not to the level.</summary>
    public static bool IsPointerOverMenuButton() => GameUI.IsPointerOverUI();

    public static void GoToMainMenu()
    {
        if (TransitionManager.Instance != null) TransitionManager.Instance.LoadScene("MainMenu", "MAIN MENU");
        else SceneManager.LoadScene("MainMenu");
    }

    [Header("UI Elements")]
    public GameObject gameOverPanel; // Old plain panel, kept hidden. ResultScreen replaced it.
    public Text deathCounterText;

    [Header("Level Settings")]
    public int currentLevelNumber = 1; // E.g., 1 for Level1, 2 for Level2

    [Header("Dependencies")]
    public CameraController cameraController;

    [Header("Audio")]
    public AudioClip deathSound;
    public AudioClip winSound;
    private AudioSource audioSource;

    public bool isGameOver = false;
    public bool isLevelWon = false;
    private bool canRestart = false;
    private bool isLeaving = false; // Going to the next level, maybe with a rating card or ad in between
    private GameObject hintButton;
    private Transform overlayCanvas; // Canvas of the MENU button, above everything else

    private int deathCount = 0;

    private string[] rageMessages = new string[]
    {
        "My grandmother has better reflexes, and she's dead.",
        "Are you playing with your feet?",
        "Did you even try? Because that was embarrassing.",
        "Wow. You have the spatial awareness of a potato.",
        "Maybe stick to watching YouTube tutorials instead of playing.",
        "Is your screen cracked? No? Then what's your excuse?",
        "I've seen broken AI bots fail with more dignity.",
        "A blindfolded monkey could do better.",
        "You're the reason they put instructions on shampoo bottles.",
        "It's just a tapping game. How are you this bad?",
        "Just quit now. Nobody will judge you. Actually, I will.",
        "Your thumbs are legally classified as useless.",
        "Skill issue detected.",
        "I'm actually impressed you managed to fail that.",
        "Even a random number generator would have survived longer.",
        "Are you purposefully trying to make me sad?",
        "Your reaction time is measured in business days.",
        "I showed your gameplay to a professional, and they cried.",
        "Error 404: Talent not found.",
        "Please uninstall. The game is suffering.",
        "Do you want me to slow down the game? Too bad.",
        "It takes genuine effort to be this awful.",
        "If losing was an Olympic sport, you'd have gold.",
        "I can hear you breathing heavily through the screen.",
        "Are we still playing, or did you fall asleep?",
        "Your phone is ashamed of you.",
        "This is why the aliens won't talk to us.",
        "I've seen more graceful car crashes.",
        "You know you're supposed to tap, right?",
        "I bet you struggle with revolving doors too.",
        "Is this your first time using a touchscreen?",
        "I'd tell you to try again, but what's the point?",
        "A potato clock processes information faster than you.",
        "This game is rated E for Everyone, except you.",
        "I'm lowering my expectations, and you're still disappointing me.",
        "You have the hand-eye coordination of a jellyfish.",
        "Even the 'Game Over' screen is tired of seeing you.",
        "Are you lagging in real life?",
        "Maybe your thumbs are on backward?",
        "It's okay to cry. Let it all out.",
        "You could have spent this time learning a new language.",
        "I'm not mad, just deeply, deeply disappointed.",
        "You died again? Groundbreaking.",
        "At least you're consistent. Consistently terrible.",
        "I could write a book on all the mistakes you just made.",
        "You're playing like you have a vendetta against winning.",
        "My patience is thinner than your chances of winning.",
        "If I had feelings, I'd feel pity right now.",
        "Are you streaming this? Please say no.",
        "Imagine explaining this death to your ancestors.",
        "You just lost to a circle. Let that sink in.",
        "The geometry is laughing at you.",
        "Even gravity thinks you're a joke.",
        "I’d give you a hint, but I think it’d be a waste of breath.",
        "Have you considered a career in giving up?",
        "This is a safe space... for everyone except you.",
        "Your gameplay is the definition of a bruh moment.",
        "I've seen toast pop out of a toaster with better timing.",
        "You are the human equivalent of a typo.",
        "Please tell me you did that on purpose.",
        "A sloth with arthritis could have made that jump.",
        "Just close your eyes, it might actually help.",
        "You're single-handedly lowering the global average IQ.",
        "Take a deep breath and realize you're just bad.",
        "Is your brain on airplane mode?",
        "I've seen better timing in a broken clock.",
        "Even the developer didn't think anyone would die here.",
        "Congratulations, you found a new way to fail.",
        "If failure is the best teacher, you must have a PhD by now.",
        "You're playing like your screen is covered in butter.",
        "Did your WiFi drop, or is that just your brain?",
        "I'd applaud your effort, but there wasn't any.",
        "I can't even formulate an insult for whatever that was.",
        "Are you allergic to winning?",
        "Please stop. The pixels are begging you.",
        "You just made a mathematician cry.",
        "I bet you get lost on escalators.",
        "This gameplay is a crime against digital nature.",
        "Wow, you really went out of your way to die there.",
        "Does your brain have ping?",
        "You have the reaction speed of tectonic plates.",
        "I'd suggest practice, but some things can't be fixed.",
        "You're the human equivalent of buffering.",
        "Are you allergic to success?",
        "Even a Roomba has better pathfinding.",
        "You couldn't hit the broad side of a barn from the inside.",
        "I'm starting to think you enjoy the Game Over screen.",
        "Your gameplay is a valid reason for a refund.",
        "I've seen more coordination in a mosh pit.",
        "Is there a gas leak in your room?",
        "Your thumbs must be on strike.",
        "I could watch paint dry and be more entertained.",
        "You play like you're wearing oven mitts.",
        "The laws of physics are embarrassed for you.",
        "I bet you lose at tic-tac-toe against yourself.",
        "You're the reason the tutorial exists.",
        "Did you learn to play from a pigeon?",
        "I'm not saying you're bad, but the math says you're terrible.",
        "Your talent is successfully hidden.",
        "Were you trying to die, or does it just come naturally?",
        "My dog could play better, and he doesn't have thumbs.",
        "Your gaming license has been officially revoked.",
        "Imagine showing this gameplay to your future kids.",
        "I've seen plants with better reaction times.",
        "Did you drop your phone, or are you just like this?",
        "Bro, even the NPCs are feeling second-hand embarrassment.",
        "I would roast you, but your gameplay is doing it for me.",
        "Is there a gas leak in your house? You play like you're dizzy.",
        "You're built different. Built incorrectly, but different.",
        "This is a tragedy, not a playthrough.",
        "You move like a shopping cart with a broken wheel.",
        "Are you legally blind, or just ignoring the screen?",
        "I didn't know it was physically possible to be this bad.",
        "If you were a character, your stats would be in the negatives.",
        "You died so fast the game didn't even have time to load the insult.",
        "Bro is fighting demons, and the demons are winning.",
        "I'm billing you for the brain cells I lost watching that.",
        "You play like your screen is turned off.",
        "Is someone else holding the phone? Please say yes.",
        "You're the reason they put 'Do not drink' on bleach.",
        "I’ve seen better decision making in horror movies.",
        "Are you speedrunning failures?",
        "You have the survival instincts of a lemming.",
        "Bro, just put the fries in the bag.",
        "Your brain is on battery saver mode.",
        "I've seen better pathfinding in Windows 95.",
        "You're the type of guy to drown in a puddle.",
        "Even autocorrect can't fix your mistakes.",
        "Stop. Get some help.",
        "You're the gaming equivalent of a participation trophy.",
        "I bet you fail CAPTCHAs on the regular.",
        "Did you think the obstacle was a collectible?",
        "You play like you're wearing boxing gloves.",
        "Are you allergic to making progress?",
        "You’re playing 4D chess, but everyone else is playing the actual game.",
        "I hope you kept the receipt for your phone.",
        "Your gameplay is making the game engine cry.",
        "Bro's ping is higher than his IQ.",
        "This is a safe space... to laugh at your gameplay.",
        "You have the reflexes of a dial-up connection.",
        "I've seen better reflexes on a sloth on sleeping pills.",
        "You're so bad, I'm actually taking notes on what NOT to do.",
        "Bro thought he was the main character.",
        "Your skills are like a mirage. They don't exist.",
        "I’m starting a GoFundMe for your thumbs.",
        "If stupidity was a currency, you'd be a billionaire.",
        "Bro is literally a walking 'L'.",
        "Even the bugs in this code perform better than you.",
        "You're the reason we have tutorial levels that take 20 minutes."
    };

    private void Awake()
    {
        // Force 60 FPS on mobile devices (default is often 30, which feels unpolished)
        Application.targetFrameRate = 60;

        if (Instance == null)
        {
            Instance = this;
            // DontDestroyOnLoad(gameObject); // Optional: if you want the GameManager to persist
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        AdjustCameraForMobile();

        // Hide Game Over panel at start and force its canvas to render on top
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
            Canvas parentCanvas = gameOverPanel.GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                parentCanvas.sortingOrder = 999; // Guarantee it renders over everything
            }
        }

        // Load and display death count permanently
        deathCount = PlayerPrefs.GetInt("DeathCount", 0);
        UpdateDeathUI();
        
        // Dynamically spawn the Home button in all levels
        CreateHomeButton();

        if (SceneManager.GetActiveScene().name != "MainMenu") GameStats.LevelStart(currentLevelNumber, LevelDeaths);
    }

    private void CreateHomeButton()
    {
        // Don't spawn the button if we are already in the Main Menu
        if (SceneManager.GetActiveScene().name == "MainMenu") return;

        // Ensure there is an EventSystem in the scene so UI buttons can actually be clicked!
        if (UnityEngine.EventSystems.EventSystem.current == null && FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            GameObject esObj = new GameObject("DynamicEventSystem");
            esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
            
            // Add New Input System UI module
            System.Type inputModuleType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModuleType != null)
            {
                esObj.AddComponent(inputModuleType);
            }
            else
            {
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        // Create a new canvas just for this button so it's always on top
        GameObject canvasObj = new GameObject("DynamicHomeCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 9999; // Ensure it is above the game and GameOver panels

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);

        canvasObj.AddComponent<GraphicRaycaster>();

        GameUI.IconButton("HomeButton", "home", canvasObj.transform, new Vector2(-100, -105), GoToMainMenu);
        overlayCanvas = canvasObj.transform;

        hintButton = HintSystem.CreateButton(canvasObj.transform, currentLevelNumber);

        // Same counter as before, in the game's own font and readable on every background
        if (deathCounterText != null) deathCounterText.gameObject.SetActive(false);
        deathCounterText = GameUI.Label("", canvasObj.transform, Vector2.zero, new Vector2(460f, 60f), 40, GameUI.Cream);
        deathCounterText.alignment = TextAnchor.MiddleLeft;
        RectTransform counter = deathCounterText.rectTransform;
        counter.anchorMin = counter.anchorMax = new Vector2(0f, 1f);
        counter.anchoredPosition = new Vector2(275f, -90f);
        Outline outline = deathCounterText.gameObject.AddComponent<Outline>();
        outline.effectColor = GameUI.Ink;
        outline.effectDistance = new Vector2(4f, -4f);
        UpdateDeathUI();
    }

    private int LevelDeaths => PlayerPrefs.GetInt("Deaths_L" + currentLevelNumber, 0);

    private void LoadNextLevel()
    {
        string nextLevelName = "Level" + (currentLevelNumber + 1);

        // Check if the next level is actually added in Unity Build Settings
        if (Application.CanStreamedLevelBeLoaded(nextLevelName))
        {
            if (TransitionManager.Instance != null) TransitionManager.Instance.LoadLevelWithNumber(nextLevelName, currentLevelNumber + 1, false);
            else SceneManager.LoadScene(nextLevelName);
        }
        else
        {
            // Last level of the game: the certificate, then the Main Menu
            Ending.Show(currentLevelNumber, () =>
            {
                if (TransitionManager.Instance != null) TransitionManager.Instance.LoadScene("MainMenu", "THANKS FOR PLAYING!");
                else SceneManager.LoadScene("MainMenu");
            });
        }
    }

    private void Update()
    {
        // If the game is over (or won), wait for tap/click to restart
        if (isGameOver || isLevelWon)
        {
            // Only allow restart after our tiny 0.1s frame-bleed protection has finished
            if (!canRestart || isLeaving) return;

            // A scene change (e.g. the Menu button) is already running, so ignore further taps
            if (TransitionManager.Instance != null && TransitionManager.Instance.IsTransitioning) return;

            if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            {
                // Prevent restarting if they clicked the Menu button specifically
                if (IsPointerOverMenuButton()) return;

                if (isLevelWon)
                {
                    // Rating card (once) or an ad (every 3 levels), then straight on to the next level
                    isLeaving = true;
                    if (RatePrompt.ShouldShow()) RatePrompt.Show(LoadNextLevel);
                    else AdsManager.ShowInterstitialIfDue(LoadNextLevel);
                }
                else
                {
                    RestartLevel();
                }
            }
            return;
        }
    }

    public void GameOver(string reason)
    {
        if (isGameOver || isLevelWon || isLeaving) return;

        isGameOver = true;
        StartCoroutine(EnableRestartDelay());

        // Trigger Camera Shake for impact
        if (cameraController != null)
        {
            cameraController.TriggerShake(0.6f, 0.4f); // 0.6s duration, 0.4 intensity
        }
        
        if (deathSound != null) audioSource.PlayOneShot(deathSound);
        AndroidBridge.Vibrate(90, 255);

        // Increment and save death count
        deathCount++;
        PlayerPrefs.SetInt("DeathCount", deathCount);
        PlayerPrefs.SetInt("Deaths_L" + currentLevelNumber, LevelDeaths + 1);
        PlayerPrefs.Save();
        GameStats.LevelDeath(currentLevelNumber, LevelDeaths);
        UpdateDeathUI();

        string roast = rageMessages[Random.Range(0, rageMessages.Length)];
        if (currentLevelNumber == 21 && roast.Contains("airplane mode")) roast = rageMessages[0]; // That one would give the trick away

        // Level 2 gives no reason on purpose
        ResultScreen.Show(false, "YOU DIED", "Reason: " + reason, roast, currentLevelNumber, LevelDeaths);
    }

    /// <summary>The player watched an ad to skip this level: opens the next one without counting a win.</summary>
    public void SkipLevel()
    {
        if (isLevelWon || isLeaving) return;

        isLeaving = true;
        if (currentLevelNumber >= PlayerPrefs.GetInt("UnlockedLevel", 1))
        {
            PlayerPrefs.SetInt("UnlockedLevel", currentLevelNumber + 1);
            PlayerPrefs.Save();
        }
        GameStats.LevelSkipped(currentLevelNumber, LevelDeaths);
        LoadNextLevel();
    }

    public void WinLevel()
    {
        if (isGameOver || isLevelWon || isLeaving) return;

        isLevelWon = true;
        StartCoroutine(EnableRestartDelay());

        // Unlock the next level (only if this is the highest level they've beaten)
        int unlockedLevel = PlayerPrefs.GetInt("UnlockedLevel", 1);
        if (currentLevelNumber >= unlockedLevel)
        {
            PlayerPrefs.SetInt("UnlockedLevel", currentLevelNumber + 1);
            PlayerPrefs.Save();
        }

        if (winSound != null) audioSource.PlayOneShot(winSound);
        AndroidBridge.Vibrate(40, 140);
        AdsManager.CountFinishedLevel();
        GameStats.LevelComplete(currentLevelNumber, LevelDeaths);
        if (hintButton != null) hintButton.SetActive(false);
        HintSystem.HideSkipButton();

        string message;
        if (currentLevelNumber == 1)
        {
            message = "Wow, you beat the easiest level in gaming history. Do you want a medal for basic competence?\n\n(Tap to embarrass yourself in the next level...)";
        }
        else if (currentLevelNumber == 2)
        {
            message = "You finally figured out the trick? Took you long enough. Go touch grass before Level 3 breaks you.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 3)
        {
            message = "You figured out you just had to walk backwards? Congrats, you have basic common sense. I bet you still fell for the fake gate at least 10 times though.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 4)
        {
            message = "You broke a perfectly rigged game of Tic-Tac-Toe. Are you proud of cheating your way to victory?\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 5)
        {
            message = "You abused an infinite jump glitch to fly out of the screen. Typical. You'd rather break the game than play it properly.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 6)
        {
            message = "Chasing teleporting apples like a desperate dog. I bet you felt really accomplished eating that last one.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 7)
        {
            message = "You poked an 'i'. What an intellectual mastermind you are. I'm trembling at your genius.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 8)
        {
            message = "You actually read the terms AND didn't fall for the button swap? Okay, you earn exactly one (1) gram of respect. Don't let it get to your head.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 9)
        {
            message = "You literally had to turn the entire world upside down just to get a basketball into an upside-down hoop? Newton is rolling in his grave right now. I bet you looked ridiculous doing that.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 10)
        {
            message = "Two open doors and you trusted neither? You intentionally jumped into a death pit and hugged the wall like a paranoid lunatic just to avoid hidden spikes? Congratulations, your trust issues are now officially terminal.\n\n(Tap to continue...)";
        }
        else if (currentLevelNumber == 11)
        {
            message = "You literally just stared at a fake loading screen doing absolutely nothing for 15 seconds. Is this what peak gaming looks like? I'm honestly more disappointed in you for having that much free time.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 12)
        {
            message = "You literally had to hold the dice down with your bare hands to stop me from cheating? Wow. You must be really fun at casinos. Enjoy your fake victory.\n\n(Tap to continue...)";
        }
        else if (currentLevelNumber == 13)
        {
            message = "You survived the drunk maze? Your brain must be wired backward anyway. I bet you looked hilarious violently shaking your phone in public though.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 14)
        {
            message = "You cracked the safe. Did your heart skip a beat when the needle hit warp speed? I bet you tapped the screen so hard you almost broke your phone.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 15)
        {
            message = "You actually plugged your real phone into a real charger just to stop some fake digital water from leaking? What's next, blowing on your screen to put out a fire? You're too easily manipulated.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 16)
        {
            message = "You shook your phone like a maniac to wake up a drawing. I hope someone on the bus was watching. The King is awake now, and he remembers your face.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 17)
        {
            message = "You turned down your real phone for a baby that does not exist. There was a victory song just now. You missed it. Turn the volume back up.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 18)
        {
            message = "All you had to do was nothing. For five seconds. That is the longest you have left anything alone in your life.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 19)
        {
            message = "You pulled a loading bar with your finger. Do you also push the bus when it is late? The file was empty, by the way.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 20)
        {
            message = "You just told a game that you are a robot. It explains everything. The reflexes. The deaths. The lack of friends.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 21)
        {
            message = "They ask you to do this on every single flight. You ignored it until people died. You can switch it off again now, captain.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 22)
        {
            message = "You needed a brighter screen because you are not very bright. Turn it down again before your eyes and your battery die.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 23)
        {
            message = "You beat him by aiming straight at his face. Years of football tactics, and that is what worked.\n\n(Tap to suffer...)";
        }
        else if (currentLevelNumber == 24)
        {
            message = "KING SAYS: level passed. This time it is true.\n\n(KING SAYS: tap to continue...)";
        }
        else if (currentLevelNumber == 25)
        {
            message = "You broke a clock to pass a math exam. Your teachers were right about you.\n\n(Tap to suffer...)";
        }
        else
        {
            message = "You beat Level " + currentLevelNumber + ". Still doesn't change the fact that you're terrible at this game.\n\n(Tap to continue...)";
        }
        ResultScreen.Show(true, "LEVEL PASSED.", null, message, currentLevelNumber, LevelDeaths);
    }

    /// <summary>Level 24: looks and sounds like winning, but nothing is saved, counted or unlocked.</summary>
    public GameObject ShowFakeWin()
    {
        if (winSound != null) audioSource.PlayOneShot(winSound);
        AndroidBridge.Vibrate(40, 140);
        return ResultScreen.Show(true, "LEVEL PASSED.", null, "Wow, you can follow orders. Your future boss is going to love you.\n\n(Tap to continue...)", currentLevelNumber, LevelDeaths);
    }

    private void UpdateDeathUI()
    {
        if (deathCounterText != null)
        {
            deathCounterText.text = "DEATHS: " + deathCount;
        }
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private System.Collections.IEnumerator EnableRestartDelay()
    {
        // Wait just 0.1 seconds to prevent the exact tap that caused the death from triggering the restart.
        // It feels instant to the player but prevents input bleeding!
        yield return new WaitForSeconds(0.1f);
        canRestart = true;
    }

    private void AdjustCameraForMobile()
    {
        if (Camera.main != null && Camera.main.orthographic)
        {
            // The aspect ratio we designed the game for (1080x1920 = 9:16)
            float targetAspect = 1080f / 1920f;
            
            // The actual aspect ratio of the mobile device screen
            float windowAspect = (float)Screen.width / (float)Screen.height;
            
            // If the screen is narrower than 9:16 (like modern 20:9 phones)
            if (windowAspect < targetAspect)
            {
                // Increase the orthographic size to ensure width fits perfectly
                Camera.main.orthographicSize = Camera.main.orthographicSize * (targetAspect / windowAspect);
            }
        }
    }
}
