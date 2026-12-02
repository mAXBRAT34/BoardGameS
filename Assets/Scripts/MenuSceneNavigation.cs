
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuSceneNavigation : MonoBehaviour
{
    public void OpenSettings()
    {
        CirksSceneFlow.Go("Settings");
    }

    public void BackToMainMenu()
    {
        CirksSceneFlow.Go("MainMenu");
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
