using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TimberTower;
public sealed class JengaResultsView
{
    readonly CirksShowUI ui=new CirksShowUI();
    JengaGame.MatchList data;
    bool history,confirm;
    Vector2 scroll;
    static readonly Color Ink=new Color(.27f,.18f,.12f);
    public void Refresh()
    {
        data=JengaGame.LoadClassicHistory();
        scroll=Vector2.zero;confirm=false;
    }
    sealed class Row{public string name;public int wins,points,games,hero=-1;}
    List<Row> Ranking()
    {
        var d=new Dictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
        foreach(var m in data.matches)
        {
            var names=m.playerNames??new[]{m.winner,m.loser};
            for(int i=0;i<names.Length;i++){
                string name=names[i];if(string.IsNullOrWhiteSpace(name))continue;
                if(!d.TryGetValue(name,out var r)){r=new Row{name=name};d.Add(name,r);}
                r.games++;if(string.Equals(m.winner,name,StringComparison.OrdinalIgnoreCase))r.wins++;
                if(m.playerScores!=null&&i<m.playerScores.Length)r.points+=m.playerScores[i];
                if(r.hero<0&&m.playerHeroes!=null&&i<m.playerHeroes.Length)r.hero=m.playerHeroes[i];
            }
        }
        return d.Values.OrderByDescending(r=>r.wins).ThenByDescending(r=>r.points).ThenBy(r=>r.name).ToList();
    }
    void T(Rect r,string s,int size=20)=>CirksShowUI.Text(r,s,size,Ink);
    public bool Draw()
    {
        if(data==null)Refresh();
        BoardGamesSession.Art(new Rect(0,0,CirksShowUI.W,CirksShowUI.H),"Night",ScaleMode.ScaleAndCrop);
        var p=ui.Panel(history?"JENGA HISTORY":"JENGA RANKING",760,560);
        if(ui.Button(new Rect(p.center.x-207,p.y+83,199,43),"RANKING")){history=false;scroll=Vector2.zero;}
        if(ui.Button(new Rect(p.center.x+8,p.y+83,199,43),"HISTORY")){history=true;scroll=Vector2.zero;}
        var view=new Rect(p.x+24,p.y+139,712,337);
        var ranks=history?null:Ranking();
        int n=history?data.matches.Count:ranks.Count;
        if(n==0)T(view,"Play Jenga to create your first result.",23);
        else{
            scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,690,Mathf.Max(337,n*76)));
            for(int i=0;i<n;i++){
                float y=i*76;
                BoardGamesSession.Art(new Rect(0,y,683,72),"Result");
                if(history){
                    var m=data.matches[i];
                    T(new Rect(5,y+2,673,30),m.date+"   •   "+CirksShowUI.Clock(Mathf.RoundToInt(m.seconds)),17);
                    T(new Rect(8,y+32,670,36),"Winner: "+m.winner+"   /   Lost: "+m.loser+"   /   Moves: "+m.moves,18);
                }else{
                    var r=ranks[i];
                    if(r.hero>=0)BoardGamesSession.DrawHero(new Rect(18,y+4,72,64),r.hero);
                    T(new Rect(93,y,245,72),"#"+(i+1)+"  "+r.name,21);
                    T(new Rect(340,y,110,72),r.wins+" wins",18);
                    T(new Rect(453,y,110,72),r.points+" P",18);
                    T(new Rect(566,y,110,72),r.games+" games",17);
                }
            }
            GUI.EndScrollView();
        }
        if(ui.Button(new Rect(p.x+545,p.y+493,185,48),confirm?"CONFIRM RESET":"RESET JENGA"))
        {
            if(confirm){JengaGame.ResetClassicHistory();Refresh();}
            else confirm=true;
        }
        return ui.Button(new Rect(p.center.x-115,p.yMax-67,230,48),"BACK");
    }
}
