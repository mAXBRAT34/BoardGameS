
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

[RequireComponent(typeof(Button))]
public class SceneFadeTransition : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string targetScene = "Settings";

    [Header("Fade Settings")]
    [SerializeField] private float fadeDuration = 1f;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(StartTransition);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(StartTransition);
    }

    public void StartTransition()
    {
        CirksSceneFlow.Go(targetScene,fadeDuration);
    }
}
