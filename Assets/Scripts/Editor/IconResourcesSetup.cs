using System.IO;
using UnityEditor;

[InitializeOnLoad]
static class IconResourcesSetup
{
    static IconResourcesSetup() { EditorApplication.delayCall += Run; }

    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Run; return; }
        foreach (var name in new[] { "icons_items", "icons_sword", "icons_crypt" })
        {
            string path = $"Assets/Resources/Icons/{name}.png";
            if (!File.Exists(path)) continue;
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null && imp.spriteImportMode == SpriteImportMode.Multiple && imp.spritesheet != null && imp.spritesheet.Length > 0) continue;
            PixelImport.SliceGrid(path, name, false);
        }
    }
}
