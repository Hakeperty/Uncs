using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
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
        Tilemap map = CreateMapTilemap(Vector3.zero);
        Selection.activeGameObject = map.gameObject;
        Debug.Log("[Map Tiles] Created 'Map Grid/Map Tilemap'. Open Window > 2D > Tile Palette, choose 'Map Tiles' and paint.");
    }

    // ---------------------------------------------------------------------------------------------
    // Convert the blocked-out level (pink floors + yellow walls) into tiles.
    //   pink   -> dark ground set: Ground_Top on the surface row, Ground_Fill below
    //   yellow -> green set as a wall: Grass_Top_Corner on top, Grass_Side on the edges
    //             (mirrored on the right), Grass_Fill in the middle
    // The old blocks are switched off (not deleted), and Ctrl+Z undoes the whole thing.
    // ---------------------------------------------------------------------------------------------
    const float GroundSurfaceDrop = 26f / 16f; // Ground_Top's grass line is 26px below the tile top = 1.625 units

    [MenuItem("Tools/Map Tiles/Convert Pink + Yellow Blocks To Tiles")]
    public static void ConvertBlockoutToTiles()
    {
        var floors = new List<SpriteRenderer>();
        var walls = new List<SpriteRenderer>();
        foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
        {
            if (!sr.enabled || !sr.gameObject.activeInHierarchy) continue;
            if (sr.GetComponentInParent<Grid>() != null) continue; // already tiles
            if (sr.CompareTag("Player") || sr.CompareTag("Enemy")) continue;

            Color c = sr.color;
            if (c.r > 0.7f && c.g < 0.4f && c.b > 0.7f) floors.Add(sr);       // pink
            else if (c.r > 0.7f && c.g > 0.7f && c.b < 0.4f) walls.Add(sr);   // yellow
        }

        if (floors.Count == 0 && walls.Count == 0)
        {
            Debug.LogWarning("[Map Tiles] No pink or yellow blocks found in the open scene.");
            return;
        }

        Tile groundTop = GetTile("Ground_Top", "New_Piskel_1", Tile.ColliderType.Sprite);
        Tile groundFill = GetTile("Ground_Fill", "New_Piskel_2", Tile.ColliderType.Grid);
        Tile wallTop = GetTile("Grass_Top_Corner", "profilvecka_1", Tile.ColliderType.Sprite);
        Tile wallSide = GetTile("Grass_Side", "profilvecka_3", Tile.ColliderType.Grid);
        Tile wallFill = GetTile("Grass_Fill", "profilvecka_4", Tile.ColliderType.Grid);
        if (groundTop == null || groundFill == null || wallTop == null || wallSide == null || wallFill == null)
        {
            Debug.LogError("[Map Tiles] Couldn't load the tile sprites from " + SpriteFolder + ".");
            return;
        }

        // Line the grid up so the floors move as little as possible:
        // y so each floor's top lands on Ground_Top's grass line, x so block edges land on cell edges.
        float oy = BestOffset(floors.ConvertAll(f => f.bounds.max.y + GroundSurfaceDrop));
        var xEdges = new List<float>();
        foreach (var f in floors) { xEdges.Add(f.bounds.min.x); xEdges.Add(f.bounds.max.x); }
        foreach (var w in walls) { xEdges.Add(w.bounds.min.x); xEdges.Add(w.bounds.max.x); }
        float ox = BestOffset(xEdges);

        Tilemap map = CreateMapTilemap(new Vector3(ox, oy, 0f));
        Undo.RegisterCompleteObjectUndo(map, "Convert blocks to tiles");
        var mirror = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));
        float maxShift = 0f;

        foreach (var f in floors)
        {
            Bounds b = f.bounds;
            ColumnRange(b, ox, out int c0, out int c1);
            int top = Mathf.RoundToInt((b.max.y + GroundSurfaceDrop - oy) / CellSize) - 1; // row whose grass line is nearest the floor top
            int rows = Mathf.Max(1, Mathf.RoundToInt(b.size.y / CellSize));

            for (int c = c0; c < c1; c++)
                for (int r = top; r > top - rows; r--)
                    map.SetTile(new Vector3Int(c, r, 0), r == top ? groundTop : groundFill);

            float shift = (oy + (top + 1) * CellSize - GroundSurfaceDrop) - b.max.y;
            maxShift = Mathf.Max(maxShift, Mathf.Abs(shift));
            Debug.Log($"[Map Tiles] {f.name}: {c1 - c0}x{rows} tiles, floor top moved {shift:+0.00;-0.00} units");
        }

        // walls go on last so they sit over the floor they stand on
        foreach (var w in walls)
        {
            Bounds b = w.bounds;
            ColumnRange(b, ox, out int c0, out int c1);
            int r0 = Mathf.RoundToInt((b.min.y - oy) / CellSize);
            int r1 = Mathf.Max(r0 + 1, Mathf.RoundToInt((b.max.y - oy) / CellSize));

            for (int c = c0; c < c1; c++)
            {
                bool left = c == c0, right = c == c1 - 1 && c1 - c0 > 1;
                for (int r = r0; r < r1; r++)
                {
                    var pos = new Vector3Int(c, r, 0);
                    bool isTop = r == r1 - 1;
                    Tile t = isTop && (left || right) ? wallTop : (left || right) ? wallSide : wallFill;
                    map.SetTile(pos, t);
                    if (right) map.SetTransformMatrix(pos, mirror); // right edge faces the other way
                }
            }
            Debug.Log($"[Map Tiles] {w.name}: wall {c1 - c0}x{r1 - r0} tiles");
        }

        // switch the old blocks off (kept in the scene so nothing is lost)
        foreach (var sr in floors) { Undo.RecordObject(sr.gameObject, "Convert blocks to tiles"); sr.gameObject.SetActive(false); }
        foreach (var sr in walls) { Undo.RecordObject(sr.gameObject, "Convert blocks to tiles"); sr.gameObject.SetActive(false); }

        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        Selection.activeGameObject = map.gameObject;
        Debug.Log($"[Map Tiles] Converted {floors.Count} floors and {walls.Count} walls into tiles (biggest height change {maxShift:0.00} units). " +
                  "Old blocks are switched off - delete them once you're happy. Remember to save the scene.");
    }

    static void ColumnRange(Bounds b, float ox, out int c0, out int c1)
    {
        c0 = Mathf.RoundToInt((b.min.x - ox) / CellSize);
        c1 = Mathf.RoundToInt((b.max.x - ox) / CellSize);
        if (c1 <= c0) c1 = c0 + 1;
    }

    // Grid offset in [0, CellSize) that puts the given values closest to grid lines (smallest worst-case error).
    static float BestOffset(List<float> values)
    {
        if (values.Count == 0) return 0f;
        float best = 0f, bestErr = float.MaxValue;
        for (float o = 0f; o < CellSize; o += 0.01f)
        {
            float worst = 0f, sum = 0f;
            foreach (float v in values)
            {
                float d = Mathf.Abs(v - o - Mathf.Round((v - o) / CellSize) * CellSize);
                worst = Mathf.Max(worst, d);
                sum += d;
            }
            float err = worst * 100f + sum; // mostly the worst case, ties broken by the average
            if (err < bestErr) { bestErr = err; best = o; }
        }
        return best;
    }

    // Loads Assets/Tiles/<name>.asset, or makes it from the sprite if it's missing.
    static Tile GetTile(string name, string spriteFile, Tile.ColliderType collider)
    {
        string path = $"{TileFolder}/{name}.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile != null) return tile;

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpriteFolder}/{spriteFile}.png");
        if (sprite == null) return null;

        EnsureFolder(TileFolder);
        tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = collider;
        AssetDatabase.CreateAsset(tile, path);
        return tile;
    }

    // Finds "Map Grid/Map Tilemap" in the open scene, or creates it with collision set up.
    static Tilemap CreateMapTilemap(Vector3 gridPosition)
    {
        var existing = GameObject.Find("Map Grid/Map Tilemap");
        if (existing != null && existing.GetComponent<Tilemap>() != null)
        {
            Undo.RecordObject(existing.transform.parent, "Move map grid");
            existing.transform.parent.position = gridPosition;
            return existing.GetComponent<Tilemap>();
        }

        var gridGO = new GameObject("Map Grid");
        Undo.RegisterCreatedObjectUndo(gridGO, "Create Map Tilemap");
        gridGO.transform.position = gridPosition;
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

        return mapGO.GetComponent<Tilemap>();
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
