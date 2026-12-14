using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    // Small batches cull independently in the fog. No colliders or per-plant updates.
    sealed class TrailUnderstory
    {
        readonly System.Random rng=new System.Random(63133);
        readonly List<Vector3> v=new List<Vector3>(24000);
        readonly List<int>[] faces={new List<int>(),new List<int>(),new List<int>()};
        readonly Material[] paints=new Material[3];
        float Range(float min,float max)=>Mathf.Lerp(min,max,(float)rng.NextDouble());
        static Vector3 Heading(float a)=>new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
        public void Grow(GameSession game,List<Object> resources)
        {
            var source=game.deathSequence.spray.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            var colours=new[]{new Color(.21f,.28f,.135f),new Color(.32f,.315f,.185f),new Color(.39f,.261f,.14f)};
            for(int i=0;i<3;i++)
            {
                var mat=paints[i]=new Material(source){name="Bracken "+i,color=colours[i]};
                mat.SetFloat("_Smoothness",i==2?.17f:.14f);
                mat.SetFloat("_SpecularHighlights",0);mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.SetFloat("_Cull",(float)CullMode.Off);resources.Add(mat);
            }
            foreach(var route in ForestLayout.Paths)
            for(int n=1;n<route.Length;n++)
            {
                var a=route[n-1];var d=route[n]-a;
                var side=Vector3.Cross(Vector3.up,d.normalized);
                for(int sign=-1;sign<=1;sign+=2)
                for(float s=Range(.1f,.92f);s<d.magnitude;s+=Range(.39f,1.04f))
                {
                    var centre=a+s*d.normalized;
                    var margin=sign*side;
                    if(ForestLayout.Clearing(centre)||ForestLayout.InBuilding(centre,2))continue;
                    float thick=Mathf.PerlinNoise(centre.x*.17f+23,centre.z*.17f+73+sign);
                    if(thick>.29f)
                    {
                        var clump=centre+margin*Range(1.69f,2.48f);
                        Tuft(clump,Range(.2f,.55f)*thick,1);
                        if(thick>.43f)
                        {
                            Tuft(clump+margin*Range(.53f,1.07f),Range(.52f,.91f)*thick,0);
                            Fern(clump+margin*Range(.23f,1.67f),Range(.47f,.96f)*thick);
                        }
                    }
                    // Windrows of curled copper leaves break up the edge of the trail.
                    for(int i=0;i<12;i++)
                    {
                        var p=centre+margin*Range(1.19f,2.1f)+d.normalized*Range(-.46f,.46f);
                        var axis=Heading(Range(0,6.28f))*Range(.056f,.158f);
                        Leaf(p+Vector3.up*.016f,axis,Vector3.Cross(axis,Vector3.up)*.23f,.012f,2);
                    }
                    if(v.Count>26000)Flush(game,resources);
                }
                Flush(game,resources);
            }
        }
        void Tuft(Vector3 p,float h,int paint)
        {
            for(int i=0;i<18;i++)
            {
                var outwards=Heading(i*2.4f);
                var root=p+outwards*Range(.02f,.125f);
                var delta=h*(outwards*Range(.27f,.96f)+Vector3.up*Range(.49f,1.1f));
                Leaf(root,delta,Vector3.Cross(outwards,Vector3.up)*Range(.008f,.026f),h*.17f,paint);
            }
        }
        void Fern(Vector3 p,float length)
        {
            for(int j=0;j<7;j++)
            {
                var direction=Heading(j*2.4f+Range(-.14f,.14f));
                var cross=Vector3.Cross(direction,Vector3.up);
                float height=length*Range(.63f,1.2f);
                Vector3 Spine(float t)=>p+direction*(length*t)+Vector3.up*(height*t*(2.37f-1.88f*t));
                Vector3 start=p;
                for(int i=1;i<=7;i++)
                {
                    float t=i/7f;var node=Spine(t);
                    Leaf(start,node-start,cross*.006f,height*.016f,0);
                    if(i>1)
                    for(int side=-1;side<=1;side+=2)
                    {
                        var delta=(direction*.64f+cross*side+Vector3.up*(.49f-t*.65f))*length*(.28f-.21f*t);
                        Leaf(node,delta,direction*(.047f*length),.018f,0);
                    }
                    start=node;
                }
            }
        }
        void Leaf(Vector3 start,Vector3 delta,Vector3 halfWidth,float arch,int paint)
        {
            int k=v.Count;
            var mid=start+delta*.44f+Vector3.up*arch;
            v.Add(start);v.Add(mid+halfWidth);v.Add(mid-halfWidth);v.Add(start+delta);
            var f=faces[paint];
            if(Vector3.Cross(halfWidth,delta).y<0){f.Add(k);f.Add(k+2);f.Add(k+1);f.Add(k+1);f.Add(k+2);f.Add(k+3);}
            else{f.Add(k);f.Add(k+1);f.Add(k+2);f.Add(k+2);f.Add(k+1);f.Add(k+3);}
        }
        void Flush(GameSession g,List<Object> resources)
        {
            if(v.Count==0)return;
            var mesh=new Mesh{name="Trail margin",subMeshCount=3};mesh.SetVertices(v);
            for(int i=0;i<3;i++){mesh.SetTriangles(faces[i],i,false);faces[i].Clear();}
            mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
            resources.Add(mesh);v.Clear();
            var batch=new GameObject("Bracken and copper beech",typeof(MeshFilter),typeof(MeshRenderer));
            batch.layer=LayerMask.NameToLayer("Decor");batch.transform.SetParent(g.transform,true);
            batch.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=batch.GetComponent<MeshRenderer>();renderer.sharedMaterials=paints;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
    }
}
