using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    // Shared templates extend the sparse scan down to the lower whorls of
    // each fir. The original root pivot, collision capsule and LOD stay put.
    sealed class FirCanopy
    {
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Vector3> normals=new List<Vector3>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        readonly System.Random random=new System.Random(1617);
        float Range(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        static Vector3 Radial(float a)=>new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        public void Install(GameSession g,MeshRenderer[] all,List<Object> owned)
        {
            Material bark=null,spray=null;
            var mats=new List<Material>();
            var palette=new Dictionary<Material,Material>();
            foreach(var r in all)
            {
                if(!r.name.StartsWith("blackpine_0",System.StringComparison.Ordinal))continue;
                r.GetSharedMaterials(mats);bool changed=false;
                for(int i=0;i<mats.Count;i++)
                {
                    var original=mats[i];if(!original)continue;
                    if(!palette.TryGetValue(original,out var mat))
                    {
                        if(!original.name.StartsWith("PH_Fir",System.StringComparison.Ordinal))continue;
                        bool leaf=original.name=="PH_FirTwig";
                        if(leaf)spray=original;
                        if(original.name=="PH_FirBark")bark=original;
                        mat=new Material(original){name=original.name+" shaded"};
                        mat.SetColor("_BaseColor",leaf?new Color(.62f,.71f,.65f):new Color(.81f,.8f,.79f));
                        mat.SetFloat("_Smoothness",leaf?.11f:.36f);
                        mat.SetFloat("_SpecularHighlights",0);mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                        if(leaf)mat.SetFloat("_Cutoff",.29f);
                        palette.Add(original,mat);owned.Add(mat);
                    }
                    mats[i]=mat;changed=true;
                }
                if(changed)r.SetSharedMaterials(mats);
            }
            if(!bark||!spray){Debug.LogWarning("Fir canopy needs both pine atlas materials.");return;}
            var material=new Material(Resources.Load<Shader>("Blackpine/FirBoughs")){name="Wind in the firs",enableInstancing=true};
            material.SetTexture("_Bark",bark.GetTexture("_BaseMap"));
            material.SetTexture("_BarkNormal",bark.GetTexture("_BumpMap"));
            material.SetTexture("_Needles",spray.GetTexture("_BaseMap"));
            owned.Add(material);
            var trees=new Mesh[10];
            for(int i=0;i<trees.Length;i++){trees[i]=Tree(i);owned.Add(trees[i]);}
            int count=0;
            foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(group.gameObject.scene!=g.gameObject.scene||!group.name.StartsWith("blackpine_0",System.StringComparison.Ordinal))continue;
                Vector3 p=group.transform.position;
                var tiers=group.GetLODs();
                if(tiers.Length<2)continue;
                int choice=(Mathf.RoundToInt(p.x*79+p.z*283)&0x7fffffff)%trees.Length;
                var go=new GameObject("Lower fir crown",typeof(MeshFilter),typeof(MeshRenderer));
                go.layer=LayerMask.NameToLayer("Decor");go.transform.SetParent(group.transform,false);
                go.GetComponent<MeshFilter>().sharedMesh=trees[choice];
                var renderer=go.GetComponent<MeshRenderer>();renderer.sharedMaterial=material;
                renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                // The main crown casts shadows at all tiers. Extra twigs
                // are only visible on the nearest level.
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                var parts=tiers[0].renderers;
                System.Array.Resize(ref parts,parts.Length+1);
                parts[parts.Length-1]=renderer;
                tiers[0].renderers=parts;
                group.SetLODs(tiers);count++;
            }
            Debug.Log("Lower crowns on "+count+" firs with "+trees.Length+" shared meshes.");
        }
        void Vertex(Vector3 p,Vector3 normal,Vector2 st,Color color)
        {vertices.Add(p);normals.Add(normal);uv.Add(st);colors.Add(color);}
        void Face(int a,int b,int c,int d)
        {indices.Add(a);indices.Add(b);indices.Add(c);indices.Add(c);indices.Add(b);indices.Add(d);}
        void Limb(Vector3 a,Vector3 b,float wide,float narrow,int sides,float shade)
        {
            var d=(b-a).normalized;
            Vector3 x=Vector3.Cross(d,Mathf.Abs(d.y)>.87f?Vector3.forward:Vector3.up).normalized;
            Vector3 y=Vector3.Cross(d,x);
            int first=vertices.Count;float height=(b-a).magnitude;
            var tint=new Color(shade,shade,shade,0);
            for(int i=0;i<=sides;i++)
            {
                float u=i/(float)sides;
                var normal=x*Mathf.Cos(u*6.283f)+y*Mathf.Sin(u*6.283f);
                Vertex(a+normal*wide,normal,new Vector2(u,0),tint);
                Vertex(b+normal*narrow,normal,new Vector2(u,height*.58f),tint);
                int k=first+i*2;
                if(i>0)Face(k-2,k,k-1,k+1);
            }
        }
        void Frond(Vector3 origin,Vector3 direction,Vector3 side,float width,float shade)
        {
            // Two undamaged sprays in the Poly Haven fir twig atlas.
            bool left=random.Next(3)!=0;
            float lo=left?.296f:.626f,hi=left?.64f:.96f;
            float bottom=left?.221f:.16f,top=left?.603f:.58f;
            var normal=Vector3.Cross(direction,side).normalized;if(normal.y<0)normal=-normal;
            var start=origin-direction*.055f;var tip=origin+direction;
            int k=vertices.Count;Vector3 half=side.normalized*width*.5f;
            var tint=new Color(shade*.86f,shade,shade*.91f,1);
            Vertex(start-half,normal,new Vector2(lo,bottom),tint);
            Vertex(start+half,normal,new Vector2(hi,bottom),tint);
            Vertex(tip-half,normal,new Vector2(lo,top),tint);
            Vertex(tip+half,normal,new Vector2(hi,top),tint);
            Face(k,k+1,k+2,k+3);
        }
        Mesh Tree(int variant)
        {
            vertices.Clear();normals.Clear();colors.Clear();uv.Clear();indices.Clear();
            float radius=Range(.17f,.32f);
            int first=vertices.Count;
            const int sides=13;
            float[] heights={-.1f,.16f,.59f,1.52f,3.85f,7.4f,10.95f};
            float[] diameters={1.95f,1.47f,1.15f,1,.87f,.55f,.025f};
            float phase=Range(0,6.28f);
            for(int j=0;j<heights.Length;j++)
            {
                float h=heights[j];
                for(int i=0;i<=sides;i++)
                {
                    float u=i/(float)sides,t=u*6.283185f;
                    var outward=Radial(t);
                    float flare=(1+Mathf.Cos(5*t+phase)*.22f*Mathf.Max(0,1-h))*(1+Mathf.Cos(3*t+phase)*.067f);
                    float shade=.83f-.41f*Mathf.Clamp01(1-h);
                    var p=outward*(radius*diameters[j]*flare)+Vector3.up*h;
                    Vertex(p,(outward+Vector3.up*.1f).normalized,new Vector2(u,h*.46f),new Color(shade,shade,shade,0));
                    int k=first+j*(sides+1)+i;
                    if(i>0&&j>0)Face(k-sides-2,k-1,k-sides-1,k);
                }
            }
            for(int j=0;j<6;j++)
            {
                var outward=Radial(phase+j*1.047f);
                var foot=outward*Range(.38f,.68f)+Vector3.up*.098f;
                Limb(outward*radius*.7f+Vector3.up*.41f,foot,radius*.61f,.114f,5,.61f);
                Limb(foot,foot*Range(1.6f,2.4f)-Vector3.up*.24f,.115f,.014f,5,.52f);
            }
            // Young firs and low brush cluster in the shelter of mature trunks.
            for(int j=0;j<6;j++)
            {
                Vector3 foot=Radial(phase+1.047f*j)*Range(.44f,1.83f);
                float scale=Range(.26f,.66f);
                for(int k=0;k<10;k++)
                {
                    var axis=Radial(k*2.39996f+j);
                    Frond(foot,scale*(axis*Range(.48f,.98f)+Vector3.up*Range(.36f,.92f)),
                        Vector3.Cross(axis,Vector3.up)+Vector3.up*Range(-.62f,.62f),scale*.82f,Range(.51f,.95f));
                }
            }
            if(variant%3==1)
            {
                var seedling=Radial(phase+.38f)*1.35f;
                float size=Range(1.51f,2.52f);
                Limb(seedling,seedling+Vector3.up*size,.063f,.006f,5,.65f);
                for(int j=0;j<25;j++)
                {
                    float t=.14f+j*.033f;
                    var dir=Radial(j*2.39996f);
                    var start=seedling+Vector3.up*(size*t);
                    float length=size*(.46f-.36f*t);
                    for(int side=-1;side<=1;side+=2)
                        Frond(start,length*(dir+Vector3.up*(t-.5f)),
                            Vector3.Cross(Vector3.up,dir)+Vector3.up*side,length*.92f,.85f);
                }
            }
            float bottom=variant%4==0?4.8f:Range(2.48f,3.55f);
            for(int j=0;j<28;j++)
            {
                float t=j/28f;
                var dir=Radial(phase+j*2.39996f+Range(-.22f,.22f));
                var across=Vector3.Cross(Vector3.up,dir);
                float h=Mathf.Lerp(bottom,10.56f,t)+Range(-.2f,.2f);
                float span=Range(1.84f,3.12f)*(1-.8f*t);
                float droop=Range(.06f,.44f)*(1-t)-t*.35f;
                var a=Vector3.up*h;
                var b=a+span*(dir*.6f-Vector3.up*droop*.82f);
                var tip=a+span*(dir-Vector3.up*droop);
                Limb(a,b,.072f*(1-t*.72f),.027f,4,.65f);
                Limb(b,tip,.028f,.004f,3,.72f);
                if(random.Next(12)==0)continue;
                float light=Range(.65f,.97f);
                for(int k=0;k<4;k++)
                {
                    float pos=.15f+k*.202f;
                    var stem=pos<.6f?Vector3.Lerp(a,b,pos/.6f):Vector3.Lerp(b,tip,(pos-.6f)/.4f);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var delta=(dir*Range(.22f,.5f)+across*side*(.33f-.18f*pos)+Vector3.up*Range(-.3f,.11f))*span;
                        var roll=across+Vector3.up*(side*Range(.46f,1.75f));
                        Frond(stem,delta,roll,delta.magnitude*.91f,light);
                    }
                }
                Frond(Vector3.Lerp(b,tip,.42f),span*(dir*.44f+Vector3.up*.08f),across,.38f*span,light);
            }
            for(int i=0;i<11;i++)
            {
                Vector3 start=Vector3.up*Range(.78f,bottom+.75f),dir=Radial(i*2.39996f);
                var end=start+dir*Range(.43f,1.04f)+Vector3.up*Range(-.45f,.34f);
                Limb(start,end,.043f,.009f,4,.64f);
                Limb(Vector3.Lerp(start,end,.61f),end+Vector3.up*Range(.09f,.39f)+dir*.13f,.021f,.005f,3,.58f);
            }
            var mesh=new Mesh{name="Fir "+variant};mesh.SetVertices(vertices);mesh.SetNormals(normals);
            mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
        }
    }
}
