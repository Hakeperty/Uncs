using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

// Editor helpers for building maps out of the tiles in Assets/graphics/tiles.
//
//   Tools > Map Tiles > Build Tile Palette      -> (re)creates Assets/Tiles/Palette/Map Tiles.prefab
//   Tools > Map Tiles > Create Tilemap In Scene -> adds a Grid + Tilemap with collision, ready to paint
//
// The palette is also built automatically the first time the project opens if it doesn't exist yet.
// Then: Window > 2D > Tile Palette, pick "Map Tiles", select the "Map Tilemap" in the scene and paint.
[InitializeOnLoad]
public static class Map_tiles_tool
{
    const string SpriteFolder = "Assets/graphics/tiles";
    const string TileFolder = "Assets/Tiles";
    const string PaletteFolder = "Assets/Tiles/Palette";
    const string PalettePath = PaletteFolder + "/Map Tiles.prefab";
    const float CellSize = 4f; // tiles import at 16 px/unit, so one 64px tile = 4x4 units (about the player's height)
    const int PaletteColumns = 4;

    static Map_tiles_tool()
    {
        // build the palette once, after Unity has finished importing everything
        EditorApplication.delayCall += () =>
        {
            if (!File.Exists(PalettePath) && AssetDatabase.IsValidFolder(SpriteFolder))
                BuildPalette();
        };
    }

    [MenuItem("Tools/Map Tiles/Build Tile Palette")]
    public static void BuildPalette()
    {
        List<TileBase> tiles = EnsureTiles();
        if (tiles.Count == 0)
        {
            Debug.LogWarning($"[Map Tiles] No sprites found in {SpriteFolder}.");
            return;
        }

        EnsureFolder(PaletteFolder);
        if (File.Exists(PalettePath)) AssetDatabase.DeleteAsset(PalettePath);

        // a palette is just a prefab: Grid -> Tilemap layer with the tiles laid out, plus a GridPalette sub-asset
        var root = new GameObject("Map Tiles");
        var grid = root.AddComponent<Grid>();
        grid.cellSize = new Vector3(CellSize, CellSize, 0f);

        var layer = new GameObject("Layer1");
        layer.transform.SetParent(root.transform, false);
        var tilemap = layer.AddComponent<Tilemap>();
        layer.AddComponent<TilemapRenderer>();

        for (int i = 0; i < tiles.Count; i++)
            tilemap.SetTile(new Vector3Int(i % PaletteColumns, -(i / PaletteColumns), 0), tiles[i]);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PalettePath);
        Object.DestroyImmediate(root);

        // The GridPalette settings asset is what makes the Tile Palette window list this prefab.
        // Looked up by name so this script still compiles if Unity ever moves the class.
        System.Type paletteType = FindType("UnityEditor.Tilemaps.GridPalette");
        if (paletteType != null)
        {
            var palette = ScriptableObject.CreateInstance(paletteType);
            palette.name = "Palette Settings";
            AssetDatabase.AddObjectToAsset(palette, prefab);
        }
        else
        {
            Debug.LogWarning("[Map Tiles] Couldn't find GridPalette - make the palette by hand: Tile Palette window > Create New Palette, then drag the Assets/Tiles folder into it.");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[Map Tiles] Built tile palette with {tiles.Count} tiles at {PalettePath}. Open it from Window > 2D > Tile Palette.");
    }

    // One Tile asset per sprite in the tiles folder. Existing tiles (by sprite) are reused, missing ones are created.
    static List<TileBase> EnsureTiles()
    {
        EnsureFolder(TileFolder);

        var bySprite = new Dictionary<Sprite, TileBase>();
        foreach (string guid in AssetDatabase.FindAssets("t:Tile", new[] { TileFolder }))
        {
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(AssetDatabase.GUIDToAssetPath(guid));
            if (tile != null && tile.sprite != null && !bySprite.ContainsKey(tile.sprite)) bySprite.Add(tile.sprite, tile);
        }

        var result = new List<TileBase>();
        foreach (string guid in AssetDatabase.FindAssets("t:Sprite", new[] { SpriteFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(o is Sprite sprite) || result.Exists(t => t is Tile tt && tt.sprite == sprite)) continue;

                if (!bySprite.TryGetValue(sprite, out TileBase tile))
                {
                    var newTile = ScriptableObject.CreateInstance<Tile>();
                    newTile.sprite = sprite;
                    newTile.colliderType = Tile.ColliderType.Sprite;
                    string tilePath = AssetDatabase.GenerateUniqueAssetPath($"{TileFolder}/{sprite.name}.asset");
                    AssetDatabase.CreateAsset(newTile, tilePath);
                    tile = newTile;
                }
                result.Add(tile);
            }
        }

        result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        return result;
    }

    [MenuItem("Tools/Map Tiles/Create Tilemap In Scene")]
    public static void CreateTilemapInScene()
    {
        var gridGO = new GameObject("Map Grid");
        Undo.RegisterCreatedObjectUndo(gridGO, "Create Map Tilemap");
        var grid = gridGO.AddComponent<Grid>();
        grid.cellSize = new Vector3(CellSize, CellSize, 0f);

        var mapGO = new GameObject("Map Tilemap");
        mapGO.transform.SetParent(gridGO.transform, false);
        mapGO.tag = "Map";
        mapGO.AddComponent<Tilemap>();
        mapGO.AddComponent<TilemapRenderer>();

        // one solid, merged collider for the whole map so the player doesn't snag on tile seams
        var body = mapGO.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;
        var composite = mapGO.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        var tilemapCollider = mapGO.AddComponent<TilemapCollider2D>();
        tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

        Selection.activeGameObject = mapGO;
        Debug.Log("[Map Tiles] Created 'Map Grid/Map Tilemap'. Open Window > 2D > Tile Palette, choose 'Map Tiles' and paint.");
    }

    static System.Type FindType(string fullName)
    {
        foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            var t = asm.GetType(fullName);
            if (t != null) return t;
        }
        return null;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
