using System.Collections.Generic;
using UnityEngine;

internal sealed class CirksShowUI
{
    readonly Dictionary<string,Texture2D> textures = new Dictionary<string,Texture2D>();
    Vector2 scroll;
    Texture2D Art(string name)
    {
        if(!textures.TryGetValue(name,out var tex))
            textures[name]=tex=Resources.Load<Texture2D>("CirksShow/"+name);
        return tex;
    }
    void Image(Rect rect,string art,ScaleMode mode=ScaleMode.StretchToFill)
    {
        var tex=Art(art);
        if(tex) GUI.DrawTexture(rect,tex,mode,true);
    }
    static readonly Color Ink=new Color(.27f,.18f,.12f);
    public static void Text(Rect rect,string text,int size,Color color,bool outline=false)
    {
        var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=size,richText=false,clipping=TextClipping.Clip};
        if(outline)
        {
            style.hover.textColor=style.active.textColor=style.focused.textColor=style.normal.textColor=new Color(.18f,.19f,.11f);
            foreach(var d in Shadows) GUI.Label(new Rect(rect.position+d,rect.size),text,style);
        }
        style.hover.textColor=style.active.textColor=style.focused.textColor=style.normal.textColor=color; GUI.Label(rect,text,style);
    }
    static readonly Vector2[] Shadows={Vector2.left*2,Vector2.right*2,Vector2.up*2,Vector2.down*2};
    public static float Scale => Mathf.Min(Screen.width/860f,Screen.height/620f);
    public static void Begin()
    {
        GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
        GUI.color=GUI.backgroundColor=GUI.contentColor=Color.white;
    }
    public static float W => Screen.width/Scale;
    public static float H => Screen.height/Scale;
    public bool Button(Rect rect,string text)
    {
        bool hover=rect.Contains(Event.current.mousePosition);
        GUI.color=hover?new Color(1f,1f,.84f):Color.white;
        Image(rect,"LeafButton");GUI.color=Color.white;
        Text(rect,text,Mathf.RoundToInt(rect.height*.39f),Color.white,true);
        return GUI.Button(rect,GUIContent.none,GUIStyle.none) && !CirksSceneFlow.Busy;
    }
    public Rect Panel(string title,float width,float height)
    {
        var r=new Rect((W-width)/2,(H-height)/2,width,height);
        GUI.color=new Color(.04f,.035f,.09f,.72f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=Color.white;
        Image(r,"Paper");
        var ribbon=new Rect(r.center.x-195,r.y+13,390,77);
        Image(ribbon,"Ribbon");Text(new Rect(ribbon.x,ribbon.y-7,ribbon.width,ribbon.height),title,30,Color.white,true);
        return r;
    }
    void Portrait(Rect slot,int hero)
    {
        var tex=Art("Hero"+hero);
        if(!tex)return;
        // Frame the head and shoulders, keeping the source pixel aspect.
        float crop=.74f;
        float width=slot.height*tex.width/(tex.height*crop);
        Rect frame=new Rect(slot.center.x-width*.5f,slot.y,width,slot.height);
        GUI.DrawTextureWithTexCoords(frame,tex,new Rect(0,1-crop,1,crop),true);
    }
    public void ResetHistoryView(){historySelected=false;history=null;matchIndex=0;historyScroll=Vector2.zero;scroll=Vector2.zero;}
    bool historySelected;
    int matchIndex;
    List<CirksLeaderboardStore.Match> history;
    Vector2 historyScroll;
    void History(Rect view)
    {
        if(history==null || history.Count==0)
        {
            Text(view,"Finish a new game to start your history.",22,Ink);
            return;
        }
        var game=history[matchIndex];
        bool canPrev=matchIndex>0, canNext=matchIndex+1<history.Count;
        if(canPrev && Button(new Rect(view.x,view.y,90,42),"NEWER")){matchIndex--;historyScroll=Vector2.zero;}
        if(canNext && Button(new Rect(view.xMax-90,view.y,90,42),"OLDER")){matchIndex++;historyScroll=Vector2.zero;}
        game=history[matchIndex];
        string date=new System.DateTime(game.finishedUtcTicks,System.DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        Text(new Rect(view.x+92,view.y,view.width-184,42),
            "Game "+(history.Count-matchIndex)+"   •   "+date+"   •   "+Clock(game.seconds),19,Ink);
        var list=new Rect(view.x,view.y+48,view.width,view.height-48);
        historyScroll=GUI.BeginScrollView(list,historyScroll,new Rect(0,0,list.width-22,game.players.Count*53));
        for(int i=0;i<game.players.Count;i++)
        {
            var e=game.players[i];float y=i*53;
            Image(new Rect(0,y,list.width-25,50),"Result");
            Portrait(new Rect(22,y+3,62,44),e.heroId);
            Text(new Rect(88,y,255,50),"#"+e.place+"  "+e.playerName,21,Ink);
            Text(new Rect(345,y,147,50),e.score+" P",20,Ink);
            Text(new Rect(519,y,143,50),Clock(e.playSeconds),20,Ink);
        }
        GUI.EndScrollView();
    }
    public bool Results(List<CirksLeaderboardStore.Entry> records,bool standalone)
    {
        if(standalone) Image(new Rect(0,0,W,H),"Night",ScaleMode.ScaleAndCrop);
        var r=Panel(historySelected?"HISTORY":"LEADERBOARD",760,560);
        if(Button(new Rect(r.center.x-207,r.y+83,199,43),"RANKING"))historySelected=false;
        if(Button(new Rect(r.center.x+8,r.y+83,199,43),"HISTORY"))
        {
            history=CirksLeaderboardStore.GetHistory();
            historySelected=true;matchIndex=0;historyScroll=Vector2.zero;
        }
        Rect view=new Rect(r.x+24,r.y+139,r.width-48,337);
        if(historySelected)History(view);
        else if(records.Count==0)Text(view,"Finish a game to see your first result.",23,Ink);
        else
        {
            scroll=GUI.BeginScrollView(view,scroll,new Rect(0,0,view.width-22,records.Count*72));
            for(int i=0;i<records.Count;i++)
            {
                var e=records[i];float y=i*72;
                Image(new Rect(0,y,view.width-25,67),"Result");
                if(e.hasDetails) Portrait(new Rect(20,y+4,80,59),e.heroId);
                else Text(new Rect(27,y+4,62,58),"★",27,Ink);
                Text(new Rect(95,y,253,66),"#"+(i+1)+"  "+e.playerName,23,Ink);
                Text(new Rect(345,y,147,66),e.score+" P",21,Ink);
                Text(new Rect(519,y,143,66),e.hasDetails?Clock(e.playSeconds):"—",23,Ink);
            }
            GUI.EndScrollView();
        }
        return Button(new Rect(r.center.x-115,r.yMax-67,230,48),"BACK");
    }
    public void MatchResults(List<CirksLeaderboardStore.Entry> standings,int seconds)
    {
        var panel=Panel("FINISH",760,560);
        Text(new Rect(panel.x+20,panel.y+87,720,40),"GAME TIME   "+Clock(seconds),24,Ink);
        for(int i=0;i<standings.Count;i++)
        {
            var e=standings[i];float y=panel.y+137+i*55;
            Image(new Rect(panel.x+30,y,700,52),"Result");
            Text(new Rect(panel.x+43,y,54,52),"#"+e.place,23,Ink);
            Image(new Rect(panel.x+111,y+2,58,48),"Hero"+e.heroId,ScaleMode.ScaleToFit);
            Text(new Rect(panel.x+175,y,337,52),e.playerName,22,Ink);
            Text(new Rect(panel.x+550,y,160,52),e.score+" P",22,Ink);
        }
        if(Button(new Rect(panel.x+87,panel.yMax-72,280,50),"LEADERBOARD"))CirksSceneFlow.Go("Leaderboard");
        if(Button(new Rect(panel.x+393,panel.yMax-72,280,50),"MAIN MENU"))CirksSceneFlow.Go("MainMenu");
    }
    public static string Clock(int seconds)=> (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
}
