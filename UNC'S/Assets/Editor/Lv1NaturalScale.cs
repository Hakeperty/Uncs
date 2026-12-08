using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Lv1NaturalScale
{
    [MenuItem("Tools/Map Tiles/Lv1 Match Natural Background Scale")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "lv 1")
        {
            Debug.LogError("[LV1 SCALE] Refusing to run outside lv 1.");
            return;
        }

        var existing = GameObject.Find("LV1_ScaleRoot");
        if (existing != null && existing.name != "LV1_ScaledNatural")
        {
            const float normalizeScale = 1f / 111f;

            foreach (Transform child in existing.transform)
            {
                Undo.RecordObject(child, "Scale lv1 gameplay branch");
                child.localPosition *= normalizeScale;
                Vector3 lossy = child.lossyScale;
                child.localScale = Vector3.Scale(lossy, new Vector3(normalizeScale, normalizeScale, normalizeScale));
                NormalizeChildPositions(child);
            }

            existing.transform.localScale = Vector3.one;
            existing.name = "LV1_ScaledNatural";
            MatchBackground();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LV1 SCALE] Uniformly scaled the existing lv1 gameplay hierarchy.");
            return;
        }
        if (existing != null && existing.name == "LV1_ScaledNatural")
        {
            MatchBackground();
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LV1 SCALE] lv1 is already at natural background scale.");
            return;
        }

        const float s = 1f / 111f;
        var root = new GameObject("LV1_ScaleRoot");
        Undo.RegisterCreatedObjectUndo(root, "Create lv1 natural scale root");
        root.transform.position = Vector3.zero;
        root.transform.localScale = new Vector3(s, s, s);

        var excluded = new HashSet<string>
        {
            "Main Camera", "Global Light 2D", "EventSystem", "Manager_obj",
            "Background Music Player", "Cinemachine", "LV1_Background", "LV1_ScaleRoot"
        };

        foreach (var go in scene.GetRootGameObjects())
        {
            if (excluded.Contains(go.name)) continue;
            Undo.SetTransformParent(go.transform, root.transform, "Scale lv1 content to background");
        }

        MatchBackground();

        var camGO = GameObject.Find("Main Camera");
        if (camGO != null)
        {
            Undo.RecordObject(camGO.transform, "Scale lv1 camera framing");
            camGO.transform.position = new Vector3(2f, -0.2f, -10f);
            var cam = camGO.GetComponent<Camera>();
            if (cam != null)
            {
                Undo.RecordObject(cam, "Set lv1 camera orthographic size");
                cam.orthographic = true;
                cam.orthographicSize = 1.55f;
            }
        }

        bool saved = EditorSceneManager.SaveScene(scene);
        Debug.Log($"[LV1 SCALE] Applied uniform 1/111 scale to lv1 gameplay objects and matched background; saved={saved}");
    }

    static void NormalizeChildPositions(Transform t)
    {
        const float s = 1f / 111f;
        foreach (Transform child in t)
        {
            Undo.RecordObject(child, "Normalize lv1 descendant position");
            child.localPosition *= s;
            NormalizeChildPositions(child);
        }
    }

    static void NormalizeHierarchy(Transform t)
    {
        const float s = 1f / 111f;
        Undo.RecordObject(t, "Normalize lv1 object position");
        t.localPosition *= s;
        foreach (Transform child in t)
            NormalizeHierarchyPositions(child);
    }

    static void NormalizeHierarchyPositions(Transform t)
    {
        const float s = 1f / 111f;
        Undo.RecordObject(t, "Normalize lv1 child position");
        t.localPosition *= s;
        foreach (Transform child in t)
            NormalizeHierarchyPositions(child);
    }

    static void MatchBackground()
    {
        var old = GameObject.Find("LV1_Background");
        if (old != null)
        {
            Undo.DestroyObjectImmediate(old);
        }

        Sprite backgroundSprite = null;
        const string path = "Assets/graphics/background_profilvecka_2026.png";
        foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (o is Sprite s)
            {
                backgroundSprite = s;
                break;
            }
        }

        if (backgroundSprite == null)
        {
            Debug.LogError("[LV1 SCALE] Background sprite not found.");
            return;
        }

        var bg = new GameObject("LV1_Background");
        Undo.RegisterCreatedObjectUndo(bg, "Create natural lv1 background");
        bg.transform.position = new Vector3(2f, -0.2f, 20f);
        bg.transform.localScale = Vector3.one;
        var sr = Undo.AddComponent<SpriteRenderer>(bg);
        sr.sprite = backgroundSprite;
        sr.sortingLayerName = "Default";
        sr.sortingOrder = -100;
        sr.drawMode = SpriteDrawMode.Simple;
        sr.color = Color.white;
    }
}