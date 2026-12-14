using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Editor
{
    // Original articulated bone anatomy. Geometry is saved as native mesh assets;
    // all long bones, ribs and the pierced skull retain UVs and PBR materials.
    public static partial class CemeteryArt
    {
        public const string Folder=ProjectSetup.Root+"/Cemetery";
        public static void PrepareSurfaces()
        {
            foreach(string key in new[]{"CryptStone","CryptBone","CryptIron"})foreach(string suffix in new[]{"_BaseColor","_Normal","_Mask"})
            {
                string path="Assets/_Game/Art/Textures/"+key+suffix+".png";
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(!importer)throw new InvalidOperationException("Prepare cemetery PBR sources before installation: "+path);
                var type=suffix=="_Normal"?TextureImporterType.NormalMap:TextureImporterType.Default;bool srgb=suffix=="_BaseColor";
                if(importer.textureType==type&&importer.sRGBTexture==srgb&&importer.wrapMode==TextureWrapMode.Repeat&&importer.anisoLevel==8&&importer.textureCompression==TextureImporterCompression.CompressedHQ&&importer.npotScale==TextureImporterNPOTScale.None)continue;
                importer.textureType=type;importer.sRGBTexture=srgb;importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=8;importer.mipmapEnabled=true;
                importer.maxTextureSize=2048;importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.CompressedHQ;importer.SaveAndReimport();
            }
        }
        public static Mesh Save(string name,Mesh mesh)
        {
            Directory.CreateDirectory(Folder);string path=Folder+"/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);return old;}
            AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static Mesh Reduced(Mesh source,float grid,string name)
        {
            var v=source.vertices;var n=source.normals;var uv=source.uv;var buckets=new Dictionary<(Vector3Int,Vector3Int),int>();
            var positions=new List<Vector3>();var texture=new List<Vector2>();var counts=new List<int>();var remap=new int[v.Length];
            for(int i=0;i<v.Length;i++)
            {
                var key=(Vector3Int.RoundToInt(v[i]/grid),Vector3Int.RoundToInt(n[i]*2));
                if(!buckets.TryGetValue(key,out int index)){index=positions.Count;buckets.Add(key,index);positions.Add(Vector3.zero);texture.Add(Vector2.zero);counts.Add(0);}
                remap[i]=index;positions[index]+=v[i];texture[index]+=uv[i];counts[index]++;
            }
            for(int i=0;i<positions.Count;i++){positions[i]/=counts[i];texture[i]/=counts[i];}
            var indices=new List<int>();var original=source.triangles;
            for(int i=0;i<original.Length;i+=3){int a=remap[original[i]],b=remap[original[i+1]],c=remap[original[i+2]];if(a!=b&&a!=c&&b!=c)indices.AddRange(new[]{a,b,c});}
            var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(positions);mesh.SetUVs(0,texture);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();return Save(name,mesh);
        }
        public static Material Surface(string name,string texture,Color tint,float tiling=1,float metal=0)
        {
            Directory.CreateDirectory(Folder);string path=Folder+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            string prefix="Assets/_Game/Art/Textures/"+texture;
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_BaseColor.png"));
            mat.SetTexture("_BumpMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_Normal.png"));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.35f);
            mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_Mask.png"));mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            mat.SetTexture("_OcclusionMap",AssetDatabase.LoadAssetAtPath<Texture2D>(prefix+"_Mask.png"));mat.EnableKeyword("_OCCLUSIONMAP");mat.SetFloat("_OcclusionStrength",.8f);
            mat.SetColor("_BaseColor",tint);mat.SetTextureScale("_BaseMap",Vector2.one*tiling);mat.SetFloat("_Metallic",metal);mat.SetFloat("_Smoothness",metal>0 ? .44f : .24f);
            EditorUtility.SetDirty(mat);return mat;
        }
        public static Material CryptSurface(string name,string texture,Color tint,float tiling=1,float relief=.75f)
        {
            var mat=Surface(name,texture,tint,tiling);
            mat.SetFloat("_BumpScale",relief);mat.SetFloat("_Smoothness",1);mat.SetFloat("_OcclusionStrength",.9f);mat.enableInstancing=true;
            EditorUtility.SetDirty(mat);return mat;
        }
        public sealed class Geometry
        {
            readonly List<Vector3> vertices=new List<Vector3>();readonly List<Vector2> uvs=new List<Vector2>();readonly List<int> triangles=new List<int>();
            public void Triangle(int a,int b,int c){triangles.Add(a);triangles.Add(b);triangles.Add(c);}
            public void Ellipsoid(Vector3 centre,Vector3 scale,int sides=20,int rows=12,Func<Vector3,bool> hole=null)
            {
                int start=vertices.Count;
                for(int row=0;row<=rows;row++)for(int side=0;side<=sides;side++)
                {
                    float a=row*Mathf.PI/rows,b=side*Mathf.PI*2/sides;
                    vertices.Add(centre+Vector3.Scale(scale,new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Cos(a),Mathf.Sin(a)*Mathf.Sin(b))));uvs.Add(new Vector2(side/(float)sides,row/(float)rows));
                    if(row<rows&&side<sides)
                    {
                        int n=start+row*(sides+1)+side;
                        // The optional skull openings are actual missing surface,
                        // with recessed socket linings and separate orbital rims.
                        float aa=(row+.5f)*Mathf.PI/rows,bb=(side+.5f)*Mathf.PI*2/sides;
                        Vector3 p=centre+Vector3.Scale(scale,new Vector3(Mathf.Sin(aa)*Mathf.Cos(bb),Mathf.Cos(aa),Mathf.Sin(aa)*Mathf.Sin(bb)));
                        if(hole!=null&&hole(p))continue;
                        Triangle(n,n+1,n+sides+1);Triangle(n+1,n+sides+2,n+sides+1);
                    }
                }
            }
            public void Tube(IList<Vector3> points,IList<float> sizes,int sides=12)
            {
                int start=vertices.Count;
                for(int i=0;i<points.Count;i++)
                {
                    Vector3 axis=(points[Mathf.Min(i+1,points.Count-1)]-points[Mathf.Max(0,i-1)]).normalized;
                    Vector3 a=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.right:Vector3.up).normalized,b=Vector3.Cross(axis,a);
                    for(int j=0;j<=sides;j++)
                    {
                        float angle=j*Mathf.PI*2/sides;vertices.Add(points[i]+(a*Mathf.Cos(angle)+b*Mathf.Sin(angle))*sizes[i]);uvs.Add(new Vector2(j/(float)sides,i*.13f));
                        if(i>0&&j<sides){int n=start+i*(sides+1)+j;Triangle(n-sides-1,n-sides,n);Triangle(n-sides,n+1,n);}
                    }
                }
                for(int j=1;j<sides;j++){Triangle(start,start+j+1,start+j);int n=start+(points.Count-1)*(sides+1);Triangle(n,n+j,n+j+1);}
            }
            public void Line(Vector3 a,Vector3 b,float radius,int sides=10)=>Tube(new[]{a,b},new[]{radius,radius},sides);
            public void Bone(Vector3 a,Vector3 b,float radius)
            {
                Tube(new[]{a,Vector3.Lerp(a,b,.15f),Vector3.Lerp(a,b,.48f),Vector3.Lerp(a,b,.85f),b},new[]{radius*1.22f,radius*.9f,radius*.62f,radius*.9f,radius*1.2f},12);
                Ellipsoid(a,new Vector3(radius*1.35f,radius,radius),12,8);Ellipsoid(b,new Vector3(radius*1.25f,radius,radius),12,8);
            }
            public void Box(Vector3 p,Vector3 size)
            {
                var corners=new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)};
                var faces=new[]{new[]{0,3,2,1},new[]{4,5,6,7},new[]{0,4,7,3},new[]{1,2,6,5},new[]{0,1,5,4},new[]{3,7,6,2}};
                foreach(var face in faces)
                {
                    Vector3 normal=Vector3.Cross(corners[face[1]]-corners[face[0]],corners[face[2]]-corners[face[0]]);
                    int n=vertices.Count;
                    foreach(int index in face)
                    {
                        Vector3 v=p+Vector3.Scale(corners[index],size)*.5f;vertices.Add(v);
                        // Each face needs two varying axes; using a constant axis collapses stone into stripes.
                        uvs.Add(Mathf.Abs(normal.y)>0?new Vector2(v.x,v.z):Mathf.Abs(normal.x)>0?new Vector2(v.z,v.y):new Vector2(v.x,v.y));
                    }
                    Triangle(n,n+1,n+2);Triangle(n,n+2,n+3);
                }
            }
            public void Shell(int columns,int rows,Func<float,float,Vector3> surface,Vector3 inward,bool reverse=false)
            {
                int start=vertices.Count,stride=columns+1,count=stride*(rows+1);
                for(int layer=0;layer<2;layer++)for(int y=0;y<=rows;y++)for(int x=0;x<=columns;x++)
                {vertices.Add(surface(x/(float)columns,y/(float)rows)+inward*layer);uvs.Add(new Vector2(x/(float)columns,y/(float)rows));}
                void Face(int a,int b,int c){if(reverse)Triangle(a,c,b);else Triangle(a,b,c);}
                for(int y=0;y<rows;y++)for(int x=0;x<columns;x++)
                {
                    int a=start+y*stride+x;Face(a,a+1,a+stride);Face(a+1,a+stride+1,a+stride);
                    Face(a+count,a+stride+count,a+1+count);Face(a+1+count,a+stride+count,a+stride+1+count);
                }
                void Edge(int a,int b){Face(a,b,a+count);Face(b,b+count,a+count);}
                for(int x=0;x<columns;x++){Edge(start+x+1,start+x);Edge(start+rows*stride+x,start+rows*stride+x+1);}
                for(int y=0;y<rows;y++){Edge(start+y*stride,start+(y+1)*stride);Edge(start+(y+1)*stride+columns,start+y*stride+columns);}
            }
            public void Arc(Vector3 centre,float width,float height,float radius,float from=0,float to=360,int segments=32)
            {
                var points=new Vector3[segments+1];var sizes=new float[points.Length];
                for(int j=0;j<=segments;j++){float a=Mathf.Lerp(from,to,j/(float)segments)*Mathf.Deg2Rad;points[j]=centre+new Vector3(Mathf.Sin(a)*width,Mathf.Cos(a)*height,0);sizes[j]=radius;}Tube(points,sizes,10);
            }
            public GameObject Object(string name,Transform parent,Material material,Vector3? origin=null)
            {
                var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};Vector3 offset=origin??Vector3.zero;
                mesh.SetVertices(vertices.Select(p=>p-offset).ToList());mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uvs);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.layer=LayerMask.NameToLayer("Decor");
                go.GetComponent<MeshFilter>().sharedMesh=Save(name,mesh);go.GetComponent<MeshRenderer>().sharedMaterial=material;return go;
            }
        }
        public static GameObject Skeleton(bool armoured)
        {
            string label=armoured?"Ossuary warden":"Buried skeleton";
            var bone=CryptSurface(armoured?"Warden grave-stained bone":"Ancient porous bone","CryptBone",armoured?new Color(.34f,.36f,.38f):new Color(.24f,.26f,.29f),1,.85f);
            var steel=CryptSurface("Ossuary blackened iron","CryptIron",new Color(.85f,.87f,.89f),1.2f,.95f);
            var dark=Surface("Recessed skull cavities","BodyLeather",new Color(.025f,.018f,.012f));
            var root=new GameObject(label);var rig=root.AddComponent<SkeletonPresentation>();rig.armoured=armoured;
            var bind=new Dictionary<Transform,Vector3>();var parts=new List<Transform>();
            Transform Joint(string name,Transform parent,Vector3 position)
            {var t=new GameObject(name).transform;t.SetParent(parent,false);t.position=position;bind[t]=position;return t;}
            Transform Part(string name,Transform parent,Material mat,Action<Geometry> fill)
            {var g=new Geometry();fill(g);var go=g.Object(label+" "+name,parent,mat,bind[parent]);go.GetComponent<Renderer>().renderingLayerMask=SkeletonPresentation.RenderingLayer;parts.Add(go.transform);return go.transform;}
            rig.pelvis=Joint("Pelvis",root.transform,new Vector3(0,.92f,0));rig.spine=Joint("Rib cage",rig.pelvis,new Vector3(0,1.10f,0));
            rig.neck=Joint("Neck",rig.spine,new Vector3(0,1.51f,0));rig.head=Joint("Skull",rig.neck,new Vector3(0,1.61f,0));rig.jaw=Joint("Mandible",rig.head,new Vector3(0,1.55f,.015f));
            Part("pelvic ring",rig.pelvis,bone,g=>{
                for(int side=-1;side<=1;side+=2){g.Ellipsoid(new Vector3(side*.11f,1.01f,-.015f),new Vector3(.092f,.09f,.033f));g.Arc(new Vector3(side*.082f,.92f,.025f),.062f,.073f,.018f);}
                g.Bone(new Vector3(0,.9f,-.035f),new Vector3(0,1.07f,-.025f),.032f);g.Line(new Vector3(-.08f,.86f,.04f),new Vector3(.08f,.86f,.04f),.019f);
            });
            Part("vertebrae and ribs",rig.spine,bone,g=>{
                for(int i=0;i<10;i++){float y=1.07f+i*.045f;g.Ellipsoid(new Vector3(0,y,-.04f),new Vector3(.032f,.019f,.026f),14,8);g.Line(new Vector3(-.045f,y,-.045f),new Vector3(.045f,y,-.045f),.010f);}
                for(int row=0;row<7;row++)for(int side=-1;side<=1;side+=2){var points=new Vector3[25];var radii=new float[25];float width=.185f+.035f*Mathf.Sin(row/6f*Mathf.PI);
                    for(int i=0;i<25;i++){float a=i*Mathf.PI/24;points[i]=new Vector3(side*Mathf.Sin(a)*width,1.17f+row*.048f-.05f*Mathf.Sin(a),-.045f+.19f*(1-Mathf.Cos(a))*.5f);radii[i]=.010f+(row%2)*.001f;}g.Tube(points,radii,10);}
                g.Bone(new Vector3(0,1.25f,.145f),new Vector3(0,1.49f,.145f),.022f);
                for(int s=-1;s<=1;s+=2){g.Tube(new[]{new Vector3(0,1.50f,.10f),new Vector3(s*.12f,1.53f,.08f),new Vector3(s*.245f,1.49f,0)},new[]{.018f,.017f,.022f});g.Ellipsoid(new Vector3(s*.13f,1.40f,-.08f),new Vector3(.09f,.10f,.018f));}
            });
            Part("cervical vertebrae",rig.neck,bone,g=>{for(int i=0;i<4;i++)g.Ellipsoid(new Vector3(0,1.52f+i*.023f,-.015f),new Vector3(.025f,.011f,.022f),12,8);});
            Part("pierced cranium",rig.head,bone,g=>{
                g.Ellipsoid(new Vector3(0,1.682f,-.008f),new Vector3(.126f,.145f,.111f),64,44,p=>p.z>.05f&&((Mathf.Pow((Mathf.Abs(p.x)-.054f)/.043f,2)+Mathf.Pow((p.y-1.663f)/.037f,2)<1.15f)||(Mathf.Abs(p.x)<.017f&&p.y<1.635f)));
                for(int s=-1;s<=1;s+=2){g.Arc(new Vector3(s*.054f,1.663f,.083f),.043f,.036f,.009f);g.Tube(new[]{new Vector3(s*.092f,1.65f,.03f),new Vector3(s*.095f,1.605f,.079f),new Vector3(s*.044f,1.588f,.10f)},new[]{.015f,.012f,.013f});g.Line(new Vector3(s*.023f,1.63f,.089f),new Vector3(s*.030f,1.583f,.105f),.012f);}
                g.Ellipsoid(new Vector3(0,1.579f,.077f),new Vector3(.057f,.018f,.030f));
                for(int i=0;i<11;i++){float a=(i/10f-.5f)*2.5f;g.Ellipsoid(new Vector3(Mathf.Sin(a)*.058f,1.559f,.064f+Mathf.Cos(a)*.047f),new Vector3(.0055f,.011f,.006f),8,6);}
            });
            Part("dark orbital interiors",rig.head,dark,g=>{
                for(int s=-1;s<=1;s+=2)g.Ellipsoid(new Vector3(s*.054f,1.663f,.052f),new Vector3(.037f,.032f,.024f));
                g.Ellipsoid(new Vector3(0,1.615f,.073f),new Vector3(.018f,.024f,.013f));
            });
            Part("mandible and lower teeth",rig.jaw,bone,g=>{
                var points=new Vector3[29];var radii=new float[29];for(int i=0;i<29;i++){float a=(i/28f-.5f)*Mathf.PI;points[i]=new Vector3(Mathf.Sin(a)*.086f,1.535f-.031f*Mathf.Cos(a),.014f+.09f*Mathf.Cos(a));radii[i]=.012f;}g.Tube(points,radii,10);
                for(int side=-1;side<=1;side+=2)g.Bone(new Vector3(side*.086f,1.535f,.014f),new Vector3(side*.09f,1.606f,.012f),.012f);
                for(int i=0;i<10;i++){float a=(i/9f-.5f)*2.5f;g.Ellipsoid(new Vector3(Mathf.Sin(a)*.061f,1.530f,.04f+Mathf.Cos(a)*.052f),new Vector3(.005f,.010f,.006f),8,6);}
            });
            rig.upperArms=new Transform[2];rig.forearms=new Transform[2];rig.thighs=new Transform[2];rig.shins=new Transform[2];rig.feet=new Transform[2];
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;string suffix=side<0?" L":" R";
                Vector3 shoulder=new Vector3(side*.245f,1.49f,0),elbow=new Vector3(side*.315f,1.12f,.012f),wrist=new Vector3(side*.34f,.84f,.025f);
                var upper=rig.upperArms[i]=Joint("Humerus"+suffix,rig.spine,shoulder);var fore=rig.forearms[i]=Joint("Forearm"+suffix,upper,elbow);
                Part("humerus"+suffix,upper,bone,g=>g.Bone(shoulder,elbow,.025f));
                Part("radius ulna digits"+suffix,fore,bone,g=>{
                    g.Bone(elbow+Vector3.right*.012f,wrist+Vector3.right*.012f,.014f);g.Bone(elbow-Vector3.right*.012f,wrist-Vector3.right*.012f,.013f);
                    for(int finger=0;finger<4;finger++){var a=wrist+new Vector3((finger-1.5f)*.017f,-.022f,0);var b=a+new Vector3(0,-.065f,.007f);g.Bone(a,b,.007f);g.Bone(b,b+new Vector3(0,-.045f,.015f),.005f);g.Bone(b+new Vector3(0,-.045f,.015f),b+new Vector3(0,-.072f,.028f),.004f);}
                    g.Bone(wrist+new Vector3(-side*.025f,-.01f,0),wrist+new Vector3(-side*.052f,-.075f,.035f),.008f);
                });
                Vector3 hip=new Vector3(side*.115f,.92f,0),knee=new Vector3(side*.13f,.51f,.025f),ankle=new Vector3(side*.13f,.12f,.012f);
                var thigh=rig.thighs[i]=Joint("Femur"+suffix,rig.pelvis,hip);var shin=rig.shins[i]=Joint("Tibia"+suffix,thigh,knee);var foot=rig.feet[i]=Joint("Tarsals"+suffix,shin,ankle);
                Part("femur patella"+suffix,thigh,bone,g=>{g.Bone(hip,knee,.035f);g.Ellipsoid(knee+Vector3.forward*.025f,new Vector3(.030f,.035f,.017f));});
                Part("tibia fibula"+suffix,shin,bone,g=>{g.Bone(knee,ankle,.026f);g.Bone(knee+Vector3.right*side*.03f,ankle+Vector3.right*side*.026f,.011f);});
                Part("heel metatarsals toes"+suffix,foot,bone,g=>{
                    g.Ellipsoid(ankle-Vector3.up*.031f,new Vector3(.039f,.029f,.058f));
                    for(int toe=0;toe<5;toe++){var a=ankle+new Vector3((toe-2)*.016f,-.046f,.025f);var b=a+new Vector3(0,-.012f,.10f);g.Bone(a,b,.008f);g.Bone(b,b+Vector3.forward*(.04f-toe*.004f),.006f);}
                });
                if(armoured)
                {
                    Part("layered pauldron"+suffix,upper,steel,g=>Pauldron(g,shoulder,side));
                    Part("riveted vambrace"+suffix,fore,steel,g=>Vambrace(g,elbow,wrist));
                    Part("shaped greave"+suffix,shin,steel,g=>Greave(g,knee,ankle));
                }
            }
            if(armoured)
            {
                Part("forged cuirass and articulated fauld",rig.spine,steel,Cuirass);
                var leather=Surface("Warden worn leather straps","BodyLeather",new Color(.14f,.085f,.045f),2);
                Part("cuirass leather harness",rig.spine,leather,g=>{
                    foreach(float y in new[]{1.08f,1.39f})for(int s=-1;s<=1;s+=2)g.Box(new Vector3(s*.20f,y,0),new Vector3(.035f,.035f,.26f));
                });
                Part("open face iron crown",rig.head,steel,g=>{
                    var band=new Vector3[33];var sizes=new float[33];for(int i=0;i<33;i++){float a=i*Mathf.PI*2/32;band[i]=new Vector3(Mathf.Sin(a)*.128f,1.73f,Mathf.Cos(a)*.109f);sizes[i]=.015f;}g.Tube(band,sizes,10);
                    for(int i=0;i<7;i++){float a=i*Mathf.PI*2/7;Vector3 p=new Vector3(Mathf.Sin(a)*.115f,1.76f,Mathf.Cos(a)*.095f);g.Tube(new[]{p,p+Vector3.up*(.065f+i%2*.025f)},new[]{.016f,.002f},8);}
                });
                rig.sword=Part("warden bevelled sword",rig.forearms[1],steel,g=>{
                    g.Box(new Vector3(.34f,.77f,.06f),new Vector3(.018f,.18f,.022f));g.Box(new Vector3(.34f,.68f,.06f),new Vector3(.19f,.025f,.032f));
                    g.Tube(new[]{new Vector3(.34f,.66f,.06f),new Vector3(.34f,.14f,.06f),new Vector3(.34f,-.025f,.06f)},new[]{.037f,.030f,.0008f},4);
                    g.Ellipsoid(new Vector3(.34f,.86f,.06f),new Vector3(.022f,.020f,.018f),12,8);
                });
                Part("sword wrapped grip",rig.forearms[1],leather,g=>g.Box(new Vector3(.34f,.78f,.061f),new Vector3(.027f,.14f,.027f)));
            }
            rig.fragments=parts.ToArray();rig.fragmentPositions=parts.Select(t=>t.localPosition).ToArray();rig.fragmentRotations=parts.Select(t=>t.localRotation).ToArray();
            var tiers=new List<Renderer>[] {new List<Renderer>(),new List<Renderer>(),new List<Renderer>()};
            foreach(var part in parts)
            {
                var original=part.GetComponent<MeshRenderer>();tiers[0].Add(original);
                for(int tier=1;tier<=2;tier++)
                {
                    var child=new GameObject(part.name+" LOD"+tier,typeof(MeshFilter),typeof(MeshRenderer));child.transform.SetParent(part,false);child.layer=LayerMask.NameToLayer("Decor");
                    child.GetComponent<MeshFilter>().sharedMesh=Reduced(part.GetComponent<MeshFilter>().sharedMesh,tier==1 ? .010f : .022f,part.name+" LOD"+tier);
                    var renderer=child.GetComponent<MeshRenderer>();renderer.sharedMaterial=original.sharedMaterial;renderer.renderingLayerMask=SkeletonPresentation.RenderingLayer;tiers[tier].Add(renderer);
                }
            }
            var lod=root.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.075f,tiers[0].ToArray()),new LOD(.035f,tiers[1].ToArray()),new LOD(.014f,tiers[2].ToArray())});lod.RecalculateBounds();
            string prefabPath=Folder+"/"+label+".prefab";var prefab=PrefabUtility.SaveAsPrefabAsset(root,prefabPath);UnityEngine.Object.DestroyImmediate(root);return prefab;
        }
    }
}
