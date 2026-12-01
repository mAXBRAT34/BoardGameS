using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class CirksLeaderboardScreen : MonoBehaviour
{
    public CirksLeaderboardRow[] rows;
    public TMP_Text footerLabel;

    readonly CirksShowUI view = new CirksShowUI();
    List<CirksLeaderboardStore.Entry> records;
    void OnEnable() => Refresh();
    public void Refresh() => records = CirksLeaderboardStore.GetTopScores();
    void Start()
    {
        foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if(canvas.gameObject.scene==gameObject.scene)canvas.enabled=false;
    }
    void OnGUI()
    {
        CirksShowUI.Begin();
        if(view.Results(records,true)) UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}
