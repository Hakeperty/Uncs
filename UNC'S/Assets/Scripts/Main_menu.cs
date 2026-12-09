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
        menu.SetActive(true);
        credits.SetActive(false);
        gameObject.SetActive(false);
    }

    // reloads the current scene to restart level
    public void ReloadLevel()
    {
        SceneManager.LoadScene(currentScene);
    }

    public void GameOver()
    {
        gameOver.SetActive(true);
    }

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("quit!");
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
