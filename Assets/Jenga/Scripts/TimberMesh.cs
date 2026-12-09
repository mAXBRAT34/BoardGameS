using System.Collections.Generic;
using UnityEngine;

namespace TimberTower
{
    public static class TimberMesh
    {
        // A true chamfered cuboid: 6 broad faces, 12 edge faces, 8 corners.
        public static Mesh Create(Vector3 size, float bevel)
        {
            Vector3 h = size * .5f;
            var vertices = new List<Vector3>(); var uv = new List<Vector2>();
            var normals = new List<Vector3>(); var grain = new List<int>(); var end = new List<int>();
            Vector3[] axes = {Vector3.right,Vector3.up,Vector3.forward};
            void Face(Vector3[] p, Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(p[1]-p[0],p[2]-p[0]),normal)<0) System.Array.Reverse(p);
                int start = vertices.Count; bool endFace = Mathf.Abs(normal.x) > .9f;
                foreach (Vector3 v in p)
                {
                    vertices.Add(v); normals.Add(normal.normalized);
                    uv.Add(endFace ? new Vector2(v.z/size.z+.5f,v.y/size.y+.5f) : new Vector2(v.x/size.x+.5f, Mathf.Abs(normal.y) > Mathf.Abs(normal.z) ? v.z/size.z+.5f : v.y/size.y+.5f));
                }
                List<int> indices = endFace ? end : grain;
                for(int i=1;i<p.Length-1;i++){indices.Add(start);indices.Add(start+i);indices.Add(start+i+1);}
            }
            for(int a=0;a<3;a++) for(int s=-1;s<=1;s+=2)
            {
                int b=(a+1)%3,c=(a+2)%3; Vector3 center=axes[a]*(h[a]*s);
                Vector3 u=axes[b]*(h[b]-bevel),v=axes[c]*(h[c]-bevel);
                Face(new[]{center-u-v,center+u-v,center+u+v,center-u+v},axes[a]*s);
            }
            for(int a=0;a<3;a++) for(int b=a+1;b<3;b++) for(int sa=-1;sa<=1;sa+=2) for(int sb=-1;sb<=1;sb+=2)
            {
                int c=3-a-b; Vector3 u=axes[c]*(h[c]-bevel);
                Vector3 p=axes[a]*(h[a]*sa)+axes[b]*((h[b]-bevel)*sb);
                Vector3 q=axes[a]*((h[a]-bevel)*sa)+axes[b]*(h[b]*sb);
                Face(new[]{p-u,p+u,q+u,q-u},axes[a]*sa+axes[b]*sb);
            }
            for(int sx=-1;sx<=1;sx+=2) for(int sy=-1;sy<=1;sy+=2) for(int sz=-1;sz<=1;sz+=2)
            {
                Vector3 s=new Vector3(sx,sy,sz); Vector3 inner=Vector3.Scale(s,h-Vector3.one*bevel);
                Face(new[]{inner+Vector3.right*(sx*bevel),inner+Vector3.up*(sy*bevel),inner+Vector3.forward*(sz*bevel)},s);
            }
            var mesh=new Mesh {name="Chamfered hardwood"}; mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
            mesh.subMeshCount=2;mesh.SetTriangles(grain,0);mesh.SetTriangles(end,1);mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
        }
    }
}
