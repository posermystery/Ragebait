#if RAGEBAIT_ADMOB
using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>Real ads through Google's plugin. Compiled only when RAGEBAIT_ADMOB is defined (see AdsManager).</summary>
public static class AdMobAds
{
    private static RewardedAd rewarded;
    private static InterstitialAd interstitial;
    private static bool started;

    public static bool RewardedReady => rewarded != null && rewarded.CanShowAd();
    public static bool InterstitialReady => interstitial != null && interstitial.CanShowAd();

    public static void Reset()
    {
        rewarded = null;
        interstitial = null;
        started = false;
    }

    public static void Init()
    {
        // Shows Google's consent form where the law needs it (set the message up in AdMob > Privacy & messaging)
        ConsentInformation.Update(new ConsentRequestParameters(), updateError =>
            AdsManager.OnMainThread(() =>
            {
                if (updateError != null) { StartAds(); return; }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => AdsManager.OnMainThread(StartAds));
            }));
        StartAds(); // Consent from an earlier session is enough to begin loading
    }

    public static bool PrivacyChoicesNeeded => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public static void ShowPrivacyChoices()
    {
        ConsentForm.ShowPrivacyOptionsForm(error => AdsManager.OnMainThread(() =>
        {
            if (error != null) GameUI.Toast("Could not open it. Try again later.");
            StartAds(); // The player may have just allowed ads
        }));
    }

    private static void StartAds()
    {
        if (!ConsentInformation.CanRequestAds()) return;
        GameStats.Allow(); // Same consent answer covers the statistics
        if (started) return;
        started = true;
        MobileAds.Initialize(status => AdsManager.OnMainThread(() => { LoadRewarded(); LoadInterstitial(); }));
    }

    private static void LoadRewarded()
    {
        rewarded?.Destroy();
        rewarded = null;
        RewardedAd.Load(AdsManager.RewardedAdUnitId, new AdRequest(), (ad, error) => AdsManager.OnMainThread(() =>
        {
            if (error != null || ad == null) { Retry(LoadRewarded); return; }
            rewarded = ad;
        }));
    }

    private static void LoadInterstitial()
    {
        interstitial?.Destroy();
        interstitial = null;
        InterstitialAd.Load(AdsManager.InterstitialAdUnitId, new AdRequest(), (ad, error) => AdsManager.OnMainThread(() =>
        {
            if (error != null || ad == null) { Retry(LoadInterstitial); return; }
            interstitial = ad;
        }));
    }

    private static void Retry(Action load) => GameSystems.Run(RetryLater(load));

    private static System.Collections.IEnumerator RetryLater(Action load)
    {
        yield return new WaitForSecondsRealtime(60f);
        load();
    }

    public static void ShowRewarded(Action<AdResult> done)
    {
        bool earned = false;
        rewarded.OnAdFullScreenContentClosed += () => AdsManager.OnMainThread(() =>
        {
            LoadRewarded();
            done(earned ? AdResult.Rewarded : AdResult.Skipped);
        });
        rewarded.OnAdFullScreenContentFailed += error => AdsManager.OnMainThread(() =>
        {
            LoadRewarded();
            done(AdResult.NotAvailable);
        });
        rewarded.Show(reward => earned = true);
    }

    public static void ShowInterstitial(Action done)
    {
        interstitial.OnAdFullScreenContentClosed += () => AdsManager.OnMainThread(() => { LoadInterstitial(); done(); });
        interstitial.OnAdFullScreenContentFailed += error => AdsManager.OnMainThread(() => { LoadInterstitial(); done(); });
        interstitial.Show();
    }
}
#endif
