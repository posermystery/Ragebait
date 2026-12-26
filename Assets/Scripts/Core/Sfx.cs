using System.Collections.Generic;
using UnityEngine;

/// <summary>Plays short effects from Assets/Resources/Sfx by name, e.g. Sfx.Play("jump").</summary>
public static class Sfx
{
    private static AudioSource source;
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    public static void Play(string name, float volume = 1f)
    {
        if (!GameSettings.SoundOn) return;

        if (source == null)
        {
            GameObject go = new GameObject("Sfx");
            Object.DontDestroyOnLoad(go);
            source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        if (!clips.TryGetValue(name, out AudioClip clip) || clip == null)
        {
            clip = Resources.Load<AudioClip>("Sfx/" + name);
            clips[name] = clip;
        }

        if (clip != null) source.PlayOneShot(clip, volume);
    }

    /// <summary>Uses the clip from the Inspector if there is one, otherwise the built-in effect.</summary>
    public static void PlayOr(AudioClip custom, AudioSource customSource, string fallback, float volume = 1f)
    {
        if (custom != null && customSource != null) customSource.PlayOneShot(custom, volume);
        else Play(fallback, volume);
    }
}
