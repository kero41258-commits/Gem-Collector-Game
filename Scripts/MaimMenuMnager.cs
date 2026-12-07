using UnityEngine;
using UnityEngine.SceneManagement;

public class MaimMenuMnager : MonoBehaviour
{
    public void StartGame()
    {
        SceneManager.LoadScene("SampleScene");
    }

    public void QuitGame()
    {
        Debug.Log("Exiting Game...");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}

// Kept for backward compatibility with scene button bindings
public class MainMenuManager : MaimMenuMnager { }
