using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Repairs the extras prefabs whose hand-written YAML referenced sprites with a fileID
// that never resolved (red squares). Runs once after compile, or via Tools > Fix Extras Sprites.
public static class FixExtrasSprites
{
    private const string PrefsKey = "FixExtrasSpritesDone_v2";

    // prefab name -> texture path (relative to Assets/)
    private static readonly Dictionary<string, string> Map = new Dictionary<string, string>
    {
        { "extras1_0", "Assets/graphics/extras/extras1_0.png" },
        { "extras2_0", "Assets/graphics/extras/extras2_0.png" },
        { "extras2_1", "Assets/graphics/extras/extras2_1.png" },
        { "extras2_2", "Assets/graphics/extras/extras2_2.png" },
        { "extras2_3", "Assets/graphics/extras/extras2_3.png" },
        { "extras2_4", "Assets/graphics/extras/extras2_4.png" },
        { "extras2_5", "Assets/graphics/extras/extras2_5.png" },
    };

    [InitializeOnLoadMethod]
    private static void RunOnce()
    {
        if (EditorPrefs.HasKey(PrefsKey)) return;
        Repair();
    }

    [MenuItem("Tools/Fix Extras Sprites")]
    private static void MenuRepair()
    {
        EditorPrefs.DeleteKey(PrefsKey);
        Repair();
    }

    private static void Repair()
    {
        int fixedCount = 0;
        var missingTextures = new List<string>();

        foreach (var kv in Map)
        {
            string prefabPath = "Assets/Prefabs/Extras/" + kv.Key + ".prefab";
            Sprite sprite = LoadSprite(kv.Value);
            if (sprite == null)
            {
                missingTextures.Add(kv.Value);
                continue;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogWarning("[FixExtrasSprites] prefab not found: " + prefabPath);
                continue;
            }

            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr.sprite != sprite)
                {
                    sr.sprite = sprite;
                    EditorUtility.SetDirty(sr);
                    fixedCount++;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        // Also repair instances already placed in open scenes (the red squares).
        var loadedScenes = new List<UnityEngine.SceneManagement.Scene>(UnityEngine.SceneManagement.SceneManager.sceneCount);
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            loadedScenes.Add(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i));

        foreach (var scene in loadedScenes)
        {
            if (!scene.isLoaded) continue;
            foreach (var sr in Resources.FindObjectsOfTypeAll<SpriteRenderer>())
            {
                if (sr.gameObject.scene != scene) continue;
                string n = sr.name;
                foreach (var kv in Map)
                {
                    if (!n.StartsWith(kv.Key)) continue;
                    Sprite sprite = LoadSprite(kv.Value);
                    if (sprite != null && sr.sprite != sprite)
                    {
                        sr.sprite = sprite;
                        EditorUtility.SetDirty(sr.gameObject);
                        fixedCount++;
                    }
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[FixExtrasSprites] repaired " + fixedCount + " sprite references." +
                  (missingTextures.Count > 0 ? " Missing textures: " + string.Join(", ", missingTextures) : ""));
    }

    // Loads the main sprite of a texture; forces a reimport first if needed, and falls back
    // to building a sprite from the raw texture when the importer didn't produce one.
    private static Sprite LoadSprite(string texturePath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
        if (sprite != null) return sprite;

        // Force Unity to actually import this file as a sprite.
        AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        sprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
        if (sprite != null) return sprite;

        // Last resort: the texture imported but produced no sprite sub-asset.
        Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (tex == null) return null;

        Debug.LogWarning("[FixExtrasSprites] no sprite sub-asset for " + texturePath + ", building one from the texture.");
        sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 64f);
        sprite.name = System.IO.Path.GetFileNameWithoutExtension(texturePath) + "_0";
        return sprite;
    }
}