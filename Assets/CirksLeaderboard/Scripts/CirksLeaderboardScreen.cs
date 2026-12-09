using System.Collections.Generic;
using TMPro;
using UnityEngine;
public class CirksLeaderboardScreen : MonoBehaviour
{
    public CirksLeaderboardRow[] rows;
    public TMP_Text footerLabel;
    readonly CirksShowUI view = new CirksShowUI();
    readonly JengaResultsView jenga = new JengaResultsView();
    List<CirksLeaderboardStore.Entry> records;
    bool showJenga, resetCirks;
    void OnEnable() {showJenga=BoardGamesSession.OpenJengaResults;BoardGamesSession.OpenJengaResults=false;Refresh();}
    public void Refresh() => records = CirksLeaderboardStore.GetTopScores();
    void Start()
    {
        foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if(canvas.gameObject.scene==gameObject.scene)canvas.enabled=false;
    }
    void OnGUI()
    {
        CirksShowUI.Begin();
        if(showJenga){if(jenga.Draw()) CirksSceneFlow.Go("MainMenu");}
        else if(view.Results(records,true)) CirksSceneFlow.Go("MainMenu");
        float x=(CirksShowUI.W-760)/2, y=(CirksShowUI.H-560)/2;
        if(view.Button(new Rect(x+18,y+13,135,47),"CIRKS")){showJenga=false;resetCirks=false;Refresh();}
        if(view.Button(new Rect(x+607,y+13,135,47),"JENGA")){showJenga=true;resetCirks=false;jenga.Refresh();}
        if(!showJenga)
        {
            if(view.Button(new Rect(x+545,y+493,185,48),resetCirks?"CONFIRM RESET":"RESET CIRKS"))
            {
                if(resetCirks){CirksLeaderboardStore.ResetResults();Refresh();view.ResetHistoryView();resetCirks=false;}
                else resetCirks=true;
            }
        }
    }
}
