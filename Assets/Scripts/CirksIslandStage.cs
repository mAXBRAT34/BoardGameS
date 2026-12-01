using System.Collections.Generic;
using UnityEngine;

internal sealed class CirksIslandStage : MonoBehaviour
{
    readonly List<Mesh> meshes=new List<Mesh>();
    Material stone,sky,oldSky;
    public void Build(Camera cam)
    {
        var rock=GameObject.Find("Tile 01 - lacquer base").GetComponent<Renderer>();
        stone=new Material(rock.sharedMaterial);
        stone.color=new Color(.35f,.22f,.43f);
        foreach(var name in new[]{"Cube","Cube (1)"})
        {
            var floor=GameObject.Find(name);
            if(!floor)continue;
            if(floor.TryGetComponent<Renderer>(out var renderer))renderer.enabled=false;
            if(floor.TryGetComponent<Collider>(out var floorCollider))floorCollider.enabled=false;
        }
        for(int i=0;i<24;i++)
        {
            var tile=GameObject.Find("Tile "+(i+1).ToString("00")+" - lacquer base");
            Vector3 offset = IslandOffset(i);
            tile.transform.position += offset;
            foreach(string part in new[]{"gold rim","enamel face"})
                GameObject.Find("Tile "+(i+1).ToString("00")+" - "+part).transform.position+=offset;
            Island(tile.transform.position-Vector3.up*.12f,.78f,.76f,.72f,i);
        }
        Island(new Vector3(0,.37f,-6.10f),2.35f,1.04f,.83f,24);
        oldSky=RenderSettings.skybox;
        var shader=Resources.Load<Shader>("CirksShow/IslandSky");
        if(shader)
        {
            sky=new Material(shader);sky.mainTexture=Resources.Load<Texture2D>("CirksShow/Night");
            RenderSettings.skybox=sky;cam.clearFlags=CameraClearFlags.Skybox;
        }
    }
    public static Vector3 IslandOffset(int index)
    {
        int row=index/6;
        int column=row%2==0?index%6:5-index%6;
        return new Vector3((column-2.5f)*.20f,0f,(row-1.5f)*.18f);
    }
    void Island(Vector3 position,float x,float z,float depth,int seed)
    {
        var obj=new GameObject("Floating island "+(seed+1));obj.transform.SetParent(transform,false);
        obj.transform.position=position;
        var rim=new[]{new Vector2(-1,-.72f),new Vector2(-.76f,-1),new Vector2(.76f,-1),new Vector2(1,-.72f),
            new Vector2(1,.72f),new Vector2(.76f,1),new Vector2(-.76f,1),new Vector2(-1,.72f)};
        var vertices=new List<Vector3>();var indices=new List<int>();
        var random=new System.Random(seed+1);
        for(int i=0;i<8;i++) vertices.Add(new Vector3(rim[i].x*x,0,rim[i].y*z));
        for(int i=0;i<8;i++) vertices.Add(new Vector3(rim[i].x*x*.79f,-depth*(.38f+(float)random.NextDouble()*.45f),rim[i].y*z*.8f));
        vertices.Add(new Vector3(.1f*x,-depth,0));
        for(int i=0;i<8;i++)
        {
            int j=(i+1)%8;
            indices.AddRange(new[]{i,j,i+8,j,j+8,i+8,i+8,j+8,16});
            if(i>0 && i<7)indices.AddRange(new[]{0,i+1,i});
        }
        var mesh=new Mesh{name=obj.name};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();meshes.Add(mesh);
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        obj.AddComponent<MeshRenderer>().sharedMaterial=stone;
        if(seed==24)
        {
            var tray=obj.AddComponent<BoxCollider>();tray.size=new Vector3(x*1.86f,.22f,z*1.86f);
            tray.center=Vector3.down*.11f;
        }
    }
    void OnDestroy()
    {
        if(sky && RenderSettings.skybox==sky)RenderSettings.skybox=oldSky;
        if(sky)Destroy(sky);if(stone)Destroy(stone);
        foreach(var m in meshes)Destroy(m);
    }
}
