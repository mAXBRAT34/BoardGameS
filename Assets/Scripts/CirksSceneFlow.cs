using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class CirksSceneFlow : MonoBehaviour
{
    static CirksSceneFlow instance;
    readonly List<Behaviour> parked = new List<Behaviour>();
    Scene board;
    bool busy, visiting;
    CanvasGroup shade;
    public static bool Busy => instance && instance.busy;
    public static bool VisitingSettings => instance && instance.visiting;

    public static void Go(string target,float duration=.42f)
    {
        if(Busy || !Application.CanStreamedLevelBeLoaded(target)) return;
        if(!instance)
        {
            var host=new GameObject("Cirks scene transition",typeof(RectTransform),typeof(Canvas),typeof(CanvasGroup),typeof(GraphicRaycaster));
            DontDestroyOnLoad(host);
            instance=host.AddComponent<CirksSceneFlow>();
            Canvas canvas=host.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=32765;
            instance.shade=host.GetComponent<CanvasGroup>();
            instance.shade.alpha=0;
            var image=new GameObject("Fade",typeof(RectTransform),typeof(Image));
            image.transform.SetParent(host.transform,false);
            var rt=(RectTransform)image.transform;
            rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;rt.offsetMin=rt.offsetMax=Vector2.zero;
            image.GetComponent<Image>().color=Color.black;
        }
        instance.StartCoroutine(instance.Change(target,Mathf.Clamp(duration,.12f,2f)));
    }
    IEnumerator Fade(float from,float to,float duration)
    {
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {
            shade.alpha=Mathf.SmoothStep(from,to,t/duration);
            yield return null;
        }
        shade.alpha=to;
    }
    IEnumerator Change(string target,float duration)
    {
        busy=true;
        shade.blocksRaycasts=true;
        yield return Fade(0,1,duration);
        Scene source=SceneManager.GetActiveScene();
        if(visiting && source.name=="Settings" && (target=="MainMenu" || target=="GameScene"))
        {
            SceneManager.SetActiveScene(board);
            yield return SceneManager.UnloadSceneAsync(source);
            foreach(var component in parked) if(component) component.enabled=true;
            parked.Clear();
            visiting=false;
        }
        else if(source.name=="GameScene" && target=="Settings" && Time.timeScale==0)
        {
            board=source;
            visiting=true;
            foreach(var root in board.GetRootGameObjects())
            {
                foreach(var c in root.GetComponentsInChildren<Camera>()) Park(c);
                foreach(var c in root.GetComponentsInChildren<AudioListener>()) Park(c);
                foreach(var c in root.GetComponentsInChildren<EventSystem>()) Park(c);
            }
            yield return SceneManager.LoadSceneAsync(target,LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(target));
        }
        else yield return SceneManager.LoadSceneAsync(target);
        yield return null;
        yield return Fade(1,0,duration);
        shade.blocksRaycasts=false;
        busy=false;
    }
    void Park(Behaviour b){if(b.enabled){b.enabled=false;parked.Add(b);}}
    // IMGUI is drawn above overlay canvases; fade the board HUD and results as well.
    void OnGUI()
    {
        if(!busy || Event.current.type!=EventType.Repaint)return;
        string active=SceneManager.GetActiveScene().name;
        if(active!="GameScene" && active!="Leaderboard" && active!="Jenga" && active!="CharacterSelect")return;
        GUI.depth=-32000;
        GUI.matrix=Matrix4x4.identity;
        GUI.color=new Color(0,0,0,shade.alpha);
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture);
    }
    void Update()
    {
        if(visiting && !busy && Input.GetKeyDown(KeyCode.Escape)) Go("GameScene");
    }
}
