using UnityEditor;
using UnityEngine;

// Caravans/Brand/Apply Launch Splash puts the Uncanny Mercantile badge
// ahead of the Unity logo on the built-in splash.
public static class LaunchSplashSettings
{
    const string LogoPath = "Assets/Resources/Ui/Brand/um_logo.png";

    [MenuItem("Caravans/Brand/Apply Launch Splash")]
    public static void Apply()
    {
        Sprite umSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        if (umSprite == null)
        {
            Debug.LogError("Launch splash needs a sprite at " + LogoPath + ".");
            return;
        }

        PlayerSettings.SplashScreen.show = true;
        PlayerSettings.SplashScreen.showUnityLogo = true;
        PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.AllSequential;
        PlayerSettings.SplashScreen.logos = new[]
        {
            PlayerSettings.SplashScreenLogo.Create(2.5f, umSprite),
            PlayerSettings.SplashScreenLogo.CreateWithUnityLogo(2f),
        };
        PlayerSettings.SplashScreen.backgroundColor = Color.black;
        PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.LightOnDark;
        PlayerSettings.SplashScreen.overlayOpacity = 1f;
        AssetDatabase.SaveAssets();
    }
}
