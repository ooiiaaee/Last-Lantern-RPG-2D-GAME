using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class HouseFurnish
{
    const string HouseScene = "Assets/Scenes/House.unity";

    [MenuItem("Tools/Prologue/Refurnish House")]
    public static void Menu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("House", "Stop Play mode first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Patch();
    }

    public static void Patch()
    {
        try
        {
            var scene = EditorSceneManager.OpenScene(HouseScene, OpenSceneMode.Single);
            var grid = GameObject.Find("Grid");
            var furn = grid != null ? grid.transform.Find("Furniture")?.GetComponent<Tilemap>() : null;
            Furnish(furn);
            var player = GameObject.FindWithTag("Player");
            if (player != null) player.transform.position = new Vector3(-3.4f, 0.75f, 0f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("HouseFurnish: house refurnished");
        }
        catch (System.Exception ex) { Debug.LogError("HouseFurnish: failed - " + ex); }
    }

    public static void Furnish(Tilemap furn)
    {
        if (furn != null) furn.ClearAllTiles();
        var old = GameObject.Find("InteriorFurniture");
        if (old != null) Object.DestroyImmediate(old);
        InteriorProp.Reset();

        const float Big = 1.5f, Small = 1.3f, Wall = 2f, Left = -4f, Right = 5f;
        float x = InteriorProp.BackWall("props_7", Left + 0.02f, Wall, Big, true);
        InteriorProp.BackWall("interior_17", x + 0.08f, Wall, Small, true);
        float r = InteriorProp.BackWall("interior_13", Right - 0.02f, Wall, Big, false);
        InteriorProp.BackWall("props_6", r - 0.1f, Wall, Big, false);
        InteriorProp.Free("props_4", 3.0f, -0.9f, Big);
        InteriorProp.Free("props_5", 1.75f, -0.85f, Small);
        InteriorProp.Free("props_5", 4.25f, -0.85f, Small);
        InteriorProp.SideWall("props_2", Left + 0.02f, -2.95f, Small, true);
        InteriorProp.SideWall("props_0", Right - 0.02f, -2.95f, Small, false);
    }
}
