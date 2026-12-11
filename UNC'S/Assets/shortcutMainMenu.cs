
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuShortcut : MonoBehaviour
{
    public string mainMenuScene = "MainMenu";

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            SceneManager.LoadScene("MainMenu");
        }
    }
}
