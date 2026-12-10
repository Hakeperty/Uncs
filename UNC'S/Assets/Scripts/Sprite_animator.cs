using System;
using System.Collections.Generic;
using UnityEngine;

// Plays animations straight from a sprite sheet laid out as a grid of equal cells
// (our sheets are 64x64 cells, read left->right, top->bottom).
//
// The art is drawn on a child "Visual" object that is sized to fit this object's BoxCollider2D,
// so the character keeps the right proportions even if the GameObject is scaled unevenly,
// and the collider never changes size when the art changes.
public class Sprite_animator : MonoBehaviour
{
    [Serializable]
    public class Clip
    {
        public string name = "idle";
        public Texture2D sheet;       // the sprite sheet png
        public int startFrame = 0;    // first cell to use (0 = top-left)
        public int frameCount = 1;    // how many cells in a row to play
        public float fps = 10f;
        public bool loop = true;
        public int cellPixels = 0;    // frame size for this sheet; 0 = use the animator's default (64)

        [NonSerialized] public Sprite[] frames;
    }

    [Header("Clips (first one plays on start)")]
    public List<Clip> clips = new List<Clip>();

    [Header("Sprint clip (auto-loaded from Resources, empty path disables it)")]
    public string sprintResourcesPath = "lil_gibbs_running"; // Assets/Resources/lil_gibbs_running.png
    public float sprintFps = 12f;
    public int sprintCellPixels = 128; // frame size inside the sprint sheet (it's a grid of equal cells)

    [Header("Wall jump clip (single tall image, auto-loaded from Resources)")]
    public string wallJumpResourcesPath = "lil_gibbs_walljump"; // Assets/Resources/lil_gibbs_walljump.png

    [Header("Sheet layout")]
    public int cellPixels = 64;       // size of one frame in the sheet

    [Header("Fit to collider")]
    public int bodyPixelHeight = 58;  // how tall the character is inside a cell, in pixels
    public int footPixel = 3;         // pixels between the bottom of the cell and the character's feet
    public float sizeMultiplier = 1f; // tweak if the art looks too big/small for the hitbox
    public bool artFacesRight = true; // which way the character looks in the png

    [Header("Rendering")]
    public int sortingOrder = 5;

    public SpriteRenderer Visual { get; private set; }
    public string CurrentClip => current != null ? current.name : "";
    public bool IsFinished => current != null && !current.loop && frame >= current.frames.Length - 1 && timer >= 1f / current.fps;

    private readonly Dictionary<string, Clip> lookup = new Dictionary<string, Clip>();
    private Clip current;
    private int frame;
    private float timer;

    void Awake()
    {
        BuildVisual();

        foreach (var clip in clips)
        {
            if (clip.sheet == null) continue;
            clip.frames = Slice(clip.sheet, clip.startFrame, clip.frameCount, clip.cellPixels > 0 ? clip.cellPixels : cellPixels);
            lookup[clip.name] = clip;
        }

        TryAddSprintClip(); // sprint art lives in Resources so it works everywhere without inspector setup
        TryAddWallJumpClip();

        if (clips.Count > 0) Play(clips[0].name);
    }

    // Registers a "sprint" clip from lil_gibbs_running.png. The importer's auto-sliced sub-sprites
    // have inconsistent bounds/pivots (the frames jitter when played), so instead we slice the raw
    // texture as a uniform grid here - every frame gets the same size and a bottom-centre pivot -
    // and skip fully transparent cells so empty grid slots don't flash blank frames mid-cycle.
    // Skipped silently when the png is missing or a clip with that name already exists.
    void TryAddSprintClip()
    {
        if (string.IsNullOrEmpty(sprintResourcesPath)) return;
        if (lookup.ContainsKey("sprint")) return;

        var tex = Resources.Load<Texture2D>(sprintResourcesPath);
        if (tex == null) return;

        int cell = sprintCellPixels > 0 ? sprintCellPixels : cellPixels;
        int cellsX = Mathf.Max(1, tex.width / cell);
        int cellsY = Mathf.Max(1, tex.height / cell);
        var all = Slice(tex, 0, cellsX * cellsY, cell);

        // drop empty cells (e.g. unused grid slots) so the cycle never shows a blank frame.
        // Needs "Read/Write Enabled" on the texture import; if that's off, fall back to all frames.
        var frames = new List<Sprite>(all.Length);
        try
        {
            var pixels = tex.GetPixels32();
            foreach (var s in all)
                if (!IsCellEmpty(pixels, tex.width, s.rect)) frames.Add(s);
        }
        catch (ArgumentException)
        {
            Debug.LogWarning("[Sprite_animator] sprint texture is not readable - enabling Read/Write on it keeps empty grid slots out of the cycle.");
        }
        if (frames.Count == 0) frames.AddRange(all); // nothing but empty art, or unreadable - play everything

        var clip = new Clip { name = "sprint", frameCount = frames.Count, fps = sprintFps, loop = true };
        clip.frames = frames.ToArray();
        lookup[clip.name] = clip;
        clips.Add(clip);
    }

    // Registers a "walljump" clip from lil_gibbs_walljump.png. That sheet is ONE tall image
    // (the whole png is a single frame), so it's registered as a one-frame clip - the player
    // controller holds it while airborne after a wall jump. Skipped when the png is missing.
    void TryAddWallJumpClip()
    {
        if (string.IsNullOrEmpty(wallJumpResourcesPath)) return;
        if (lookup.ContainsKey("walljump")) return;

        var tex = Resources.Load<Texture2D>(wallJumpResourcesPath);
        if (tex == null) return;

        // bottom-centre pivot so FitToCollider's foot alignment works like the other clips
        var sprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0f),
            cellPixels > 0 ? cellPixels : 64, 0, SpriteMeshType.FullRect);
        sprite.name = tex.name + "_walljump";

        var clip = new Clip { name = "walljump", frameCount = 1, fps = 1f, loop = false };
        clip.frames = new[] { sprite };
        lookup[clip.name] = clip;
        clips.Add(clip);
    }

    // True when every pixel inside the cell rect is (near) fully transparent.
    static bool IsCellEmpty(Color32[] pixels, int textureWidth, Rect rect)
    {
        int x0 = (int)rect.xMin, y0 = (int)rect.yMin; // texture coords are bottom-up
        for (int y = y0; y < y0 + (int)rect.height; y++)
            for (int x = x0; x < x0 + (int)rect.width; x++)
                if (pixels[y * textureWidth + x].a > 8) return false;
        return true;
    }

    void BuildVisual()
    {
        // hide the old placeholder square, but keep the GameObject's collider/physics as they are
        var placeholder = GetComponent<SpriteRenderer>();
        if (placeholder != null) placeholder.enabled = false;

        var go = new GameObject("Visual");
        go.transform.SetParent(transform, false);
        Visual = go.AddComponent<SpriteRenderer>();
        Visual.sortingOrder = sortingOrder;
        if (placeholder != null) Visual.sortingLayerID = placeholder.sortingLayerID;

        FitToCollider();
    }

    // Scale + place the visual so the character's body is as tall as the collider and stands on its bottom edge.
    public void FitToCollider()
    {
        if (Visual == null) return;

        Vector3 lossy = transform.lossyScale;
        float sx = Mathf.Abs(lossy.x) < 0.0001f ? 1f : Mathf.Abs(lossy.x);
        float sy = Mathf.Abs(lossy.y) < 0.0001f ? 1f : Mathf.Abs(lossy.y);

        // collider bounds in local space (falls back to a 1x1 box)
        Vector2 size = Vector2.one, offset = Vector2.zero;
        var box = GetComponent<BoxCollider2D>();
        if (box != null) { size = box.size; offset = box.offset; }

        float worldBodyHeight = size.y * sy;
        float worldCell = worldBodyHeight * cellPixels / Mathf.Max(1, bodyPixelHeight) * sizeMultiplier; // 1 cell = 1 unit at our ppu

        // undo the parent's (possibly uneven) scale so the art keeps its real proportions
        Visual.transform.localScale = new Vector3(worldCell / sx, worldCell / sy, 1f);

        float bottom = offset.y - size.y * 0.5f;                  // collider bottom, local space
        float feet = (float)footPixel / cellPixels * worldCell / sy; // feet padding in local units
        Visual.transform.localPosition = new Vector3(offset.x, bottom - feet, 0f);
    }

    // every cell becomes 1 world unit, so a 128px sheet drawn at 2x detail ends up the same size as a 64px one
    Sprite[] Slice(Texture2D tex, int start, int count, int cell)
    {
        // a sheet bigger than its import "Max Size" gets shrunk by Unity, which breaks the frame grid
        if (tex.width % cell != 0 || tex.height % cell != 0)
            Debug.LogWarning($"[Sprite_animator] '{tex.name}' is {tex.width}x{tex.height}, not a multiple of {cell}px frames. " +
                             "If the png is bigger, raise Max Size in its import settings.", this);

        int cols = Mathf.Max(1, tex.width / cell);
        var result = new Sprite[Mathf.Max(1, count)];
        for (int i = 0; i < result.Length; i++)
        {
            int index = start + i;
            int col = index % cols;
            int row = index / cols;
            // texture y starts at the bottom, our frame order starts at the top
            var rect = new Rect(col * cell, tex.height - (row + 1) * cell, cell, cell);
            result[i] = Sprite.Create(tex, rect, new Vector2(0.5f, 0f), cell, 0, SpriteMeshType.FullRect);
            result[i].name = tex.name + "_" + index;
        }
        return result;
    }

    public bool Has(string clipName) => lookup.ContainsKey(clipName);

    // Plays a clip. Calling Play with the clip that's already playing does nothing unless restart is true.
    public void Play(string clipName, bool restart = false)
    {
        if (!lookup.TryGetValue(clipName, out var clip)) return;
        if (clip == current && !restart) return;

        current = clip;
        frame = 0;
        timer = 0f;
        Visual.sprite = clip.frames[0];
    }

    public void SetFacing(int dir)
    {
        if (Visual == null || dir == 0) return;
        Visual.flipX = artFacesRight ? dir < 0 : dir > 0;
    }

    public void SetVisible(bool visible)
    {
        if (Visual != null) Visual.enabled = visible;
    }

    void Update()
    {
        if (current == null || current.frames.Length <= 1 || current.fps <= 0f) return;

        timer += Time.deltaTime;
        float frameTime = 1f / current.fps;
        while (timer >= frameTime)
        {
            if (frame < current.frames.Length - 1) frame++;
            else if (current.loop) frame = 0;
            else return; // one-shot clip holds its last frame (IsFinished becomes true)
            timer -= frameTime;
        }
        Visual.sprite = current.frames[frame];
    }
}
