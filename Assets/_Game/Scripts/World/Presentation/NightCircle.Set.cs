using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Game.FoundryMesh;
using static UnityEngine.Mathf;

namespace Game
{
    public sealed partial class NightCircle
    {
        internal static readonly Vector3 Center=ForestLayout.Gate+Vector3.forward*188;
        readonly List<Object> owned=new List<Object>();
        readonly KeeperLanterns lanterns;
        readonly MeshRenderer[] lamps=new MeshRenderer[8];
        readonly Transform[] rings=new Transform[8],debris=new Transform[36];
        readonly Light[] bulbs=new Light[8];
        readonly BroodMother[] brood=new BroodMother[3];
        readonly Flare[] flares=new Flare[12];
        Transform stage,prop,pickup,grip,beacon,relayCircle;
        Light flash,breach;
        Material flame,lightPool;
        BroodMother mother;
        BroodShell shell;
        AudioSource voice,score,report,world;
        AudioClip growl,breakOut,relay,arrival;
        Vector3 gripRest;
        Quaternion gripRotation;
        public FirstPersonArm Hand {get;private set;}
        public Transform Prop=>prop;
        public NightCircle(GameSession game)
        {
            g=game;
            lanterns=new KeeperLanterns(owned);lanterns.Install(g,owned);
        }
        public void Dispose()
        {
            foreach(var asset in owned)if(asset)Object.Destroy(asset);
            if(stage)Object.Destroy(stage.gameObject);
            if(grip)Object.Destroy(grip.gameObject);
        }
        Light Point(Transform parent,Vector3 p,Color color,float range,float strength)
        {
            var bulb=Node("Reflected glow",parent,p).gameObject.AddComponent<Light>();
            bulb.color=color;bulb.range=range;bulb.intensity=strength;
            bulb.type=LightType.Point;bulb.shadows=LightShadows.None;
            bulb.renderMode=LightRenderMode.ForcePixel;
            return bulb;
        }
        void Build()
        {
            if(stage)return;
            stage=Node("North gate • the last watch",g.transform,Vector3.zero);
            stage.position=Center;
            var floor=GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name="Watch clearing";floor.transform.SetParent(stage,false);
            floor.transform.localPosition=V(0,-.5f,0);floor.transform.localScale=V(142,1,142);
            floor.layer=LayerMask.NameToLayer("WorldSolid");
            var soil=floor.GetComponent<MeshRenderer>();soil.sharedMaterial=g.Look.GroundMaterial;
            soil.shadowCastingMode=ShadowCastingMode.Off;
            // Reuse the pine atlas at the second level of detail. Only geometry
            // is copied. Forest colliders and encounter triggers stay behind.
            var pines=new List<LODGroup>();
            foreach(var lod in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                if(lod.name.StartsWith("blackpine_0",System.StringComparison.Ordinal)&&lod.lodCount>1)pines.Add(lod);
                if(pines.Count==6)break;
            }
            var random=new System.Random(1947);
            float Rand(float l,float h)=>Lerp(l,h,(float)random.NextDouble());
            for(int n=0;n<108&&pines.Count>0;n++)
            {
                var tree=pines[n%pines.Count];var steps=tree.GetLODs();
                var tier=steps[Min(n<36?1:2,steps.Length-1)];
                var root=Node("Fir silhouette",stage,Rad(2.4f*n)*(Expansion+Rand(19+n*.114f,23+n*.34f)));
                root.localRotation=Quaternion.Euler(0,Rand(0,360),0);
                root.localScale=tree.transform.lossyScale*Rand(.82f,1.57f);
                foreach(var original in tier.renderers)
                {
                    if(!original||!original.TryGetComponent<MeshFilter>(out var mf))continue;
                    var r=Place(mf.sharedMesh,original.sharedMaterial,root,tree.transform.InverseTransformPoint(original.transform.position),false);
                    r.sharedMaterials=original.sharedMaterials;
                    r.transform.localRotation=Quaternion.Inverse(tree.transform.rotation)*original.transform.rotation;
                    var size=tree.transform.lossyScale;var global=original.transform.lossyScale;
                    r.transform.localScale=V(global.x/size.x,global.y/size.y,global.z/size.z);
                }
            }
            var rocks=new List<LODGroup>();
            foreach(var candidate in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
            {
                if(candidate.name.StartsWith("moss_rock",System.StringComparison.Ordinal)&&candidate.lodCount>1)rocks.Add(candidate);
                if(rocks.Count>=4)break;
            }
            for(int i=0;i<42&&rocks.Count>0;i++)
            {
                var rock=rocks[i%rocks.Count];
                var root=Node("Glacial boulder",stage,Rad(i*2*PI/42)*(Expansion+Rand(16.7f,18.33f)));
                root.localRotation=Quaternion.Euler(0,Rand(0,360),0);
                var tier=rock.GetLODs()[1].renderers;
                if(tier.Length==0||!tier[0])continue;
                float extent=Max(.1f,tier[0].bounds.extents.magnitude);
                root.localScale=rock.transform.lossyScale*(Rand(1.5f,3.12f)/extent);
                foreach(var part in tier)
                {
                    if(!part||!part.TryGetComponent<MeshFilter>(out var mesh))continue;
                    var copy=Place(mesh.sharedMesh,part.sharedMaterial,root,rock.transform.InverseTransformPoint(part.transform.position),false);
                    copy.sharedMaterials=part.sharedMaterials;
                    copy.transform.localRotation=Quaternion.Inverse(rock.transform.rotation)*part.transform.rotation;
                    var scale=rock.transform.lossyScale;var global=part.transform.lossyScale;
                    copy.transform.localScale=V(global.x/scale.x,global.y/scale.y,global.z/scale.z);
                }
            }
            var b=new FoundryMesh();
            var stone=C(.035f,.046f,.046f);var bark=C(.083f,.054f,.03f);var brass=C(.34f,.155f,.046f);
            // Timber palisade, root buttresses and small stones mark the play boundary.
            for(int n=0;n<148;n++)
            {
                float angle=(n+.5f)*PI*2/148;var p=Rad(angle)*(Expansion+Rand(16.75f,17.75f));
                float h=Rand(.84f,2.23f);var end=p+V(Rand(-.47f,.47f),h,Rand(-.45f,.45f));
                b.Bend(p-Vector3.up*.3f,Vector3.Lerp(p,end,.62f),end,.32f,.206f,.051f,bark,stone,5,7,.1f);
                b.Oval(p,V(Rand(.43f,1.36f),Rand(.31f,1.121f),Rand(.57f,1.01f)),stone,9,angle*50,n*4,.11f);
                var inner=Rad(angle)*(Expansion+Rand(14.94f,16.81f));
                b.Oval(inner,V(.68f,.24f,.53f),stone,8,7,n*2,.071f);
                for(int j=0;j<4;j++)
                {
                    var r=Rad(angle+.008f*j)*(Expansion+Rand(14.8f,16.1f));
                    b.Bend(r,r+V(0,.27f,.05f),r+V(.16f,Rand(.32f,.91f),.071f),.05f,.04f,.001f,C(.039f,.069f,.036f),bark,3,4);
                }
            }
            Place(b.Finish("Split timber • scree and sedge",owned),lanterns.Metal,stage,Vector3.zero,false);
            var cable=C(.032f,.046f,.053f);
            for(int n=0;n<8;n++)
            {
                var p=Station(n)-Center;
                var next=Station((n+1)%8)-Center;
                b.Bend(p+V(0,.048f,0),.41f*(p+next),next+V(0,.048f,0),.043f,.036f,.043f,cable,cable,23,7);
                b.Lathe(p,brass,32,0,.412f,.073f,.392f,.091f,.331f,.135f,.324f,.14f,0);
            }
            Place(b.Finish("Submerged feeder cables",owned),lanterns.Metal,stage,Vector3.zero,false);
            b.Lathe(Vector3.zero,C(1,.375f,.051f,1),76,.021f,4.095f,.023f,4.129f,.014f,4.158f);
            for(int i=0;i<48;i++)
            {
                Vector3 d=Rad(i*2*PI/48);
                b.Rod(d*3.98f+V(0,.027f,0),d*4.085f+V(0,.027f,0),.011f,C(1,.56f,.15f,1),5);
            }
            var ring=b.Finish("Five seconds of sanctuary",owned);
            lightPool=FinishMaterial("Refuge boundary",owned,1,1.63f);
            for(int i=0;i<8;i++)
            {
                var p=Station(i)-Center;
                var post=Place(lanterns.Pillar,lanterns.Metal,stage,p,false);
                post.transform.localScale=V(1.39f,1.32f,1.39f);
                lamps[i]=Place(lanterns.Cage,lanterns.Ready,stage,p+V(0,2.92f,0),false);
                lamps[i].transform.localScale=Vector3.one*1.57f;
                rings[i]=Place(ring,lightPool,stage,p,false).transform;
                bulbs[i]=Point(stage,p+V(0,2.57f,0),new Color(1,.57f,.19f),9.5f,28);
            }
            BuildRouteMarkers(b);
            shell=new BroodShell(owned);mother=new BroodMother(stage,shell,false);
            var youngShell=new BroodShell(owned,true);
            for(int i=0;i<brood.Length;i++)brood[i]=new BroodMother(stage,youngShell,true);
            flame=FinishMaterial("Pyre core",owned,2,4);
            b.Oval(Vector3.zero,V(.29f,.28f,.39f),C(1,.254f,.012f,1),14,0,0,.125f);
            for(int i=0;i<14;i++)
            {
                var p=Rad(2.4f*i)*.16f;p=V(p.x,p.z,0);
                b.Bend(p,2*p-Vector3.forward*.52f,1.4f*p-Vector3.forward*Rand(.68f,1.7f),.126f,.088f,.001f,C(1,.62f,.08f,.77f),C(.67f,.018f,.002f,.18f),5,6);
            }
            var plume=b.Finish("Burning pitch",owned);
            for(int i=0;i<flares.Length;i++)
                flares[i]=new Flare{body=Place(plume,flame,stage,Vector3.zero,false).transform};
            b.Oval(Vector3.zero,V(.136f,.195f,.097f),stone,8,12,7,.16f);
            var earth=b.Finish("Dislodged soil",owned);
            for(int i=0;i<debris.Length;i++)debris[i]=Place(earth,lanterns.Metal,stage,Vector3.zero,false).transform;
            breach=Point(stage,V(0,.55f,-1.21f),new Color(1,.19f,.041f),11,0);
            Point(stage,V(0,6,-6),new Color(.41f,.63f,1),21,26);
            MakePickup();
            AudioSource Source(string label)
            {
                var s=Node(label,stage,Vector3.zero).gameObject.AddComponent<AudioSource>();s.playOnAwake=false;return s;
            }
            voice=Source("Buried voices");world=Source("Switch and soil");score=Source("Last watch");report=Source("Report");
            report.pitch=1.48f;
            AudioClip Clip(string key)=>Resources.Load<AudioClip>("Blackpine/"+key);
            growl=Clip("snarl");breakOut=Clip("rupture");relay=Clip("latch");arrival=Clip("gate");
            score.clip=Clip("homeward");score.loop=true;score.volume=.225f;
            BuildStorm();
        }
        void BuildRouteMarkers(FoundryMesh mesh)
        {
            // The teal symbols give direction only. The ward stays gold.
            var cold=C(.048f,.71f,1,1);
            var glow=FinishMaterial("Relay signal",owned,-1,1.12f);
            mesh.Lathe(Vector3.zero,cold,80,.02f,RelayRadius,.063f,RelayRadius,.063f,RelayRadius-.062f,.02f,RelayRadius-.062f);
            for(int i=0;i<32;i++)
            {
                var d=Rad(i*PI/16);
                mesh.Rod(d*(RelayRadius-.13f)+Vector3.up*.04f,
                    d*(RelayRadius-(i%4==0?.69f:.28f))+Vector3.up*.04f,.024f,cold,5);
            }
            relayCircle=Place(mesh.Finish("Cross the centre",owned),glow,stage,Vector3.zero,false).transform;
            relayCircle.gameObject.SetActive(false);
            for(int i=0;i<2;i++)
            {
                float h=.38f*i;
                var tip=V(0,h,0);
                for(int side=-1;side<=1;side+=2)
                    mesh.Rod(tip,V(.46f*side,h+.35f,0),.051f,cold,6);
            }
            beacon=Place(mesh.Finish("Current route",owned),glow,stage,Vector3.zero,false).transform;
            beacon.gameObject.SetActive(false);
        }
        void GuideRoute()
        {
            bool visible=Guiding&&!CanLight;
            if(beacon.gameObject.activeSelf!=visible)beacon.gameObject.SetActive(visible);
            if(relayCircle.gameObject.activeSelf!=(visible&&NeedsCenter))relayCircle.gameObject.SetActive(visible&&NeedsCenter);
            if(!visible)return;
            beacon.position=Waypoint+Vector3.up*((NeedsCenter?2.14f:3.81f)+Sin(timer*4.6f)*.11f);
            beacon.rotation=g.player.transform.rotation;
            if(NeedsCenter)relayCircle.localRotation=Quaternion.Euler(0,timer*14,0);
        }
        // A fixed view for the optional Windows render benchmark. Never enters
        // gameplay, runs AI, or touches the player's saves.
        internal void PrepareRenderCheck()
        {
            Build();
            g.player.Teleport(Center+V(0,.02f,-10.56f-Expansion),0);
            g.flashlightVisual.enabled=false;
            g.player.hand.gameObject.SetActive(true);
            g.player.handLight.gameObject.SetActive(false);
            g.presence.flashlightGrip.gameObject.SetActive(false);
            g.axe.heldModel.gameObject.SetActive(false);
            g.shotgun.heldModel.gameObject.SetActive(false);
            pickup.gameObject.SetActive(false);grip.gameObject.SetActive(true);prop.gameObject.SetActive(true);
            foreach(var d in debris)d.gameObject.SetActive(false);
            foreach(var f in flares)f.body.gameObject.SetActive(false);
            ClearThreats(true);
            Last=0;Remaining=5;SetLamps();
            mother.Spawn(Center);
            for(int i=0;i<guards.Length;i++)
            {
                var s=guards[i];
                s.Root.SetPositionAndRotation(Center+V(i==0?-3.2f:3.2f,0,-4.6f),Quaternion.Euler(0,i==0?150:210,0));
                s.rig.gameObject.SetActive(true);
            }
            for(int i=0;i<brood.Length;i++)brood[i].Spawn(Center+V((i-1)*4,0,i==1?-4.2f:-3.5f));
        }
        internal void PoseRenderCheck(float time)
        {
            const float step=1f/30;
            g.player.view.transform.localRotation=Quaternion.Euler(-4,7*Sin(time),0);
            timer=time;Hold(1);Hand.Pose();
            mother.Pose(step,time,1,1,0,0,.34f+.31f*Sin(time*4),Vector3.zero);
            foreach(var s in guards)s.rig.Pose(time,time,0,0,0,0,0);
            foreach(var b in brood)b.Pose(step,time,0,1,0,0,0,Vector3.zero);
        }
        void MakePickup()
        {
            // A single non-interactive prop mesh for the cinematic and hand view.
            var b=new FoundryMesh();var ink=C(.023f,.031f,.04f);var blue=C(.075f,.093f,.101f);
            var edge=C(.155f,.16f,.15f);
            void Block(Vector3 p,Vector3 d,Color c,float angle=0)
            {
                var q=Quaternion.Euler(angle,0,0);
                b.Bevel(p,d,c,q);
            }
            Block(V(0,.031f,.017f),V(.057f,.072f,.274f),blue);
            Block(V(0,-.029f,-.083f),V(.049f,.123f,.055f),ink,14);
            Block(V(0,-.055f,.092f),V(.055f,.169f,.091f),blue,-9);
            Block(V(0,-.113f,.107f),V(.057f,.061f,.094f),ink,-14);
            Block(V(0,.007f,-.243f),V(.064f,.097f,.264f),ink,5);
            Block(V(0,-.011f,-.381f),V(.071f,.132f,.024f),blue);
            b.Rod(V(0,.042f,-.125f),V(0,.042f,.56f),.023f,ink,16);
            b.Bend(V(0,.043f,.14f),V(0,.043f,.273f),V(0,.043f,.407f),.047f,.036f,.03f,ink,blue,36,14,.057f);
            Block(V(0,.134f,.003f),V(.031f,.013f,.215f),blue);
            Block(V(0,.096f,-.082f),V(.031f,.079f,.026f),ink);
            Block(V(0,.103f,.092f),V(.036f,.067f,.018f),blue,-21);
            Block(V(0,.076f,.415f),V(.018f,.083f,.025f),blue);
            for(int s=-1;s<=1;s+=2)
            {
                Block(V(s*.034f,.041f,.03f),V(.009f,.028f,.138f),ink);
                for(int j=0;j<4;j++)b.Oval(V(s*.034f,.013f,j*.056f-.09f),Vector3.one*.006f,edge,8);
            }
            // Worn edges, a faded green inventory stripe and recessed inlays.
            for(int s=-1;s<=1;s+=2)
            {
                for(int i=0;i<5;i++)Block(V(.034f*s,.012f,-.316f+i*.023f),V(.006f,.065f,.008f),blue,6);
                for(int i=0;i<3;i++)Block(V(.028f*s,-.081f,.068f+i*.026f),V(.006f,.091f,.008f),ink,-10);
                Block(V(.031f*s,.042f,-.081f),V(.007f,.044f,.045f),C(.149f,.166f,.111f));
                Block(V(.035f*s,.042f,-.081f),V(.003f,.006f,.028f),edge);
                Block(V(.023f*s,.133f,-.004f),V(.006f,.004f,.201f),edge);
            }
            Block(V(0,.019f,-.164f),V(.069f,.096f,.027f),C(.088f,.104f,.059f),5);
            var mesh=b.Finish("M16 • ranger pickup",owned);
            var material=Resources.Load<Material>("Blackpine/WatchFinish");
            grip=Node("Last watch grip",g.player.hand,Vector3.zero);
            var model=g.shotgun.heldModel;
            gripRest=model.localPosition+V(-.037f,-.059f,.033f);gripRotation=model.localRotation;
            var original=model.GetComponentInChildren<FirstPersonArm>(true);
            Hand=Object.Instantiate(original,grip,false);
            Hand.transform.localScale=Vector3.Scale(original.transform.localScale,model.localScale);
            Hand.transform.localPosition=Vector3.Scale(original.transform.localPosition,model.localScale);
            Hand.gameObject.SetActive(true);
            prop=Place(mesh,material,grip,V(0,.029f,.084f),true).transform;
            flash=Point(grip,V(0,.093f,.669f),new Color(1,.56f,.23f),5,0);
            grip.gameObject.SetActive(false);
            pickup=Place(mesh,material,stage,V(0,.72f,-12.95f-Expansion)).transform;
            pickup.localRotation=Quaternion.Euler(0,-51,88);
            Block(Vector3.up*.323f,V(1.55f,.64f,.69f),C(.072f,.089f,.077f));
            for(int i=-1;i<2;i++)
                Block(V(i*.615f,.331f,0),V(.061f,.667f,.702f),ink);
            Block(V(0,.612f,0),V(1.606f,.102f,.733f),blue);
            Place(b.Finish("Ranger cache",owned),material,stage,V(0,0,-12.95f-Expansion));
            Point(stage,V(-.81f,1.9f,-12.27f-Expansion),new Color(.95f,.53f,.174f),4,3);
        }
    }
}
