using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    // Sample the actual skinned surface once. Bake the extra contours into
    // small bone-local meshes so their roots follow the animated anatomy.
    sealed class CreatureDetails
    {
        readonly List<Object> assets;
        readonly System.Random rng=new System.Random(3279);
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<int> triangles=new List<int>();
        public CreatureDetails(List<Object> owned){assets=owned;}
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
        public void Attach(GameSession game)
        {
            var sculpt=new CreatureSculpt(assets);
            if(game.creature)sculpt.Walker(game.creature);
            foreach(var w in game.wolves)sculpt.Wolf(w);
            if(game.norton)foreach(var enemy in game.norton.enemies)sculpt.Cinder(enemy);
            if(game.researchSpecimen)sculpt.Amphibian(game.researchSpecimen.monster);
            if(!game.cemetery)return;
            var boss=game.cemetery.boss.rig;
            Skull(boss);sculpt.Crypt(boss);
            foreach(var s in game.cemetery.skeletons){Skull(s.rig);sculpt.Crypt(s.rig);}
        }
        void Skull(SkeletonPresentation rig)
        {
            var skull=rig.head;
            var cranium=skull.Find((rig.armoured?"Ossuary warden":"Buried skeleton")+" pierced cranium");
            if(!cranium)return;
            var baseMat=cranium.GetComponent<MeshRenderer>().sharedMaterial;
            var m=Matrix4x4.Translate(new Vector3(0,-1.61f,0));
            for(int s=-1;s<=1;s+=2)
            {
                // Supraorbital ridge, weathered temple, and a swept ridge above the zygoma.
                Stem(m,new Vector3(s*.011f,1.687f,.086f),new Vector3(s*.056f,1.709f,.102f),new Vector3(s*.117f,1.681f,.018f),.018f);
                Stem(m,new Vector3(s*.107f,1.65f,.037f),new Vector3(s*.111f,1.623f,.083f),new Vector3(s*.057f,1.596f,.102f),.013f);
            }
            // Parent to the actual fragment, including during the death cascade.
            Finish(cranium,"Burial ridges",baseMat,baseMat.color*.86f,SkeletonPresentation.RenderingLayer);
            if(!rig.armoured)return;
            for(int i=0;i<17;i++)
            {
                float a=i*Mathf.PI*2/17;
                Vector3 radial=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                Vector3 start=Vector3.up*1.745f+radial*.108f;
                Stem(m,start,start+Vector3.up*.086f+radial*.034f,start+Vector3.up*Range(.145f,.245f)+radial*.054f,.016f);
            }
            var circlet=skull.Find("Ossuary warden open face iron crown");
            Finish(circlet?circlet:cranium,"Crown thorns",circlet?circlet.GetComponent<MeshRenderer>().sharedMaterial:baseMat,new Color(.41f,.32f,.20f),SkeletonPresentation.RenderingLayer);
        }
        void Stem(Matrix4x4 m,Vector3 start,Vector3 bend,Vector3 end,float radius)
        {
            Vector3 axis=(end-start).normalized;
            Vector3 a=Vector3.Cross(axis,Mathf.Abs(axis.y)>.85f?Vector3.right:Vector3.up).normalized;
            Vector3 b=Vector3.Cross(axis,a);
            int first=vertices.Count;
            const int sides=5;
            for(int r=0;r<4;r++)
            {
                float t=r/3f;
                var p=Vector3.Lerp(Vector3.Lerp(start,bend,t),Vector3.Lerp(bend,end,t),t);
                for(int i=0;i<sides;i++)
                {
                    float angle=i*2*Mathf.PI/sides;
                    vertices.Add(m.MultiplyPoint3x4(p+(a*Mathf.Cos(angle)+b*Mathf.Sin(angle))*radius*(1-.98f*t)));
                    uv.Add(new Vector2(i/(float)sides,t));
                    if(r==0)continue;
                    int j=first+(r-1)*sides+i,k=first+(r-1)*sides+(i+1)%sides;
                    triangles.Add(j);triangles.Add(k);triangles.Add(j+sides);
                    triangles.Add(j+sides);triangles.Add(k);triangles.Add(k+sides);
                }
            }
        }
        Renderer Finish(Transform joint,string name,Material source,Color tint,uint layer)
        {
            var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            vertices.Clear();triangles.Clear();uv.Clear();
            var mat=new Material(source){name=name};mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_VeinDepth"))mat.SetFloat("_VeinDepth",0);
            if(mat.HasProperty("_UseSkinAtlas"))mat.SetFloat("_UseSkinAtlas",0);
            assets.Add(mesh);assets.Add(mat);
            var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            part.transform.SetParent(joint,false);part.layer=LayerMask.NameToLayer("Decor");
            part.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=part.GetComponent<MeshRenderer>();r.sharedMaterial=mat;r.renderingLayerMask=layer;
            r.shadowCastingMode=ShadowCastingMode.Off;return r;
        }
    }
}
