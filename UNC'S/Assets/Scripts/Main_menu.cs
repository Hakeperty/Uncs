using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Main_menu : MonoBehaviour
{
    public GameObject menu;
    public GameObject credits;

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("quit!");
    }

    public void Credits()
    {
        credits.SetActive(false);
    }

    public void BackToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}
