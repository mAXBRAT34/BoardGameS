using UnityEngine;

// The screen-space badges stay upright even on the far edge of the perspective board.
internal sealed class CirksTileGuide
{
    readonly Transform[] faces=new Transform[24];
    static readonly Color Green=new Color32(15,76,51,255), Red=new Color32(127,30,46,255),
        Blue=new Color32(35,51,80,255), Dark=new Color32(24,22,32,250);
    struct Effect
    {
        public string badge, description;
        public Color color;
        public Effect(string badge,string description,Color color)
        {this.badge=badge;this.description=description;this.color=color;}
    }
    static Effect Describe(int number)
    {
        switch(number)
        {
            case 1:return new Effect("START","All players start here.",Blue);
            case 3:case 13:return new Effect("SHIELD","Block the next trap and its penalty.",Green);
            case 4:case 19:return new Effect("+2","Move forward 2 tiles.",Green);
            case 6:case 16:return new Effect("+120 P","Treasure: gain 120 points.",Green);
            case 7:case 20:return new Effect("NEXT +2","Add 2 steps to your next roll.",Green);
            case 8:case 22:return new Effect("−2","Slide back 2 tiles. Counts as a trap.",Red);
            case 10:return new Effect("→14","Jump forward to tile 14.",Green);
            case 11:case 18:return new Effect("−80 P","Pay 80 points plus the usual trap penalty.",Red);
            case 12:return new Effect("+3","Jump forward 3 tiles.",Green);
            case 15:return new Effect("→12","Drop back to tile 12. Counts as a trap.",Red);
            case 24:return new Effect("FINISH","Reach this tile to win the game.",Blue);
            default:return new Effect(null,"Normal tile. Follow the arrow on your next turn.",Blue);
        }
    }

    public CirksTileGuide()
    {
        for(int i=0;i<faces.Length;i++)
        {
            var tile=GameObject.Find("Tile "+(i+1).ToString("00")+" - enamel face");
            if(tile)faces[i]=tile.transform;
        }
    }
    static Vector2 ScreenPoint(Camera cam,Vector3 position)
    {
        var p=cam.WorldToScreenPoint(position);
        return new Vector2(p.x,Screen.height-p.y)/CirksShowUI.Scale;
    }
    static void Fill(Rect r,Color color)
    {
        GUI.color=color;
        GUI.DrawTexture(r,Texture2D.whiteTexture);
        GUI.color=Color.white;
    }
    GUIStyle label;
    void Label(Rect r,string value,int size)
    {
        if(label==null)label=new GUIStyle(GUIStyle.none){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,richText=false};
        label.fontSize=size;
        label.normal.textColor=label.hover.textColor=Color.white;
        GUI.Label(r,value,label);
    }
    public void Draw(Camera cam)
    {
        if(Event.current.type!=EventType.Repaint)return;
        Ray ray=cam.ScreenPointToRay(Input.mousePosition);
        int hovered=-1;
        for(int i=0;i<faces.Length;i++)
        {
            var f=faces[i];
            if(!f)continue;
            var plane=new Plane(f.forward,f.position);
            if(plane.Raycast(ray,out float distance))
            {
                var hit=f.InverseTransformPoint(ray.GetPoint(distance));
                if(Mathf.Abs(hit.x)<=.5f && Mathf.Abs(hit.y)<=.5f)hovered=i;
            }
            Effect e=Describe(i+1);
            if(e.badge==null)continue;
            var center=ScreenPoint(cam,f.TransformPoint(new Vector3(0,-.22f,0)));
            float width=Mathf.Abs(ScreenPoint(cam,f.TransformPoint(Vector3.right*.46f)).x-
                                   ScreenPoint(cam,f.TransformPoint(Vector3.left*.46f)).x);
            float height=Mathf.Abs(ScreenPoint(cam,f.TransformPoint(Vector3.up*.5f)).y-
                                    ScreenPoint(cam,f.TransformPoint(Vector3.down*.5f)).y);
            float h=Mathf.Clamp(height*.45f,15f,30f);
            var rect=new Rect(center.x-width*.5f,center.y-h*.5f,width,h);
            Fill(rect,Color.white);
            Fill(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),e.color);
            Label(rect,e.badge,Mathf.Max(10,Mathf.FloorToInt(Mathf.Min(h*.84f,width/(.70f*e.badge.Length)))));
        }
        if(hovered<0)return;
        Effect info=Describe(hovered+1);
        // Fixed HUD position avoids covering the tile under the cursor.
        Rect hint=new Rect((CirksShowUI.W-500)/2,CirksShowUI.H-117,500,43);
        Fill(hint,Dark);
        Fill(new Rect(hint.x,hint.y,6,hint.height),info.color);
        Label(hint,"TILE "+(hovered+1)+"   •   "+info.description,17);
    }
}
