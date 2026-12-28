using System;
using System.Collections.Generic;
using System.IO;
using Caravans.Play;
using UnityEditor;
using UnityEngine;

// UI and goods art is drawn much smaller than the source files. Mipmaps and
// uncompressed RGBA keep that reduction from turning into speckles.
public class UiTextureImporter : AssetPostprocessor
{
    public override int GetPostprocessOrder()
    {
        return 0;
    }

    static readonly string[] Roots =
    {
        "Assets/Art/Approved/",
        "Assets/Resources/Ui/",
        "Assets/Resources/FrontDoor/",
        "Assets/Resources/Goods/",
        "Assets/Resources/MapMarkers/",
        "Assets/Resources/Travel/",
        "Assets/Resources/Art/Travel/",
        "Assets/Resources/Portraits/",
    };

    void OnPreprocessTexture()
    {
        if (!InScope(assetPath))
            return;
        Apply((TextureImporter)assetImporter);
    }

    [InitializeOnLoadMethod]
    static void CatchUpOnLoad()
    {
        EditorApplication.delayCall += CatchUp;
    }

    public static void CatchUp()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[]
        {
            "Assets/Art/Approved",
            "Assets/Resources/Ui",
            "Assets/Resources/FrontDoor",
            "Assets/Resources/Goods",
            "Assets/Resources/MapMarkers",
            "Assets/Resources/Art/Travel",
            "Assets/Resources/Portraits",
        });
        var dirty = new List<string>();
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (!InScope(path))
                continue;
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || Matches(importer))
                continue;
            dirty.Add(path);
        }

        if (dirty.Count == 0)
            return;

        AssetDatabase.StartAssetEditing();
        try
        {
            for (int i = 0; i < dirty.Count; i++)
                AssetDatabase.ImportAsset(dirty[i], ImportAssetOptions.ForceUpdate);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
    }

    static bool InScope(string path)
    {
        if (string.IsNullOrEmpty(path) || !path.EndsWith(".png"))
            return false;
        if (path.IndexOf("/_Source/", System.StringComparison.Ordinal) >= 0)
            return false;
        if (path.IndexOf("/Reference/", System.StringComparison.Ordinal) >= 0)
            return false;
        for (int i = 0; i < Roots.Length; i++)
        {
            if (path.StartsWith(Roots[i]))
                return true;
        }

        return false;
    }

    static bool PortraitSprite(string path)
    {
        string slash = string.IsNullOrEmpty(path) ? "" : path.Replace('\\', '/');
        return slash.StartsWith("Assets/Resources/Portraits/");
    }

    static bool PortraitFrame(string path)
    {
        string name = Path.GetFileName(path);
        return name == "portrait_frame_b.png" || name == "portrait_frame_b_2x.png"
            || name == "portrait_frame_b_square.png" || name == "portrait_frame_b_square_2x.png";
    }

    static bool ActionPip(string path)
    {
        string name = Path.GetFileName(path);
        return name == "ui_action_point.png" || name == "ui_action_point_spent.png"
            || name == "ui_pip_weight.png" || name == "ui_pip_weight_empty.png"
            || name == "ui_pip_pack.png" || name == "ui_pip_pack_empty.png";
    }

    static bool DockSealFace(string path)
    {
        string slash = string.IsNullOrEmpty(path) ? "" : path.Replace('\\', '/');
        if (!slash.Contains("/Ui/Locked/Seals/"))
            return false;
        string name = Path.GetFileName(path);
        return name == "seal_market.png"
            || name == "seal_gates.png"
            || name == "seal_house.png"
            || name == "seal_tavern.png"
            || name == "seal_stables.png";
    }

    static bool IsShimmerCursor(string path)
    {
        string name = Path.GetFileName(path);
        return name == "cursor_shimmer_normal_64.png" || name == "cursor_shimmer_hover_64.png";
    }

    static bool NeedsReadable(string path)
    {
        if (IsShimmerCursor(path))
            return true;
        string name = Path.GetFileName(path);
        if (name == "parchment-plain.png" || name == "duzhu-hide-panel.png"
            || name == "banner.png" || name == "hide-header.png" || name == "bone-frame.png")
            return true;
        if (name.StartsWith("resin-seal"))
            return true;
        if (DockSealFace(path))
            return true;
        return TravelProfile(path);
    }

    // Crest profiles read near, mid, and far once. Props, sky, and the back plain stay packed.
    static bool TravelProfile(string path)
    {
        string slash = string.IsNullOrEmpty(path) ? "" : path.Replace('\\', '/');
        if (!slash.Contains("/Art/Travel/"))
            return false;
        if (slash.Contains("/_reference/") || slash.Contains("/_Source/"))
            return false;
        return slash.Contains("/near/") || slash.Contains("/mid/") || slash.Contains("/far/");
    }

    static bool MenuBorder(string path, out Vector4 border)
    {
        string name = Path.GetFileName(path);
        if (name == "ui_wood_panel.png")
        {
            border = new Vector4(280f, 280f, 280f, 280f);
            return true;
        }

        if (name == "ui_bone_tick.png")
        {
            border = Vector4.zero;
            return true;
        }

        string slash = path.Replace('\\', '/');
        if (name == "ui_button_scrubstone.png")
        {
            border = new Vector4(64f, 64f, 64f, 64f);
            return true;
        }

        if (slash.StartsWith("Assets/Resources/Ui/Buttons/") && name.EndsWith(".png"))
        {
            border = new Vector4(24f, 24f, 24f, 24f);
            return true;
        }

        if (slash.StartsWith("Assets/Resources/Ui/TravelPanel/") && name.EndsWith(".png"))
        {
            if (name == "travel_bar_track.png")
                border = new Vector4(18f, 0f, 18f, 0f);
            else if (name == "travel_fill_food.png" || name == "travel_fill_water.png")
                border = new Vector4(16f, 0f, 16f, 0f);
            else
                border = Vector4.zero;
            return true;
        }

        if (name.StartsWith("ui_button_plate_") && slash.Contains("/Ui/Locked/"))
        {
            border = new Vector4(28f, 36f, 28f, 36f);
            return true;
        }

        if (name == "ui_palestone_slate.png")
        {
            border = new Vector4(48f, 48f, 48f, 48f);
            return true;
        }

        if (name == "ui_shimmer_divider.png" || name == "ui_shimmer_select_line.png")
        {
            border = new Vector4(24f, 0f, 24f, 0f);
            return true;
        }

        if (name == "ui_shimmer_divider_v.png")
        {
            border = new Vector4(0f, 24f, 0f, 24f);
            return true;
        }

        if (name == "ui_shimmer_edge_line.png")
        {
            border = new Vector4(16f, 16f, 16f, 16f);
            return true;
        }

        // Cropped interior of the approved hide. The border keeps the grain at the edges.
        if (name == "ui_hide_fill.png")
        {
            border = new Vector4(48f, 48f, 48f, 48f);
            return true;
        }

        if (name == "ui_hover_strip.png")
        {
            border = new Vector4(60f, 4f, 60f, 4f);
            return true;
        }

        if (name == "menu_tick_shimmer.png"
            || name.StartsWith("icon_fastforward_")
            || slash.Contains("/Ui/Locked/Seals/"))
        {
            border = Vector4.zero;
            return true;
        }

        border = Vector4.zero;
        return false;
    }

    static bool HideRepeat(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;
        string name = Path.GetFileName(path);
        return name == "ui_hide_bar.png" || name == "ui_hide_fill.png" || name == "ui_town_grain.png";
    }

    static bool TownGrain(string path)
    {
        return Path.GetFileName(path) == "ui_town_grain.png";
    }

    static bool TravelArt(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;
        return path.Replace('\\', '/').StartsWith("Assets/Resources/Art/Travel/");
    }

    static bool TravelAvatar(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;
        string slash = path.Replace('\\', '/');
        return slash.StartsWith("Assets/Resources/Art/Travel/Avatar/") && slash.EndsWith(".png");
    }

    static bool TravelFeet(string path)
    {
        string slash = path.Replace('\\', '/');
        return slash.Contains("/props/") || slash.Contains("/far/") || slash.Contains("/mid/");
    }

    // Prop pixels per unit live in travel_kits.json. Landscape art stays at 100.
    static TravelKitsFile kitFile;
    static System.DateTime kitTime;

    static float TravelPropPpu(string path)
    {
        string slash = string.IsNullOrEmpty(path) ? "" : path.Replace('\\', '/');
        TravelKitsFile file = Kits();
        if (file == null || file.terrains == null)
            return 100f;
        for (int t = 0; t < file.terrains.Length; t++)
        {
            TravelKitsFile.Terrain terrain = file.terrains[t];
            if (terrain == null || terrain.propSpecs == null)
                continue;
            for (int i = 0; i < terrain.propSpecs.Length; i++)
            {
                TravelKitsFile.PropSpec spec = terrain.propSpecs[i];
                if (spec == null || spec.ppu <= 1f || string.IsNullOrEmpty(spec.path))
                    continue;
                string name = Path.GetFileName(spec.path);
                if (!name.EndsWith(".png"))
                    name += ".png";
                if (slash.EndsWith("/" + name))
                    return spec.ppu;
            }
        }

        return 100f;
    }

    static TravelKitsFile Kits()
    {
        string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "data", "config", "travel_kits.json"));
        if (!File.Exists(path))
            return null;
        System.DateTime time = File.GetLastWriteTimeUtc(path);
        if (kitFile != null && time == kitTime)
            return kitFile;
        kitTime = time;
        kitFile = JsonUtility.FromJson<TravelKitsFile>(File.ReadAllText(path));
        return kitFile;
    }

    static bool TravelRepeat(string path)
    {
        string slash = path.Replace('\\', '/');
        return slash.Contains("/back/") || slash.Contains("/near/")
            || slash.Contains("/Sky/sky_") || slash.Contains("/Sky/haze_strip_");
    }

    static bool TokenPivot(string path, out Vector2 pivot)
    {
        pivot = new Vector2(0.5f, 16f / 256f);
        if (string.IsNullOrEmpty(path))
            return false;
        string slash = path.Replace('\\', '/');
        return slash.StartsWith("Assets/Resources/MapMarkers/");
    }

    static void Apply(TextureImporter importer)
    {
        if (IsShimmerCursor(importer.assetPath))
        {
            ApplyCursor(importer);
            return;
        }

        if (TownGrain(importer.assetPath))
        {
            ApplyTownGrain(importer);
            return;
        }

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = true;
        importer.streamingMipmaps = false;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 1;
        importer.wrapMode = HideRepeat(importer.assetPath) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.isReadable = NeedsReadable(importer.assetPath);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.compressionQuality = 100;
        importer.maxTextureSize = 4096;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Sprite;
        settings.spriteMode = (int)SpriteImportMode.Single;
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.mipmapEnabled = true;
        settings.filterMode = FilterMode.Trilinear;
        settings.wrapMode = importer.wrapMode;
        settings.alphaIsTransparency = true;
        settings.readable = importer.isReadable;
        settings.npotScale = TextureImporterNPOTScale.None;
        if (MenuBorder(importer.assetPath, out Vector4 border))
            settings.spriteBorder = border;
        if (TokenPivot(importer.assetPath, out Vector2 tokenPivot))
        {
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = tokenPivot;
        }

        importer.SetTextureSettings(settings);
        if (MenuBorder(importer.assetPath, out border))
            importer.spriteBorder = border;
        if (TokenPivot(importer.assetPath, out tokenPivot))
        {
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = tokenPivot;
            importer.SetTextureSettings(settings);
        }

        if (ActionPip(importer.assetPath))
        {
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            importer.SetTextureSettings(settings);
        }
        else if (TravelAvatar(importer.assetPath))
        {
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = 195f;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.468f, 0.02f);
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritePixelsPerUnit = 195f;
            importer.SetTextureSettings(settings);
        }
        else if (PortraitSprite(importer.assetPath) || PortraitFrame(importer.assetPath))
        {
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
        }
        else if (TravelArt(importer.assetPath))
        {
            settings.spriteMeshType = SpriteMeshType.FullRect;
            float ppu = TravelPropPpu(importer.assetPath);
            settings.spritePixelsPerUnit = ppu;
            settings.wrapMode = TravelRepeat(importer.assetPath) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (TravelFeet(importer.assetPath))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(0.5f, 0f);
            }

            importer.wrapMode = settings.wrapMode;
            importer.spritePixelsPerUnit = ppu;
            importer.SetTextureSettings(settings);
        }

        SetPlatform(importer.GetDefaultPlatformTextureSettings(), importer);
        var standalone = importer.GetPlatformTextureSettings("Standalone");
        standalone.name = "Standalone";
        standalone.overridden = true;
        SetPlatform(standalone, importer);
    }

    static void ApplyTownGrain(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = true;
        importer.streamingMipmaps = false;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = 1;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.isReadable = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.compressionQuality = 100;
        importer.maxTextureSize = 4096;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Default;
        settings.mipmapEnabled = true;
        settings.filterMode = FilterMode.Trilinear;
        settings.wrapMode = TextureWrapMode.Repeat;
        settings.alphaIsTransparency = true;
        settings.readable = false;
        settings.npotScale = TextureImporterNPOTScale.None;
        importer.SetTextureSettings(settings);

        SetPlatform(importer.GetDefaultPlatformTextureSettings(), importer);
        var standalone = importer.GetPlatformTextureSettings("Standalone");
        standalone.name = "Standalone";
        standalone.overridden = true;
        SetPlatform(standalone, importer);
    }

    static void ApplyCursor(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Cursor;
        importer.mipmapEnabled = false;
        importer.streamingMipmaps = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.anisoLevel = 1;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.isReadable = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.crunchedCompression = false;
        importer.compressionQuality = 100;
        importer.maxTextureSize = 64;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.textureType = TextureImporterType.Cursor;
        settings.mipmapEnabled = false;
        settings.filterMode = FilterMode.Bilinear;
        settings.wrapMode = TextureWrapMode.Clamp;
        settings.alphaIsTransparency = true;
        settings.readable = true;
        settings.npotScale = TextureImporterNPOTScale.None;
        importer.SetTextureSettings(settings);

        SetPlatform(importer.GetDefaultPlatformTextureSettings(), importer);
        var standalone = importer.GetPlatformTextureSettings("Standalone");
        standalone.name = "Standalone";
        standalone.overridden = true;
        standalone.maxTextureSize = 64;
        standalone.textureCompression = TextureImporterCompression.Uncompressed;
        standalone.crunchedCompression = false;
        standalone.compressionQuality = 100;
        standalone.format = TextureImporterFormat.RGBA32;
        importer.SetPlatformTextureSettings(standalone);
    }

    static void SetPlatform(TextureImporterPlatformSettings platform, TextureImporter importer)
    {
        platform.maxTextureSize = 4096;
        platform.textureCompression = TextureImporterCompression.Uncompressed;
        platform.crunchedCompression = false;
        platform.compressionQuality = 100;
        platform.format = TextureImporterFormat.RGBA32;
        importer.SetPlatformTextureSettings(platform);
    }

    static bool Matches(TextureImporter importer)
    {
        if (TownGrain(importer.assetPath))
        {
            TextureImporterPlatformSettings grainPlatform = importer.GetPlatformTextureSettings("Standalone");
            return importer.textureType == TextureImporterType.Default
                && importer.mipmapEnabled
                && importer.filterMode == FilterMode.Trilinear
                && importer.wrapMode == TextureWrapMode.Repeat
                && importer.alphaIsTransparency
                && !importer.isReadable
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && !importer.crunchedCompression
                && importer.maxTextureSize >= 4096
                && grainPlatform.overridden
                && grainPlatform.textureCompression == TextureImporterCompression.Uncompressed
                && !grainPlatform.crunchedCompression
                && grainPlatform.maxTextureSize >= 4096;
        }

        if (IsShimmerCursor(importer.assetPath))
        {
            TextureImporterPlatformSettings cursorPlatform = importer.GetPlatformTextureSettings("Standalone");
            return importer.textureType == TextureImporterType.Cursor
                && !importer.mipmapEnabled
                && importer.alphaIsTransparency
                && importer.isReadable
                && importer.textureCompression == TextureImporterCompression.Uncompressed
                && !importer.crunchedCompression
                && cursorPlatform.overridden
                && cursorPlatform.textureCompression == TextureImporterCompression.Uncompressed
                && !cursorPlatform.crunchedCompression;
        }

        if (importer.textureType != TextureImporterType.Sprite)
            return false;
        if (importer.spriteImportMode != SpriteImportMode.Single)
            return false;
        if (!TravelAvatar(importer.assetPath) && !ActionPip(importer.assetPath)
            && !PortraitSprite(importer.assetPath) && !PortraitFrame(importer.assetPath)
            && (!importer.mipmapEnabled || importer.filterMode != FilterMode.Trilinear))
            return false;
        TextureWrapMode wantWrap = HideRepeat(importer.assetPath) || TravelRepeat(importer.assetPath)
            ? TextureWrapMode.Repeat
            : TextureWrapMode.Clamp;
        if (importer.wrapMode != wantWrap)
            return false;
        if (importer.textureCompression != TextureImporterCompression.Uncompressed || importer.crunchedCompression)
            return false;
        if (importer.isReadable != NeedsReadable(importer.assetPath))
            return false;
        if (importer.maxTextureSize < 4096)
            return false;
        if (MenuBorder(importer.assetPath, out Vector4 border))
        {
            Vector4 have = importer.spriteBorder;
            if (Mathf.Abs(have.x - border.x) > 0.5f
                || Mathf.Abs(have.y - border.y) > 0.5f
                || Mathf.Abs(have.z - border.z) > 0.5f
                || Mathf.Abs(have.w - border.w) > 0.5f)
                return false;
        }

        if (importer.assetPath.EndsWith("ui_meter_frame.png"))
        {
            float meter = importer.spriteBorder.x;
            if (meter < 78f || meter > 80f)
                return false;
        }

        if (TokenPivot(importer.assetPath, out Vector2 tokenPivot))
        {
            var have = new TextureImporterSettings();
            importer.ReadTextureSettings(have);
            if (have.spriteAlignment != (int)SpriteAlignment.Custom)
                return false;
            if (Mathf.Abs(have.spritePivot.x - tokenPivot.x) > 0.0001f
                || Mathf.Abs(have.spritePivot.y - tokenPivot.y) > 0.0001f)
                return false;
        }

        if (ActionPip(importer.assetPath))
        {
            if (importer.mipmapEnabled || importer.filterMode != FilterMode.Bilinear)
                return false;
            var pip = new TextureImporterSettings();
            importer.ReadTextureSettings(pip);
            if (pip.mipmapEnabled || pip.filterMode != FilterMode.Bilinear)
                return false;
        }
        else if (PortraitSprite(importer.assetPath) || PortraitFrame(importer.assetPath))
        {
            if (importer.mipmapEnabled || importer.filterMode != FilterMode.Bilinear)
                return false;
            var sharp = new TextureImporterSettings();
            importer.ReadTextureSettings(sharp);
            if (sharp.mipmapEnabled || sharp.filterMode != FilterMode.Bilinear)
                return false;
        }
        else if (TravelAvatar(importer.assetPath))
        {
            if (importer.mipmapEnabled || importer.filterMode != FilterMode.Bilinear)
                return false;
            var avatar = new TextureImporterSettings();
            importer.ReadTextureSettings(avatar);
            if (avatar.mipmapEnabled || avatar.filterMode != FilterMode.Bilinear)
                return false;
            if (Mathf.Abs(avatar.spritePixelsPerUnit - 195f) > 0.01f)
                return false;
            if (avatar.spriteAlignment != (int)SpriteAlignment.Custom)
                return false;
            if (Mathf.Abs(avatar.spritePivot.x - 0.468f) > 0.0001f || Mathf.Abs(avatar.spritePivot.y - 0.02f) > 0.0001f)
                return false;
        }
        else if (TravelArt(importer.assetPath))
        {
            var have = new TextureImporterSettings();
            importer.ReadTextureSettings(have);
            if (Mathf.Abs(have.spritePixelsPerUnit - TravelPropPpu(importer.assetPath)) > 0.01f)
                return false;
            TextureWrapMode wrap = TravelRepeat(importer.assetPath) ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (importer.wrapMode != wrap || have.wrapMode != wrap)
                return false;
            if (TravelFeet(importer.assetPath))
            {
                if (have.spriteAlignment != (int)SpriteAlignment.Custom)
                    return false;
                if (Mathf.Abs(have.spritePivot.x - 0.5f) > 0.0001f || Mathf.Abs(have.spritePivot.y) > 0.0001f)
                    return false;
            }
        }

        TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
        return standalone.overridden
            && standalone.textureCompression == TextureImporterCompression.Uncompressed
            && !standalone.crunchedCompression
            && standalone.maxTextureSize >= 4096;
    }
}
