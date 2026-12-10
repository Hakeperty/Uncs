using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class Main_menu : MonoBehaviour
{
    public GameObject menu;
    public GameObject credits;
    public GameObject gameOver;
    public string currentScene;
    public float titleImageHeight = 170f;   // height, in reference pixels, of the logo on the menu
    public float titleTopMargin = 60f;      // how far below the top screen edge the logo sits (move it down/up)

    private void Start()
    {
        // A fresh run starts every time SampleScene loads (including RESTART): clear the
        // per-run counters so the game-over summary only ever shows the current run.
        // Guarded by scene name so mid-run level transitions (Lvl 2) keep their totals.
        if (SceneManager.GetActiveScene().name == "SampleScene")
        {
            Coin_manager.Reset();
            Enemy_drops.Reset();
        }

        if (menu != null) menu.SetActive(true);
        if (credits != null) credits.SetActive(false);

        ReplacePlaceholderTitle();
    }

    // The menu scene ships with a placeholder "WORKING TITLE" label (legacy Text or
    // TextMeshPro); swap it for the real logo image (title.png, loaded from Resources like
    // the Coin prefab) so the canvas shows art instead of text. Falls back to leaving the
    // text alone if the logo is missing.
    void ReplacePlaceholderTitle()
    {
        var logo = Resources.Load<Sprite>("title");
        if (logo == null) return;

        foreach (var lbl in FindObjectsByType<Text>(FindObjectsSortMode.None))
            if (IsPlaceholder(lbl.text)) SwapForLogo(lbl);

        foreach (var tmp in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            if (IsPlaceholder(tmp.text)) SwapForLogo(tmp);
    }

    static bool IsPlaceholder(string text) =>
        text != null && text.Trim().Equals("WORKING TITLE", StringComparison.OrdinalIgnoreCase);

    void SwapForLogo(Graphic placeholder)
    {
        var logo = Resources.Load<Sprite>("title");
        if (logo == null || placeholder == null) return;

        // A GameObject can only hold one Graphic, so the logo lives on a new child
        // instead of being added onto the placeholder text object.
        var logoGO = new GameObject("TitleLogo");
        // Parent to the canvas root (not the placeholder) so the anchors below are true
        // screen-space: parenting to the placeholder put the logo mid-menu, over the buttons.
        var canvas = placeholder.GetComponentInParent<Canvas>();
        logoGO.transform.SetParent(canvas != null ? (Transform)canvas.transform : placeholder.transform, false);

        var rect = logoGO.AddComponent<RectTransform>();
        // Deterministic placement: pin to the top-centre of the screen so the logo can
        // never end up off-screen. titleTopMargin pushes it down, titleImageHeight sizes it.
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -titleTopMargin);

        // size the logo like the splash title: fixed height, aspect kept, width capped
        float aspect = logo.rect.width / Mathf.Max(1f, logo.rect.height);
        float h = titleImageHeight;
        float w = h * aspect;
        if (w > 1400f) { w = 1400f; h = w / aspect; }
        rect.sizeDelta = new Vector2(w, h);

        var img = logoGO.AddComponent<Image>();
        img.sprite = logo;
        img.preserveAspect = true;
        img.color = Color.white;

        placeholder.enabled = false; // hide the placeholder text but keep its rect/position
    }

    // reloads the checkpoint scene (the last portal teleported into) to restart after death
    public void ReloadLevel()
    {
        string scene = string.IsNullOrEmpty(Portal.LastCheckpointScene) ? currentScene : Portal.LastCheckpointScene;
        SceneManager.LoadScene(scene);
    }

    public void GameOver()
    {
        // guard: this can fire from Player_controller.OnDisable during scene teardown,
        // when the game-over panel may already be destroyed (MissingReferenceException crash)
        if (gameOver == null) return;

        gameOver.SetActive(true);

        // Build the run summary once (coins / enemies / time) and refresh its numbers.
        var stats = gameOver.GetComponent<GameOver_stats>();
        if (stats == null) stats = gameOver.AddComponent<GameOver_stats>();
        stats.Refresh();
    }

    public void ExitGame()
    {
        Debug.Log("quit!");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Switches to credit screen
    public void Credits()
    {
        credits.SetActive(true);
        menu.SetActive(false);
    }

    public void BackToMenu()
    {
        credits.SetActive(false);
        menu.SetActive(true);
    }

    public void EnterMainMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }

    // Switches to first level (SampleScene)
    public void Play()
    {
        SceneManager.LoadScene("SampleScene");
    }
}
