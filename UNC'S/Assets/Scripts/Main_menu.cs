using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Main_menu : MonoBehaviour
{
    public GameObject menu;
    public GameObject credits;
    public GameObject gameOver;
    public string currentScene;

    private void Start()
    {
        if (menu != null) menu.SetActive(true);
        if (credits != null) credits.SetActive(false);
    }

    // reloads the current scene to restart level
    public void ReloadLevel()
    {
        SceneManager.LoadScene(currentScene);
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
