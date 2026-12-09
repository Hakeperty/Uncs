using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Main_menu : MonoBehaviour
{
    public GameObject menu;
    public GameObject credits;

    private void Start()
    {
        menu.SetActive(true);
        credits.SetActive(false);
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

    // Switches to first level (SampleScene)
    public void Play()
    {
        SceneManager.LoadScene("SampleScene");
    }
}
