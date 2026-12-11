using UnityEditor;
using UnityEngine;

public static class Branding
{
    const string IconPath = "Assets/Branding/icon.png";
    const string LogoPath = "Assets/Branding/splash_logo.png";

    [MenuItem("Tools/Apply Branding")]
    public static void Apply()
    {
        AssetDatabase.ImportAsset(IconPath, ImportAssetOptions.ForceUpdate);
        AssetDatabase.ImportAsset(LogoPath, ImportAssetOptions.ForceUpdate);
        Setup(IconPath, TextureImporterType.Default);
        Setup(LogoPath, TextureImporterType.Sprite);

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        var logo = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);

        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = true;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow;
        PlayerSettings.SplashScreen.backgroundColor = new Color(0.08f, 0.07f, 0.13f, 1f);
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
        PlayerSettings.SplashScreen.animationMode = PlayerSettings.SplashScreen.AnimationMode.Dolly;
        PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2.5f, logo) };

        AssetDatabase.SaveAssets();
        Debug.Log("BRANDING_APPLIED icon=" + (icon != null) + " logo=" + (logo != null));
    }

    static void Setup(string path, TextureImporterType type)
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = type;
        if (type == TextureImporterType.Sprite) ti.spriteImportMode = SpriteImportMode.Single;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
    }
}
