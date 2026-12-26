using UnityEditor;

/// <summary>
/// The render pipeline always packs ten film grain pictures (about 2.5 MB) into the game, and no level uses film grain.
/// They live in a Unity package and can't be deleted, so they are imported tiny instead.
/// If a level ever needs film grain, delete this file.
/// </summary>
public class BuildSizeTrimmer : AssetPostprocessor
{
    private void OnPreprocessTexture()
    {
        if (!assetPath.Contains("render-pipelines.universal/Textures/FilmGrain/")) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 32;
        importer.ClearPlatformTextureSettings("Android");
    }
}
