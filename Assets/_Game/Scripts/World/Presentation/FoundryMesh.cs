using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Game
{
    // Local-space lofts. The alpha channel stores the emissive mask.
    internal sealed class FoundryMesh
    {
        internal enum Detail { Standard, Guardian, Brood }
        readonly Detail detail;
        readonly List<int> exposedEdges=new List<int>();
        public FoundryMesh(Detail level=Detail.Standard){detail=level;}
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color> colors=new List<Color>();
        readonly List<int> triangles=new List<int>();
        internal static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        internal static Vector3 Rad(float angle)=>V(Sin(angle),0,Cos(angle));
        internal static Color C(float r,float g,float b,float glow=0)=>new Color(r,g,b,glow);
        void Join(int start,int ring,int i,int count)
        {
            int a=start+(ring-1)*count+i,b=start+(ring-1)*count+(i+1)%count;
            triangles.Add(a);triangles.Add(b);triangles.Add(a+count);
            triangles.Add(a+count);triangles.Add(b);triangles.Add(b+count);
        }
        public void Bevel(Vector3 p,Vector3 size,Color color,Quaternion rot)
        {
            float bevel=Min(.012f,Min(size.x,Min(size.y,size.z))*.226f);
            Vector3 half=.5f*size;
            for(int k=0;k<6;k++)
            {
                Vector3 n=k%3==0?Vector3.right:k%3==1?Vector3.up:Vector3.forward;
                if(k>=3)n=-n;
                Vector3 u=k%3==0?Vector3.up:Vector3.right,v=Vector3.Cross(n,u);
                int start=vertices.Count;
                for(int layer=0;layer<2;layer++)
                for(int j=0;j<4;j++)
                {
                    Vector3 d=u*(j==0||j==3?-1:1)+v*(j<2?-1:1);
                    var q=Vector3.Scale(n+d,half)-bevel*(layer==0?(n+d)*.5f:d);
                    if(layer==0)exposedEdges.Add(vertices.Count);
                    vertices.Add(p+rot*q);
                    colors.Add(layer==0?Color.Lerp(color,C(.19f,.181f,.15f),.18f):color);
                    if(layer==1)Join(start,1,j,4);
                }
                triangles.Add(start+4);triangles.Add(start+5);triangles.Add(start+6);
                triangles.Add(start+4);triangles.Add(start+6);triangles.Add(start+7);
            }
        }
        public void Panel(Vector3 p,Vector3 size,Color color,Quaternion rot)
        {
            for(int k=0;k<6;k++)
            {
                Vector3 n=k%3==0?Vector3.right:k%3==1?Vector3.up:Vector3.forward;
                if(k>=3)n=-n;
                var u=k%3==0?Vector3.up:Vector3.right;
                var v=Vector3.Cross(n,u);
                int i=vertices.Count;
                for(int j=0;j<4;j++)
                {
                    vertices.Add(p+rot*Vector3.Scale(size*.5f,n+u*((j&1)*2-1)+v*((j&2)-1)));
                    colors.Add(color);
                }
                triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);
                triangles.Add(i+1);triangles.Add(i+3);triangles.Add(i+2);
            }
        }
        public void Lathe(Vector3 p,Color c,int sides,params float[] profile)
        {
            int start=vertices.Count;
            for(int k=0;k<profile.Length/2;k++)
            for(int j=0;j<sides;j++)
            {
                vertices.Add(p+Rad(j*2*PI/sides)*profile[2*k+1]+Vector3.up*profile[2*k]);
                colors.Add(c);
                if(k>0)Join(start,k,j,sides);
            }
        }
        // Clip a noisy sphere against asymmetric fracture planes. Every
        // longitude shares its seam so the stone stays closed as it spins.
        internal void Boulder(int seed,int sides)
        {
            int start=vertices.Count;
            var normals=new Vector3[13];
            for(int i=0;i<normals.Length;i++)
                normals[i]=(Rad(i*2.4f+seed)+Vector3.up*Sin(i*2.9f+seed*3)*1.75f).normalized;
            for(int k=0;k<=sides/2;k++)
            for(int j=0;j<sides;j++)
            {
                float angle=(2f*k/sides-.5f)*PI;
                var dir=Rad(j*2*PI/sides)*Cos(angle)+Vector3.up*Sin(angle);
                float r=1;
                for(int h=0;h<normals.Length;h++)
                {
                    float limit=.71f+.115f*Sin(h*8.37f+seed);
                    r=Min(r,limit/Max(.01f,Vector3.Dot(dir,normals[h])));
                }
                float chips=PerlinNoise(dir.x*5+dir.z*3+seed,dir.y*6+dir.z*2);
                vertices.Add(Vector3.Scale(dir,V(1,.96f,.89f))*(r+.118f*(chips-.5f)));
                colors.Add(C(.94f,.92f,.89f)*(.68f+.46f*chips));
                if(k>0)Join(start,k,j,sides);
            }
        }
        public void Oval(Vector3 center,Vector3 size,Color c,int n=16,float pitch=0,float twist=0,float ridges=0)
        {
            if(detail==Detail.Guardian)n+=n<12?2:n<20?4:n<30?8:18;
            if(detail==Detail.Brood)n=Max(6,n/4*2);
            int start=vertices.Count,h=n/2;
            var rotation=Quaternion.Euler(pitch,0,twist);
            for(int k=0;k<=h;k++)
            {
                float angle=(k/(float)h-.5f)*PI;
                for(int j=0;j<n;j++)
                {
                    float a=j*2*PI/n;
                    var p=Rad(a)*Max(.0001f,Cos(angle))*(1+ridges*Cos(a*7));
                    p.y=Sin(angle);
                    vertices.Add(center+rotation*Vector3.Scale(size,p));colors.Add(c);
                    if(k>0)Join(start,k,j,n);
                }
            }
        }
        public void Rod(Vector3 a,Vector3 b,float r,Color c,int sides=10)
            =>Bend(a,(a+b)*.5f,b,r,r,r,c,c,1,sides);
        public void Bend(Vector3 a,Vector3 joint,Vector3 b,float ra,float rm,float rb,Color color,Color tip,int rows=9,int sides=10,float ribs=0)
        {
            int start=vertices.Count;
            if(detail==Detail.Guardian){rows+=Max(1,rows/3);sides+=sides>=9?4:2;}
            if(detail==Detail.Brood){rows=Max(3,rows/2);sides=Max(5,sides/2);}
            var axis=(b-a).normalized;
            var u=Vector3.Cross(axis,Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized;
            for(int i=0;i<=rows;i++)
            {
                float t=i/(float)rows,s=1-t;
                Vector3 center=s*s*a+2*s*t*joint+t*t*b,tangent=(s*(joint-a)+t*(b-joint)).normalized;
                Vector3 v=Vector3.Cross(tangent,u).normalized;u=Vector3.Cross(v,tangent);
                float radius=(s*s*ra+2*t*s*rm+t*t*rb)*(1+ribs*Cos(t*PI*9));
                for(int j=0;j<sides;j++)
                {
                    float a1=2*PI*j/sides;
                    vertices.Add(center+radius*(u*Cos(a1)+v*Sin(a1)));
                    colors.Add(Color.Lerp(color,tip,t));
                    if(i>0)Join(start,i,j,sides);
                }
            }
        }
        public Mesh Finish(string name,List<Object> owned)
        {
            var mesh=new Mesh{name=name};
            if(vertices.Count>=65535)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetColors(colors);
            mesh.RecalculateNormals();mesh.RecalculateBounds();
            if(detail==Detail.Guardian)ShellRelief(mesh);
            if(exposedEdges.Count>0)
            {
                var finish=new Vector2[vertices.Count];
                foreach(int index in exposedEdges)finish[index]=new Vector2(0,1);
                mesh.uv=finish;exposedEdges.Clear();
            }
            mesh.UploadMeshData(true);
            owned.Add(mesh);vertices.Clear();triangles.Clear();colors.Clear();return mesh;
        }
        // Bake a local cavity mask on the unique meshes, before all heads and
        // legs share them. This costs nothing per light, per pose or per copy.
        void ShellRelief(Mesh mesh)
        {
            var normals=mesh.normals;var box=mesh.bounds;
            var uv=new Vector2[vertices.Count];
            float cell=Max(.009f,box.size.magnitude/88);
            Vector3 min=box.min-Vector3.one*(cell*5);
            int nx=CeilToInt(box.size.x/cell)+12,ny=CeilToInt(box.size.y/cell)+12;
            int zStride=nx*ny;
            var occupied=new byte[zStride*(CeilToInt(box.size.z/cell)+12)];
            int Index(Vector3 p)
            {
                var q=(p-min)/cell;
                return (int)q.x+nx*(int)q.y+zStride*(int)q.z;
            }
            foreach(var p in vertices)occupied[Index(p)]=1;
            for(int i=0;i<triangles.Count;i+=3)
            {
                var a=vertices[triangles[i]];var b=vertices[triangles[i+1]];var c=vertices[triangles[i+2]];
                occupied[Index((a+b+c)/3)]=1;
                occupied[Index((a+b)*.5f)]=1;
            }
            for(int i=0;i<vertices.Count;i++)
            {
                var p=vertices[i];var n=normals[i];
                int t=Index(p+n*(cell*1.52f));
                int near=occupied[t]+occupied[t+1]+occupied[t-1]+occupied[t+nx]+occupied[t-nx]+occupied[t+zStride]+occupied[t-zStride];
                float pocket=Clamp01((near-1)*.116f+occupied[Index(p+n*(cell*3.4f))]*.18f);
                uv[i]=new Vector2(Min(.66f,pocket),0);
                if(colors[i].a>.001f)continue;
                float ripple=Sin(p.x*24+p.y*18)*Sin(p.z*38-p.y*8)+.47f*Sin(p.x*76+p.z*53);
                vertices[i]=p+n*(cell*.124f*ripple);
            }
            mesh.SetVertices(vertices);mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();
        }
        public static Transform Node(string name,Transform parent,Vector3 position)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;
            t.gameObject.layer=LayerMask.NameToLayer("Decor");return t;
        }
        public static MeshRenderer Place(Mesh mesh,Material material,Transform parent,Vector3 p,bool shadow=true)
        {
            var t=Node(mesh.name,parent,p);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=shadow?ShadowCastingMode.On:ShadowCastingMode.Off;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return r;
        }
        public static Material FinishMaterial(string name,List<Object> owned,float surface,float energy)
        {
            var m=new Material(Resources.Load<Shader>("Blackpine/BlackIron")){name=name};
            m.SetFloat("_Finish",surface);m.SetFloat("_Power",energy);owned.Add(m);return m;
        }
    }
}
