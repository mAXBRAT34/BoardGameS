using UnityEngine;
using System.Collections.Generic;
public static class BoardGamesSession
{
    static Sprite[][] frames;
    public static Texture2D[] Cursors;
    static readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
    public static bool OpenJengaResults;
    public static bool Ready => frames!=null && frames.Length>0;
    public static void Capture(CirksCharacterSelection.CharacterDefinition[] source)
    {
        frames=new Sprite[source.Length][];
        for(int i=0;i<source.Length;i++)frames[i]=source[i]?.idleFrames;
    }
    public static Texture2D Texture(string name)
    {
        if(!art.TryGetValue(name,out var tex) || !tex){tex=Resources.Load<Texture2D>("CirksShow/"+name);art[name]=tex;}
        return tex;
    }
    public static void Art(Rect r,string name,ScaleMode mode=ScaleMode.StretchToFill)
    {
        var t=Texture(name); if(t)GUI.DrawTexture(r,t,mode,true);
    }
    public static void DrawHero(Rect r,int hero,bool animated=false)
    {
        hero=Mathf.Clamp(hero,0,6);
        if(animated && frames!=null && hero<frames.Length && frames[hero]!=null && frames[hero].Length>0)
        {
            var a=frames[hero];var s=a[Mathf.FloorToInt(Time.unscaledTime*12)%a.Length];
            if(s)
            {
                try{
                    Rect t=s.textureRect; float scale=Mathf.Min(r.width/t.width,r.height/t.height);
                    Rect dest=new Rect(r.center.x-t.width*scale*.5f,r.center.y-t.height*scale*.5f,t.width*scale,t.height*scale);
                    GUI.DrawTextureWithTexCoords(dest,s.texture,new Rect(t.x/s.texture.width,t.y/s.texture.height,t.width/s.texture.width,t.height/s.texture.height),true);
                    return;
                }catch(UnityException){}
            }
        }
        Art(r,"Hero"+hero,ScaleMode.ScaleToFit);
    }
}
