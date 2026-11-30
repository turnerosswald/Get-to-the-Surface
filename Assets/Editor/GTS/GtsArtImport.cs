using System.Linq;
using UnityEditor;
using UnityEngine;

// Pixel-art import settings for everything under Assets/GTS Climb/Art.
// Run automatically by the builders, or by hand: GTS > Fix Art Import Settings.
public static class GtsArtImport
{
    private const string Art = "Assets/GTS Climb/Art";

    // ledge sprites that tile: 12 px caps left/right, 24 px repeating middle
    private static readonly string[] Ledges =
    {
        "Basalt", "LavaCrust", "MantleRock", "CaveStone", "CaveStoneCracked", "Brick", "Plank", "Ice", "SnowLedge",
        "SunkenStone", "Grass", "Branch", "Log", "CloudLedge", "StormCloud", "LaunchPad",
    };

    [MenuItem("GTS/Fix Art Import Settings", priority = 30)]
    public static void ConfigureAll()
    {
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Configure(path);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh();
    }

    private static void Configure(string path)
    {
        var ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) return;
        string file = System.IO.Path.GetFileNameWithoutExtension(path);
        string rel = path.Substring(Art.Length + 1);

        float ppu = 16f;
        SpriteAlignment pivot = SpriteAlignment.Center;
        FilterMode filter = FilterMode.Point;
        Vector4 border = Vector4.zero;
        int maxSize = 2048;

        if (rel.StartsWith("Background/")) maxSize = 4096;
        else if (rel.StartsWith("NPC/")) { ppu = 32f; pivot = SpriteAlignment.BottomCenter; }
        else if (rel.StartsWith("Story/") && !file.StartsWith("Memory")) ppu = 32f;   // frozen family: NPC scale
        else if (rel.StartsWith("CharFX/")) ppu = 32f;
        else if (rel.StartsWith("Rock/")) ppu = 32f;
        else if (rel.StartsWith("UI/"))
        {
            ppu = 32f;
            if (file == "Bubble") border = new Vector4(3, 3, 3, 3);
        }
        else if (rel.StartsWith("Platforms/"))
        {
            if (Ledges.Contains(file)) border = new Vector4(12, 0, 12, 0);
        }
        else if (rel.StartsWith("Title/"))
        {
            if (rel.StartsWith("Title/Earth/") || file == "Logo") { ppu = 54f; filter = FilterMode.Bilinear; }
            else if (file == "TitleStars") ppu = 36f;
            else if (file == "SpaceBackdrop") { ppu = 16f; maxSize = 2048; }
            else if (rel.StartsWith("Title/RockWave/")) ppu = 16f;
            else ppu = 24f;
        }

        bool changed = ti.textureType != TextureImporterType.Sprite || !Mathf.Approximately(ti.spritePixelsPerUnit, ppu) ||
                       ti.filterMode != filter || ti.spriteBorder != border || ti.maxTextureSize != maxSize ||
                       ti.textureCompression != TextureImporterCompression.Uncompressed || ti.mipmapEnabled;
        var settings = new TextureImporterSettings();
        ti.ReadTextureSettings(settings);
        if (settings.spriteAlignment != (int)pivot || settings.spriteMeshType != SpriteMeshType.FullRect) changed = true;
        if (!changed) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = ppu;
        ti.filterMode = filter;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.alphaIsTransparency = true;
        ti.maxTextureSize = maxSize;
        ti.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)pivot;
        ti.SetTextureSettings(settings);
        ti.spriteBorder = border;
        ti.SaveAndReimport();
    }
}
