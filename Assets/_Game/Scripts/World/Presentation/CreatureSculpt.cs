using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    // Independent, joint-local contour meshes. Shape, tint and wetness vary
    // along each curve. Attachment coordinates below are in rig metres.
    sealed class CreatureSculpt
    {
        readonly List<Object> resources;
        readonly List<Vector3> points=new List<Vector3>();
        readonly List<Vector4> rest=new List<Vector4>();
        readonly List<Vector2> uv=new List<Vector2>();
        readonly List<Color> dye=new List<Color>();
        readonly List<int> faces=new List<int>();
        readonly System.Random random=new System.Random(813);
        Material tissue;
        float R(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        static Color Flesh=>new Color(.072f,.024f,.021f,.36f);
        static Color Oxide=>new Color(.045f,.003f,.004f,.42f);
        static Color Ivory=>new Color(.325f,.228f,.111f,.35f);
        static Color Pitch=>new Color(.0034f,.0019f,.0027f,.14f);
        static Color Brass=>new Color(.087f,.037f,.012f,.35f);
        static Color Iron=>new Color(.043f,.052f,.055f,.31f);
        static Color Bone=>new Color(.044f,.036f,.022f,.17f);
        public CreatureSculpt(List<Object> owned)
        {
            resources=owned;
            tissue=new Material(Shader.Find("Last Light/Crawler skin")){name="Anatomical accents"};
            tissue.SetFloat("_Hide",8);tissue.SetFloat("_HighlightRolloff",1.7f);tissue.SetFloat("_SkinSpecular",.029f);
            resources.Add(tissue);
        }
        void Vertex(Vector3 p,Color color,float s,float t)
        {
            points.Add(p);rest.Add(new Vector4(p.x,p.y,p.z,1));
            uv.Add(new Vector2(s,t));dye.Add(color);
        }
        void Quad(int a,int b,int c,int d)
        {faces.Add(a);faces.Add(b);faces.Add(c);faces.Add(c);faces.Add(b);faces.Add(d);}
        void Curve(Vector3 a,Vector3 mid,Vector3 end,float r0,float r1,float r2,Color from,Color to,int rows=8,int sides=8)
        {
            int start=points.Count;
            var axis=(end-a).normalized;
            var basis=Vector3.Cross(axis,Mathf.Abs(axis.y)>.93f?Vector3.right:Vector3.up).normalized;
            for(int i=0;i<=rows;i++)
            {
                float t=i/(float)rows,u=1-t;
                Vector3 origin=u*u*a+2*u*t*mid+t*t*end;
                Vector3 dir=(u*(mid-a)+t*(end-mid)).normalized;
                var second=Vector3.Cross(dir,basis).normalized;
                basis=Vector3.Cross(second,dir);
                float radius=Mathf.Max(.00012f,u*u*r0+2*u*t*r1+t*t*r2);
                radius*=1+.087f*Mathf.Sin(start+13*t)+.048f*Mathf.Cos(start*.56f+21*t);
                Color col=Color.Lerp(from,to,Mathf.SmoothStep(0,1,t));
                for(int j=0;j<sides;j++)
                {
                    float angle=j*6.283185f/sides;
                    Vertex(origin+radius*(basis*Mathf.Cos(angle)+second*Mathf.Sin(angle)),col,j/(float)sides,t);
                    if(i==0)continue;
                    int k=start+(i-1)*sides+j,h=start+(i-1)*sides+(j+1)%sides;
                    Quad(k,h,k+sides,h+sides);
                }
            }
        }
        void Bead(Vector3 c,Vector3 scale,Color color,int edges=14)
        {
            int start=points.Count;int rows=edges/2;
            for(int r=0;r<=rows;r++)
            {
                float v=r/(float)rows,a=(v-.5f)*Mathf.PI,rad=Mathf.Cos(a);
                for(int j=0;j<edges;j++)
                {
                    float u=j/(float)edges,b=u*6.283185f;
                    Vertex(c+Vector3.Scale(scale,P(Mathf.Sin(b)*rad,Mathf.Sin(a),Mathf.Cos(b)*rad)),color,u,v);
                    if(r==0)continue;
                    int i=start+(r-1)*edges+j,k=start+(r-1)*edges+(j+1)%edges;
                    Quad(i,k,i+edges,k+edges);
                }
            }
        }
        Renderer Attach(Transform anchor,Matrix4x4 toJoint,string id,uint layer=1)
        {
            if(points.Count==0||!anchor)return null;
            for(int i=0;i<points.Count;i++)points[i]=toJoint.MultiplyPoint3x4(points[i]);
            var mesh=new Mesh{name=id};if(points.Count>65000)mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(points);mesh.SetColors(dye);mesh.SetUVs(0,uv);mesh.SetUVs(2,rest);
            mesh.SetTriangles(faces,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            mesh.UploadMeshData(true);resources.Add(mesh);
            var go=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(anchor,false);go.layer=LayerMask.NameToLayer("Decor");
            var r=go.GetComponent<MeshRenderer>();go.GetComponent<MeshFilter>().sharedMesh=mesh;
            r.sharedMaterial=tissue;r.renderingLayerMask=layer;
            r.shadowCastingMode=ShadowCastingMode.Off;r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            faces.Clear();dye.Clear();uv.Clear();points.Clear();rest.Clear();return r;
        }
        static Transform BoneNamed(Animator rig,string name)
        {
            foreach(var t in rig.GetComponentsInChildren<Transform>(true))if(t.name==name)return t;
            return null;
        }
        Renderer Bind(Transform owner,Transform joint,string id)=>Attach(joint,joint.worldToLocalMatrix*owner.localToWorldMatrix,id);
        static void Handed(System.Action<int> side){side(-1);side(1);}
        public void Walker(MonsterPresentation m)
        {
            // A blind, radially folded hood and asymmetric hook teeth. The
            // upper palate is fixed. Keep the authored lower bite morph clear.
            Handed(s=>{
                for(int i=0;i<6;i++)
                {
                    float k=i/5f,x=.041f+.139f*k;
                    Curve(P(s*x,1.617f-k*.086f,.934f),P(s*(x+.045f),1.705f-k*.081f,1.04f-k*.063f),
                        P(s*(.055f+.181f*k),1.819f-k*.102f,.818f),.004f,.011f+.013f*k,.003f,Oxide,Flesh);
                }
                for(int i=0;i<5;i++)
                {
                    float y=1.54f-i*.057f;
                    Curve(P(s*.141f,y,.91f),P(s*.249f,y-.026f,.949f),P(s*.233f,y+.015f,.692f),
                        .003f,.024f,.004f,Oxide,Flesh);
                }
                for(int i=0;i<9;i++)
                {
                    float t=i/8f;
                    Vector3 basePos=P(s*(.013f+.123f*t),1.614f-.079f*t*t,.943f);
                    float len=R(.042f,.084f)+(i==6?.057f:0);
                    Curve(basePos,basePos+P(s*.013f,-len*.47f,.038f),basePos+P(-s*.019f,-len,.012f),
                        R(.006f,.011f),.009f,0,new Color(.22f,.085f,.041f,.61f),Ivory,7,7);
                }
                for(int i=0;i<10;i++)
                {
                    float y=1.36f+i*.022f;
                    Curve(P(s*.146f,y,.926f),P(s*.163f,y-.014f,.966f),P(s*R(.084f,.128f),y-R(.017f,.055f),.959f),
                        .006f,.004f,0,Oxide,Color.Lerp(Ivory,Oxide,.26f),6,6);
                }
            });
            Bind(m.transform,m.head,"Palate and facial folds");
        }
        public void Cinder(CinderHead h)
        {
            var head=BoneNamed(h.animator,"Head");if(!head)return;
            Handed(s=>{
                // Torn cheek pulled into the upper jaw. The brow line falls
                // towards the bridge, preserving the white of the original eye.
                Curve(P(s*.024f,.854f,.368f),P(s*.099f,.862f,.397f),P(s*.193f,.915f,.203f),.004f,.021f,.006f,Flesh,Oxide);
                Curve(P(s*.05f,.806f,.349f),P(s*.116f,.773f,.351f),P(s*.158f,.848f,.282f),.005f,.018f,.004f,Pitch,Flesh);
                for(int i=0;i<5;i++)
                {
                    float y=.785f-i*.024f;
                    Curve(P(s*.182f,.787f-i*.014f,.221f),P(s*.13f,y,.379f),
                          P(s*.083f,.614f+.017f*i,.418f),.006f,.011f,.004f,Flesh,Oxide);
                }
                for(int k=0;k<8;k++)
                {
                    float t=k/8f;
                    var p=P(s*(.009f+t*.086f),.668f-.011f*t,.419f-.015f*t);
                    Curve(p,p+P(0,-.016f,.035f),p+P(-s*.007f,k==6?-.079f:R(-.05f,-.022f),.021f),
                        .006f,.007f,0,Oxide,Ivory,6,6);
                }
            });
            var r=Bind(h.transform,head,"Split cheeks");
            var renderers=new List<Renderer>(h.surfaces){r};h.surfaces=renderers.ToArray();
        }
        public void Amphibian(AquaticMonster fish)
        {
            var head=BoneNamed(fish.animator,"Head");if(!head)return;
            var moss=new Color(.009f,.037f,.029f,.39f);
            var patina=new Color(.019f,.082f,.062f,.34f);
            Handed(s=>{
                Curve(P(s*.032f,2.021f,.182f),P(s*.111f,2.081f,.181f),P(s*.219f,2.109f,-.026f),.014f,.051f,0,moss,patina);
                // A continuous, pleated gill cover. One closed cross section per
                // row keeps both sides visible without separate filament meshes.
                const int rows=28,ring=20;
                int start=points.Count;
                for(int i=0;i<=rows;i++)
                {
                    float u=i/(float)rows,fan=Mathf.Sin(Mathf.PI*u);
                    float fold=Mathf.Pow(.5f+.5f*Mathf.Cos(10*Mathf.PI*u+.6f*Mathf.Sin(8*u)),3);
                    var root=P(s*.117f,1.867f+u*.161f,.112f);
                    var rim=P(s*(.174f+fan*(.083f+.018f*fold)),1.803f+.302f*u,
                        -.112f-fan*(.095f+.024f*fold));
                    for(int k=0;k<ring;k++)
                    {
                        float theta=k*(2*Mathf.PI/ring),t=.5f-.5f*Mathf.Cos(theta);
                        float arch=Mathf.Sin(theta),bow=4*t*(1-t);
                        var p=Vector3.Lerp(root,rim,t);
                        p.x+=s*(bow*(.039f+fan*.014f*fold)+arch*(.009f+.012f*fan));
                        p.y+=bow*(.018f*u-.017f);
                        var membrane=Color.Lerp(new Color(.083f,.009f,.009f,.42f),moss,.17f+fold*.64f);
                        var color=Color.Lerp(membrane,patina,Mathf.SmoothStep(0,1,t*t));
                        Vertex(p,color,t,u);
                        if(i==0)continue;
                        int a=start+(i-1)*ring+k,b=start+(i-1)*ring+(k+1)%ring;
                        if(s>0)Quad(a,b,a+ring,b+ring);
                        else Quad(b,a,b+ring,a+ring);
                    }
                }
                for(int k=0;k<13;k++)
                {
                    float u=(k+.5f)/13f;
                    var p=P(s*.137f*u,1.954f-.04f*u*u,.281f-.123f*u*u);
                    Curve(p,p+P(.003f*s,-.016f,.018f),p+P(-.009f*s,R(-.065f,-.025f),.004f),.0049f,.004f,0,Oxide,Ivory,6,6);
                }
            });
            Bind(fish.transform,head,"Branchial fans");
        }
        public void Wolf(ZombieWolf wolf)
        {
            var head=BoneNamed(wolf.animator,"b_Head");
            if(!head)return;
            // Damaged side has a broken orbital rim. Keep the other
            // side intact and the original eye and socket exposed.
            Curve(P(-.024f,1.055f,.542f),P(-.083f,1.104f,.556f),P(-.128f,1.003f,.419f),.009f,.023f,.006f,Oxide,Bone);
            for(int i=0;i<11;i++)
            {
                var p=P(R(-.025f,.007f),R(1.012f,1.072f),.552f);
                Curve(p,p+P(R(-.06f,-.015f),-.042f,.032f),P(R(-.11f,-.084f),R(.918f,.965f),.548f),
                    .004f,.003f,.001f,Oxide,Flesh,6,4);
            }
            Handed(s=>{
                for(int i=0;i<8;i++)
                {
                    float z=.534f+i*.019f;
                    var p=P(s*(.065f-.002f*i),.945f,z);
                    Curve(p,p+P(s*.009f,-.036f,.018f),p+P(s*.003f,i==5?-.081f:R(-.05f,-.033f),.012f),
                        .009f,.006f,0,Oxide,Ivory,6,6);
                }
            });
            Bind(wolf.transform,head,"Broken orbital rim and teeth");
        }
        public void Crypt(SkeletonPresentation rig)
        {
            string label=rig.armoured?"Ossuary warden ":"Buried skeleton ";
            var cranium=rig.head.Find(label+"pierced cranium");
            if(!cranium)return;
            var orbit=rig.head.Find(label+"dark orbital interiors");
            if(orbit)
            {
                var r=orbit.GetComponent<MeshRenderer>();
                var mat=new Material(r.sharedMaterial){name="Soot inside skull"};
                mat.SetColor("_BaseColor",new Color(.022f,.015f,.012f));mat.SetFloat("_Smoothness",.01f);
                mat.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                r.sharedMaterial=mat;resources.Add(mat);
            }
            Handed(s=>{
                Curve(P(s*.007f,1.682f,.095f),P(s*.054f,1.698f,.106f),P(s*.111f,1.723f,.025f),.008f,.021f,.006f,Bone,Bone);
                Curve(P(s*.016f,1.632f,.085f),P(s*.083f,1.592f,.117f),P(s*.109f,1.656f,.036f),.004f,.017f,.008f,Bone,Bone);
                Curve(P(s*.006f,1.684f,.104f),P(s*.019f,1.64f,.115f),P(s*.026f,1.599f,.09f),.009f,.013f,.009f,Bone,Bone);
                Bead(P(s*.054f,1.66f,.082f),P(.041f,.033f,.014f),Pitch);
                var amber=rig.armoured?new Color(1,.29f,.038f,.62f):new Color(.39f,.212f,.066f,.48f);
                Bead(P(s*.046f,1.661f,.096f),P(.0032f,.0028f,.002f),amber);
                for(int i=0;i<4;i++)
                {
                    float x=.015f+.018f*i;
                    Curve(P(s*x,1.583f,.102f),P(s*x,1.594f,.12f-i*.005f),P(s*(x+.013f),1.638f,.077f),.004f,.013f,.003f,Bone,Bone);
                }
                if(rig.armoured)
                {
                    Curve(P(s*.004f,1.724f,.112f),P(s*.061f,1.788f,.129f),P(s*.137f,1.731f,.001f),.017f,.018f,.012f,Brass,Iron);
                    Curve(P(s*.118f,1.721f,.022f),P(s*.161f,1.636f,.123f),P(s*.094f,1.529f,.143f),.029f,.038f,.002f,Iron,Brass);
                    for(int j=0;j<5;j++)Bead(P(s*(.012f+.024f*j),1.754f,.134f-.013f*j),P(.006f,.007f,.009f),Brass,10);
                }
            });
            Bead(P(0,1.614f,.104f),P(.016f,.024f,.009f),Pitch);
            Attach(cranium,Matrix4x4.Translate(P(0,-1.61f,0)),"Carved sockets",SkeletonPresentation.RenderingLayer);
            var plate=rig.spine.Find(label+(rig.armoured?"forged cuirass and articulated fauld":"vertebrae and ribs"));
            if(!plate)return;
            Handed(s=>{
                // Splintered burial cloth and dried intercostal tissue. The key
                // and its recess in the middle of the breastplate stay clear.
                for(int j=0;j<27;j++)
                {
                    float u=j/26f;
                    var start=P(s*(.126f+.139f*u),1.493f-.026f*u,R(-.047f,.055f));
                    var mid=P(s*(.239f+.062f*u),1.586f-.115f*u,.085f);
                    var end=P(s*(.258f+.035f*u),1.311f-.15f*u+R(-.11f,.062f),.032f);
                    var cloth=rig.armoured?new Color(.092f,.012f,.009f,.18f):new Color(.082f,.061f,.043f,.16f);
                    Curve(start,mid,end,.014f,.017f,0,cloth,Pitch,7,5);
                }
                if(rig.armoured)
                {
                    for(int j=0;j<3;j++)
                    {
                        var h=j*.029f;
                        Curve(P(s*.048f,1.357f+h,.199f),P(s*.195f,1.426f+h,.213f),P(s*.242f,1.414f+h,.079f),
                            .003f,.009f,.004f,Brass,Iron);
                    }
                    for(int i=0;i<6;i++)Bead(P(s*.173f,1.18f+i*.036f,.148f),P(.009f,.009f,.009f),Brass,10);
                }
                else
                {
                    for(int j=0;j<31;j++)
                    {
                        float x=R(.077f,.168f);
                        Curve(P(s*x,R(1.365f,1.46f),.044f),P(s*R(.105f,.192f),1.324f,.153f),P(s*R(.057f,.185f),R(1.052f,1.28f),.042f),
                            .01f,.009f,.002f,new Color(.016f,.007f,.004f,.18f),Pitch,7,5);
                    }
                }
            });
            Attach(plate,Matrix4x4.Translate(P(0,-1.1f,0)),"Torn funerary mantle",SkeletonPresentation.RenderingLayer);
        }
    }
}
