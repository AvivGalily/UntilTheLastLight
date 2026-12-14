using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Game.Editor
{
    public static partial class ProjectSetup
    {
        static Material cryptStone,cryptMoss,cryptIron,cryptFloor,cryptMortar;
        static GameObject CryptBox(string name,Vector3 p,Vector3 size,Material mat,Transform parent,bool collision=true)
        {
            var go=Box(name,p,size,mat,parent,collision);
            if(collision)go.isStatic=true;
            return go;
        }
        static void CemeteryMaterials()
        {
            CemeteryArt.PrepareSurfaces();
            cryptStone=CemeteryArt.Surface("Weathered cemetery limestone","Stone",new Color(.73f,.72f,.65f),1.1f);
            cryptMoss=CemeteryArt.Surface("Burial ground lichen","PH_MossRock",new Color(.62f,.66f,.53f),1.6f);
            cryptIron=CemeteryArt.Surface("Cemetery oxidised iron","LabSteel",new Color(.24f,.25f,.22f),2,.8f);
            cryptFloor=CemeteryArt.CryptSurface("Ossuary worn paving","CryptStone",new Color(.43f,.43f,.41f),1.1f,.65f);
            cryptMortar=CemeteryArt.CryptSurface("Ossuary recessed mortar","CryptStone",new Color(.28f,.27f,.24f),1.3f,.7f);
        }
        static WorldItem CryptItem(GameObject go,string id,ItemKind kind)
        {
            go.layer=LayerMask.NameToLayer("Interactable");var item=go.AddComponent<WorldItem>();item.persistentId=id;item.kind=kind;items.Add(item);return item;
        }
        static void GraveText(Transform parent,string text,Vector3 p,float width,float height,float size)
        {
            var go=new GameObject("Carved inscription",typeof(TextMeshPro));go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,180,0);
            var label=go.GetComponent<TextMeshPro>();label.font=font;label.text=text;label.fontSize=size;label.alignment=TextAlignmentOptions.Center;label.color=new Color(.09f,.085f,.068f);
            label.enableAutoSizing=true;label.fontSizeMin=.8f;label.fontSizeMax=size;label.rectTransform.sizeDelta=new Vector2(width,height);label.textWrappingMode=TextWrappingModes.NoWrap;
            go.layer=LayerMask.NameToLayer("Decor");go.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        static Mesh GraveMarkerMesh()
        {
            var profile=new List<Vector2>{new Vector2(-.49f,0),new Vector2(.49f,0)};
            for(int i=0;i<=24;i++){float a=i*Mathf.PI/24;profile.Add(new Vector2(Mathf.Cos(a)*.49f,1.05f+Mathf.Sin(a)*.34f));}
            var vertices=new List<Vector3>();var uv=new List<Vector2>();var tris=new List<int>();int n=profile.Count;
            for(int side=0;side<2;side++)
            {
                int start=vertices.Count;vertices.Add(new Vector3(0,.65f,side==0 ? .115f : -.115f));uv.Add(new Vector2(.5f,.5f));
                foreach(var p in profile){vertices.Add(new Vector3(p.x,p.y,side==0 ? .115f : -.115f));uv.Add(new Vector2(p.x+.5f,p.y));}
                for(int j=0;j<n;j++){int a=start+1+j,b=start+1+(j+1)%n;tris.AddRange(side==0?new[]{start,a,b}:new[]{start,b,a});}
            }
            for(int j=0;j<n;j++)
            {
                Vector2 a=profile[j],b=profile[(j+1)%n];int start=vertices.Count;
                vertices.AddRange(new[]{new Vector3(a.x,a.y,.115f),new Vector3(a.x,a.y,-.115f),new Vector3(b.x,b.y,-.115f),new Vector3(b.x,b.y,.115f)});
                uv.AddRange(new[]{Vector2.zero,Vector2.right*.23f,new Vector2(.23f,Vector2.Distance(a,b)),new Vector2(0,Vector2.Distance(a,b))});tris.AddRange(new[]{start,start+1,start+2,start,start+2,start+3});
            }
            var mesh=new Mesh{name="Rounded Victorian grave marker"};mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return CemeteryArt.Save(mesh.name,mesh);
        }
        static void MakeGraves(Transform parent)
        {
            string[] names={"Eleanor Vale","Thomas Wren","Martha Bell","Samuel Pike","Alice Finch","Arthur Reed","Rose Hale","Edith Marsh","Henry Ward","Agnes Crowe","Miriam Ward","Jonas Ash"};
            int[] births={1801,1824,1846,1879,1885,1891,1863,1872,1800,1921,1817,1838};
            int[] deaths={1868,1851,1928,1915,1894,1910,1911,1937,1873,1950,1906,1892};
            var mesh=GraveMarkerMesh();
            for(int i=0;i<names.Length;i++)
            {
                var root=new GameObject("Grave - "+names[i],typeof(GraveInscription)).transform;root.SetParent(parent,false);
                root.localPosition=new Vector3(new[]{-10f,-6.5f,6.5f,10f}[i%4],0,-8+(i/4)*8);root.localRotation=Quaternion.Euler(0,(i%3-1)*5,(i%5-2)*.8f);
                var inscription=root.GetComponent<GraveInscription>();inscription.person=names[i];inscription.born=births[i];inscription.died=deaths[i];
                CryptBox("Settled grave bed",new Vector3(0,.055f,1.06f),new Vector3(1.32f,.11f,2.45f),cryptMoss,root);
                CryptBox("Stone grave ledger",new Vector3(0,.13f,1.10f),new Vector3(1.03f,.075f,2.09f),cryptStone,root);
                CryptBox("Marker plinth",new Vector3(0,.14f,-.01f),new Vector3(1.16f,.24f,.44f),cryptMoss,root);
                var marker=new GameObject("Weathered inscribed headstone",typeof(MeshFilter),typeof(MeshRenderer),typeof(BoxCollider));marker.transform.SetParent(root,false);marker.transform.localPosition=Vector3.up*.23f;
                marker.layer=LayerMask.NameToLayer("WorldSolid");marker.isStatic=true;marker.GetComponent<MeshFilter>().sharedMesh=mesh;marker.GetComponent<MeshRenderer>().sharedMaterial=cryptStone;
                marker.GetComponent<BoxCollider>().center=new Vector3(0,.68f,0);marker.GetComponent<BoxCollider>().size=new Vector3(.99f,1.4f,.24f);
                GraveText(marker.transform,inscription.Inscription,new Vector3(0,.63f,.117f),.88f,.86f,2.7f);
                var border=new CemeteryArt.Geometry();border.Arc(new Vector3(0,1.055f,.122f),.395f,.25f,.012f,-90,90,24);border.Object("Marker carved arch "+i,marker.transform,cryptMoss);
            }
        }
        static void MakeCemeteryFence(Transform parent)
        {
            for(int axis=0;axis<2;axis++)for(int side=-1;side<=1;side+=2)
            {
                for(int i=-12;i<=12;i+=2)
                {
                    if((axis==0&&side==-1||axis==1&&side==1)&&Mathf.Abs(i)<3)continue;
                    Vector3 p=axis==0?new Vector3(i,.42f,side*13):new Vector3(side*13,.42f,i);
                    CryptBox("Cemetery boundary masonry",p,axis==0?new Vector3(1.97f,.84f,.40f):new Vector3(.40f,.84f,1.97f),cryptMoss,parent);
                    CryptBox("Iron fence post",p+Vector3.up*.39f,new Vector3(.06f,1.05f,.06f),cryptIron,parent);
                }
            }
            foreach(float x in new[]{-2.7f,2.7f})
            {
                CryptBox("Cemetery entrance pillar",new Vector3(x,1.03f,-13),new Vector3(.67f,2.06f,.67f),cryptStone,parent);
                CryptBox("Entrance capstone",new Vector3(x,2.1f,-13),new Vector3(.85f,.16f,.85f),cryptMoss,parent);
            }
            CryptBox("Old burial ground sign",new Vector3(0,2.4f,-13),new Vector3(5.8f,.48f,.22f),cryptMoss,parent);
            var sign=new GameObject("Cemetery entrance inscription").transform;sign.SetParent(parent,false);sign.localPosition=new Vector3(0,2.4f,-13.12f);sign.localRotation=Quaternion.Euler(0,180,0);
            GraveText(sign,"BLACKPINE BURIAL GROUND\n1800 — 1950",Vector3.zero,5.0f,.40f,3.2f);
        }
        static void GroundOpening()
        {
            var original=GameObject.Find("Ground");var old=GameObject.Find("Ground around cemetery");
            var mat=original?original.GetComponent<Renderer>().sharedMaterial:old.GetComponentInChildren<Renderer>().sharedMaterial;
            if(original)UnityEngine.Object.DestroyImmediate(original);if(old)UnityEngine.Object.DestroyImmediate(old);
            var root=new GameObject("Ground around cemetery").transform;Vector3 c=CemeteryLayout.Centre;
            float half=ForestLayout.Size*.5f,minX=c.x-1.65f,maxX=c.x+1.65f,minZ=c.z-3.45f,maxZ=c.z+3.45f;
            void Patch(string name,float left,float right,float back,float front)=>CryptBox(name,new Vector3((left+right)*.5f,-.5f,(back+front)*.5f),new Vector3(right-left,1,front-back),mat,root);
            Patch("West continuous soil",-half,minX,-half,half);Patch("East continuous soil",maxX,half,-half,half);
            Patch("South continuous soil",minX,maxX,-half,minZ);Patch("North continuous soil",minX,maxX,maxZ,half);
        }
        static void ClearCemeterySite()
        {
            foreach(var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if(CemeteryLayout.InCemetery(go.transform.position,1.8f)&&(go.GetComponent<CapsuleCollider>()||go.GetComponent<HeroTree>()))UnityEngine.Object.DestroyImmediate(go);
            }
            var understory=GameObject.Find("Original forest understory");
            if(understory)foreach(var t in understory.GetComponentsInChildren<Transform>().Where(t=>t.parent==understory.transform).ToArray())if(CemeteryLayout.InCemetery(t.position,1))UnityEngine.Object.DestroyImmediate(t.gameObject);
            foreach(var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if(filter.name!="Worn service trail")continue;var old=filter.sharedMesh;var vertices=old.vertices;var indices=old.triangles;var kept=new List<int>();
                for(int i=0;i<indices.Length;i+=3)
                {
                    bool remove=false;for(int j=0;j<3;j++)if(CemeteryLayout.InCemetery(filter.transform.TransformPoint(vertices[indices[i+j]])))remove=true;
                    if(!remove)kept.AddRange(new[]{indices[i],indices[i+1],indices[i+2]});
                }
                if(kept.Count==indices.Length)continue;var mesh=UnityEngine.Object.Instantiate(old);mesh.triangles=kept.ToArray();filter.sharedMesh=CemeteryArt.Save("Cemetery clipped trail "+AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(old)),mesh);
            }
        }
        static void GraveEntrance(CemeteryEncounter encounter,Transform root)
        {
            var masonry=new CemeteryArt.Geometry();
            foreach(float x in new[]{-1.80f,1.80f})CryptBox("Central vault kerb",new Vector3(x,.09f,0),new Vector3(.30f,.18f,7.1f),cryptMoss,root);
            var slab=CryptBox("Move central grave ledger with E",new Vector3(0,.17f,0),new Vector3(3.3f,.28f,6.9f),cryptStone,root);
            slab.isStatic=false;CryptItem(slab,"cemetery_central_ledger",ItemKind.GraveSlab);slab.layer=LayerMask.NameToLayer("WorldSolid");encounter.slab=slab.transform;
            var inscription=slab.AddComponent<GraveInscription>();inscription.person="Jonathan Ward";inscription.born=1808;inscription.died=1889;
            slab.AddComponent<NavMeshModifier>().ignoreFromBuild=true;
            var obstacle=slab.AddComponent<NavMeshObstacle>();obstacle.shape=NavMeshObstacleShape.Box;obstacle.size=Vector3.one;obstacle.carving=true;obstacle.carvingMoveThreshold=.03f;
            Transform Marker(string name,Vector3 p){var t=new GameObject(name).transform;t.SetParent(root,false);t.localPosition=p;return t;}
            encounter.slabClosed=Marker("Ledger closed position",new Vector3(0,.17f,0));encounter.slabOpen=Marker("Ledger slid aside position",new Vector3(3.65f,.17f,0));
            // Cancel the slab's nonuniform scale before rotating the lettering onto its top face.
            var lettering=new GameObject("Ledger lettering scale compensation").transform;lettering.SetParent(slab.transform,false);lettering.localScale=new Vector3(1/3.3f,1/.28f,1/6.9f);lettering.localPosition=Vector3.up*.51f;
            var plaque=new GameObject("Ward family ledger inscription").transform;plaque.SetParent(lettering,false);plaque.localRotation=Quaternion.Euler(-90,180,0);
            GraveText(plaque,"WARD FAMILY VAULT\nJONATHAN WARD\n1808 — 1889\nAGED 81 YEARS\n\nERECTED 1849",Vector3.zero,2.5f,2.6f,4);
            for(int i=0;i<30;i++)
            {
                float floor=-(i+1)*.22f,z=-3.3f+(i+.5f)*.45f;
                var tread=CryptBox("Crypt descending tread "+i,new Vector3(0,floor-.11f,z),new Vector3(2.94f,.22f,.45f),cryptFloor,root);tread.GetComponent<Renderer>().enabled=false;
                masonry.Box(new Vector3(0,floor-.11f,z),new Vector3(2.94f,.22f,.45f));
                float wallTop=Mathf.Min(-.05f,floor+3.2f),bottom=floor-.32f;
                foreach(float x in new[]{-1.64f,1.64f})
                {
                    var side=CryptBox("Stair retaining masonry "+i,new Vector3(x,(wallTop+bottom)*.5f,z),new Vector3(.28f,wallTop-bottom,.45f),cryptStone,root);side.GetComponent<Renderer>().enabled=false;
                    masonry.Box(new Vector3(x,(wallTop+bottom)*.5f,z),new Vector3(.28f,wallTop-bottom,.43f));
                }
                if(i>=17)CryptBox("Stair opaque roof "+i,new Vector3(0,floor+3.25f,z),new Vector3(3.5f,.25f,.45f),cryptStone,root);
            }
            masonry.Box(new Vector3(0,-.5f,3.51f),new Vector3(3.3f,1,.14f));
            masonry.Object("World mapped crypt staircase stonework",root,cryptStone);
        }
        static void CryptRooms(Transform root)
        {
            var wallStone=CemeteryArt.CryptSurface("Ossuary chipped limestone","CryptStone",new Color(.53f,.53f,.51f),1.1f,.95f);
            var cells=new HashSet<Vector2Int>(CemeteryLayout.Cells);Vector2Int[] directions={Vector2Int.left,Vector2Int.right,Vector2Int.down,Vector2Int.up};
            foreach(var cell in CemeteryLayout.Cells)
            {
                Vector3 p=CemeteryLayout.Point(cell.x,cell.y)-CemeteryLayout.Centre;
                bool hall=cell.x>=2&&cell.x<=4&&cell.y>=6;
                float ceiling=hall?4.35f:3.65f;
                var floor=CryptBox("Crypt walkable paving "+cell,p+Vector3.down*.15f,new Vector3(4.2f,.3f,4.2f),cryptFloor,root);floor.GetComponent<Renderer>().enabled=false;
                var paving=new CemeteryArt.Geometry();paving.Box(p+Vector3.down*.15f,new Vector3(4.2f,.3f,4.2f));paving.Object("Crypt world mapped paving "+cell.x+" "+cell.y,root,cryptFloor);
                var roof=CryptBox("Crypt opaque ceiling "+cell,p+Vector3.up*(ceiling+.1f),new Vector3(4.2f,.2f,4.2f),wallStone,root);roof.GetComponent<Renderer>().enabled=false;
                var blocks=new CemeteryArt.Geometry();
                blocks.Box(p+Vector3.up*(ceiling+.1f),new Vector3(4.2f,.2f,4.2f));
                foreach(var d in directions)
                {
                    if(cells.Contains(cell+d)||cell==Vector2Int.zero&&d==Vector2Int.down)continue;
                    Vector3 wall=p+new Vector3(d.x*2.1f,ceiling*.5f,d.y*2.1f);
                    CryptBox("Crypt sealed boundary "+cell+" "+d,wall,new Vector3(d.x==0 ? 4.2f : .34f,ceiling,d.x==0 ? .34f : 4.2f),cryptMortar,root);
                    for(int row=0;row<5;row++)for(int col=0;col<4;col++)
                    {
                        float across=-1.575f+col*1.05f;Vector3 centre=p+new Vector3(d.x*1.93f,.32f+row*.65f,d.y*1.93f)+(d.x==0?Vector3.right:Vector3.forward)*across;
                        blocks.Box(centre,new Vector3(d.x==0 ? 1.025f : .14f,.625f,d.x==0 ? .14f : 1.025f));
                    }
                    if((cell.x+cell.y)%2==0)BoneWall(root,p+new Vector3(d.x*1.77f,0,d.y*1.77f),new Vector3(-d.x,0,-d.y),cell.x+" "+cell.y+" "+d.x+" "+d.y);
                }
                if(!hall)
                {
                    // Individual voussoirs produce a genuine curved stone vault.
                    for(int segment=0;segment<13;segment++)
                    {
                        float angle=(segment+.5f)*Mathf.PI/13;
                        Vector3 centre=p+new Vector3(Mathf.Cos(angle)*1.94f,2.72f+Mathf.Sin(angle)*.75f,0);
                        blocks.Box(centre,new Vector3(.32f,.26f,4.16f));
                    }
                }
                blocks.Object("Crypt dressed masonry "+cell.x+" "+cell.y,root,wallStone);
            }
            var dais=CemeteryLayout.BossPoint-CemeteryLayout.Centre;
            CryptBox("Warden burial dais",dais+new Vector3(0,.08f,2.8f),new Vector3(4.6f,.16f,2.6f),cryptMoss,root);
            foreach(float x in new[]{-4.5f,4.5f})
            {
                var pillars=new CemeteryArt.Geometry();for(int i=0;i<9;i++)pillars.Box(dais+new Vector3(x,.22f+i*.45f,1.9f),new Vector3(.73f,.425f,.73f));pillars.Object("Ossuary hall pier "+x,root,wallStone);
            }
            // Dry niches and loose burial bones reinforce the catacomb setting.
            var remains=new CemeteryArt.Geometry();
            foreach(var cell in new[]{new Vector2Int(-3,2),new Vector2Int(-3,5),new Vector2Int(2,2),new Vector2Int(0,4)})
            {
                var p=CemeteryLayout.Point(cell.x,cell.y)-CemeteryLayout.Centre+new Vector3(-1.55f,.10f,.5f);
                remains.Bone(p,p+new Vector3(.55f,.02f,.16f),.035f);remains.Bone(p+Vector3.forward*.3f,p+new Vector3(.45f,.02f,.45f),.026f);
            }
            remains.Object("Scattered ossuary remains",root,CemeteryArt.CryptSurface("Ancient porous bone","CryptBone",new Color(.24f,.26f,.29f),1,.85f));
        }
        static CryptSkeleton SkeletonActor(string name,bool boss,GameObject model,Transform parent,Vector3 point,CemeteryEncounter encounter)
        {
            var root=new GameObject(name,typeof(CryptSkeleton),typeof(CapsuleCollider));root.transform.SetParent(parent,false);root.transform.position=point;root.layer=LayerMask.NameToLayer("Monster");
            var enemy=root.GetComponent<CryptSkeleton>();enemy.encounter=encounter;enemy.boss=boss;
            var visual=(GameObject)PrefabUtility.InstantiatePrefab(model);visual.transform.SetParent(root.transform,false);visual.transform.localScale=Vector3.one*(boss?1.5f:1);
            enemy.visual=visual.transform;enemy.rig=visual.GetComponent<SkeletonPresentation>();
            var hit=root.GetComponent<CapsuleCollider>();hit.radius=boss ? .51f : .30f;hit.height=boss?2.8f:1.8f;hit.center=Vector3.up*hit.height*.5f;hit.isTrigger=true;enemy.hitCollider=hit;
            enemy.voice=root.AddComponent<AudioSource>();enemy.voice.playOnAwake=false;enemy.voice.spatialBlend=1;enemy.voice.minDistance=2;enemy.voice.maxDistance=22;enemy.voice.dopplerLevel=0;
            enemy.riseClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Crypt/crypt_rise.wav");enemy.breakClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Crypt/bone_break.wav");enemy.attackClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Crypt/"+(boss?"warden_sword":"bone_strike")+".wav");
            if(boss)
            {
                var charge=new GameObject("Warden mouth fire warning",typeof(Light));charge.transform.SetParent(enemy.rig.head,false);charge.transform.localPosition=new Vector3(0,-.035f,.23f);
                enemy.fireCharge=charge.GetComponent<Light>();enemy.fireCharge.type=LightType.Point;enemy.fireCharge.color=new Color(1,.16f,.015f);enemy.fireCharge.range=2.3f;enemy.fireCharge.enabled=false;
                enemy.fireCastClip=Clip("head_spit");
            }
            return enemy;
        }
        static void CryptKey(CemeteryEncounter encounter)
        {
            var neck=encounter.boss.rig.neck;
            var chain=new CemeteryArt.Geometry();var points=new List<Vector3>();var radii=new List<float>();
            for(int i=0;i<=48;i++){float a=i*Mathf.PI*2/48;points.Add(new Vector3(Mathf.Sin(a)*.13f,-.07f-.1f*Mathf.Max(0,Mathf.Cos(a)),Mathf.Cos(a)*.14f+.08f*Mathf.Max(0,Mathf.Cos(a))));radii.Add(.005f);}chain.Tube(points,radii,8);chain.Object("Warden iron neck chain",neck,cryptIron);
            var key=new GameObject("Second gate key on warden neck").transform;key.SetParent(neck,false);key.localPosition=new Vector3(0,-.20f,.235f);encounter.keyVisual=key;
            var mat=CemeteryArt.Surface("Ossuary key silver","LabSteel",new Color(.54f,.67f,.70f),3,.9f);mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",Color.black);EditorUtility.SetDirty(mat);
            var g=new CemeteryArt.Geometry();g.Arc(Vector3.zero,.026f,.031f,.005f);g.Box(new Vector3(0,-.08f,0),new Vector3(.014f,.11f,.01f));
            for(int i=0;i<3;i++)g.Box(new Vector3(.012f,-.115f+i*.017f,0),new Vector3(.027f,.008f,.012f));g.Object("Ossuary silver key",key,mat);
            var trigger=new GameObject("Take warden neck key",typeof(BoxCollider));trigger.transform.SetParent(key,false);var collider=trigger.GetComponent<BoxCollider>();collider.center=Vector3.down*.05f;collider.size=new Vector3(.45f,.45f,.35f);collider.isTrigger=true;collider.enabled=false;encounter.keyCollider=collider;
            CryptItem(trigger,"crypt_warden_key",ItemKind.CryptKey);
        }
        static void CryptCabinLock(GameSession game,CemeteryEncounter encounter)
        {
            var old=GameObject.Find("Cabin ossuary key lock");if(old)UnityEngine.Object.DestroyImmediate(old);
            var root=new GameObject("Cabin ossuary key lock").transform;root.position=ForestLayout.Cabin+new Vector3(2.77f,1.48f,-3.65f);
            CryptBox("Ossuary lock escutcheon",Vector3.zero,new Vector3(.35f,.46f,.08f),cryptIron,root,false);
            var turn=new GameObject("Ossuary lock cylinder").transform;turn.SetParent(root,false);turn.localPosition=Vector3.forward*.065f;encounter.lockTurn=turn;
            CryptBox("Second keyway",Vector3.zero,new Vector3(.016f,.085f,.012f),cryptStone,turn,false);
            var collider=root.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(.36f,.48f,.17f);CryptItem(root.gameObject,"cabin_crypt_lock",ItemKind.CryptLock);
            GraveText(root,"OSSUARY / II",new Vector3(0,.15f,.05f),.31f,.10f,1.25f);
        }
        static void CreateCemetery(GameSession game)
        {
            CemeteryMaterials();ClearCemeterySite();GroundOpening();
            if(game.wildlife)
            {
                game.wildlife.treeVisuals=game.wildlife.treeVisuals.Where(t=>t).ToArray();
                foreach(var crow in game.wildlife.crows)
                    if(CemeteryLayout.InCemetery(crow.transform.position,1))
                    {
                        var tree=game.wildlife.treeVisuals.OrderBy(t=>Vector3.Distance(t.position,crow.transform.position)).First();
                        crow.transform.position=tree.parent.position+new Vector3(.35f,2.3f,-.4f);
                    }
            }
            var root=new GameObject("Blackpine cemetery and underground ossuary",typeof(CemeteryEncounter)).transform;root.position=CemeteryLayout.Centre;
            var encounter=root.GetComponent<CemeteryEncounter>();game.cemetery=encounter;
            MakeGraves(root);MakeCemeteryFence(root);GraveEntrance(encounter,root);CryptRooms(root);
            var normal=CemeteryArt.Skeleton(false);var armoured=CemeteryArt.Skeleton(true);
            encounter.boss=SkeletonActor("Armoured ossuary warden",true,armoured,root,CemeteryLayout.BossPoint,encounter);
            var fireCore=Material("Warden incandescent fire",new Color(1,.42f,.035f));fireCore.EnableKeyword("_EMISSION");fireCore.SetColor("_EmissionColor",new Color(3,1,.08f));EditorUtility.SetDirty(fireCore);
            encounter.projectiles=new SpatFireball[6];for(int i=0;i<encounter.projectiles.Length;i++)encounter.projectiles[i]=CreateSpatFireball(root,"Warden fireball "+i,fireCore);
            encounter.skeletons=new CryptSkeleton[8];for(int i=0;i<8;i++)encounter.skeletons[i]=SkeletonActor("Buried skeleton "+i,false,normal,root,CemeteryLayout.Point(0,1),encounter);
            var points=new List<Transform>();
            foreach(var p in new[]{CemeteryLayout.Point(-2,1),CemeteryLayout.Point(0,2),CemeteryLayout.Point(2,2),CemeteryLayout.Point(-2,4),CemeteryLayout.Point(0,4),CemeteryLayout.Point(2,4),CemeteryLayout.Point(2,6),CemeteryLayout.Point(4,6),CemeteryLayout.Point(2,8),CemeteryLayout.Point(4,8)})
            {var marker=new GameObject("Skeleton floor emergence").transform;marker.SetParent(root,false);marker.position=p;points.Add(marker);}
            encounter.emergencePoints=points.ToArray();CryptKey(encounter);CryptCabinLock(game,encounter);GuardianTorches(encounter,root);ConfigurePlayerShadowLights(game);
            encounter.stoneVoice=root.gameObject.AddComponent<AudioSource>();encounter.stoneVoice.playOnAwake=false;encounter.stoneVoice.spatialBlend=1;encounter.stoneVoice.minDistance=2;encounter.stoneVoice.maxDistance=25;
            encounter.stoneClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Crypt/grave_stone.wav");encounter.moon=UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l=>l.type==LightType.Directional);
            // Supplies are placed off the critical route, making the side branches useful.
            foreach(var supply in new[]{new{p=CemeteryLayout.Point(-3,2),id="crypt_left_shells",kind=ItemKind.Shells},new{p=CemeteryLayout.Point(-3,5),id="crypt_deep_batteries",kind=ItemKind.Batteries}})
            {
                var go=CryptBox("Crypt supply cache",supply.p-CemeteryLayout.Centre+new Vector3(0,.36f,0),new Vector3(.65f,.42f,.42f),cryptIron,root);CryptItem(go,supply.id,supply.kind).remaining=2;
            }
            ShellSupply(root,CemeteryLayout.Point(-3,2),"crypt_guardian_shells");
            encounter.Restore();
        }
        [MenuItem("Last Light/Cemetery/Install cemetery and branching ossuary")]
        public static void InstallCemetery()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);EditorSceneManager.OpenScene(Root+"/Scenes/ForestGame.unity");
            font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root+"/Fonts/FieldSans.asset");var game=UnityEngine.Object.FindFirstObjectByType<GameSession>();
            var old=GameObject.Find("Blackpine cemetery and underground ossuary");if(old)UnityEngine.Object.DestroyImmediate(old);
            CreateCemetery(game);game.items=UnityEngine.Object.FindObjectsByType<WorldItem>(FindObjectsInactive.Include,FindObjectsSortMode.None).OrderBy(i=>i.persistentId).ToArray();
            game.hud.EnsureCemeteryMarker();
            Physics.SyncTransforms();var navigation=UnityEngine.Object.FindFirstObjectByType<NavMeshSurface>();var previous=navigation.navMeshData;navigation.BuildNavMesh();
            EditorUtility.CopySerialized(navigation.navMeshData,previous);navigation.RemoveData();navigation.navMeshData=previous;navigation.AddData();EditorUtility.SetDirty(previous);
            PlayerSettings.bundleVersion="0.16.1";EditorSceneManager.SaveScene(game.gameObject.scene);AssetDatabase.SaveAssets();ProjectValidator.ValidateAll();
            Debug.Log("CEMETERY INSTALLED: thirteen individually dated graves, sliding E ledger, thirty physical stair treads, branching dark ossuary, articulated emerging skeletons, armoured summoner and second cabin gate lock.");
        }
    }
}
