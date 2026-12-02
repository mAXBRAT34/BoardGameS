using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Attach to MainMenu > ScriptHolder and call OpenCharacterSelection() from START.</summary>
public class CirksSceneNavigation : MonoBehaviour
{
    public void OpenCharacterSelection()
    {
        CirksSceneFlow.Go("CharacterSelect");
    }

    public void BackToMainMenu()
    {
        CirksSceneFlow.Go("MainMenu");
    }
}
