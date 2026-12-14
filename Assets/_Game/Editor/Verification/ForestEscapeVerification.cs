using System;
using System.Collections;
using System.IO;
using System.Linq;
using Object=UnityEngine.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    public static partial class ForestEscapeVerification
    {
        static IEnumerator routine;static int frame=-1;static double deadline;
        static void Require(bool value,string message){if(!value)throw new Exception("ForestEscape: "+message);}
        public static void Run()
        {
            Directory.CreateDirectory(Output);
            SessionState.SetBool("LastLight.ForestEscapeVerify",true);SessionState.SetString("LastLight.ForestEscapeSave",Path.Combine(Path.GetTempPath(),"ForestEscape-"+Guid.NewGuid().ToString("N")));
            EditorSceneManager.OpenScene(ProjectSetup.Root+"/Scenes/ForestGame.unity");Attach();EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod]static void Resume(){if(SessionState.GetBool("LastLight.ForestEscapeVerify",false))Attach();}
        static void Attach(){GameSession.VerificationSaveDirectory=SessionState.GetString("LastLight.ForestEscapeSave",null);deadline=EditorApplication.timeSinceStartup+240;frame=-1;routine=null;EditorApplication.update-=Step;EditorApplication.update+=Step;}
        static void Step()
        {
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"timed out");if(frame==Time.frameCount)return;frame=Time.frameCount;
                if(routine==null){var game=UnityEngine.Object.FindFirstObjectByType<GameSession>();if(!game||game.State==null)return;game.enabled=false;ShaderUtil.allowAsyncCompilation=false;routine=SessionState.GetBool(MotionSession,false)?VerifyMotion(game):Verify(game);}
                if(!routine.MoveNext())Finish(0);
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void Finish(int exit){SessionState.SetBool(MotionSession,false);EditorApplication.update-=Step;SessionState.SetBool("LastLight.ForestEscapeVerify",false);GameSession.VerificationSaveDirectory=null;if(Application.isBatchMode)EditorApplication.Exit(exit);else EditorApplication.isPlaying=false;}

        const string Output="Logs/ForestEscape";
        static GameSession g;
        static void Capture(string name)
        {
            g.hud.Refresh();
            var camera=g.player.view;
            var canvas=g.intro.Active?g.intro.overlay.GetComponent<Canvas>():g.hud.GetComponent<Canvas>();
            var rt=new RenderTexture(1440,810,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);rt.Create();camera.targetTexture=rt;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.065f;Canvas.ForceUpdateCanvases();

            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt});
            var previous=RenderTexture.active;RenderTexture.active=rt;var texture=new Texture2D(1440,810,TextureFormat.RGB24,false);
            texture.ReadPixels(new Rect(0,0,1440,810),0,0);texture.Apply();
            File.WriteAllBytes(Path.Combine(Output,name+".png"),texture.EncodeToPNG());
            RenderTexture.active=previous;camera.targetTexture=null;canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(texture);
            Debug.Log("CAPTURE "+name);
        }
        // Drive the actual UI buttons and isolate all save writes from normal play.
        static IEnumerator Verify(GameSession game)
        {
            g=game;
            yield return null;
            g.hud.Refresh();yield return null;Capture("00-title");
            g.OpenSettings();g.hud.Refresh();
            g.hud.buttons[11].onClick.Invoke();g.hud.Refresh();
            Require(g.Display.Performance,"enable performance graphics");yield return null;
            Capture("26-settings");g.hud.buttons[11].onClick.Invoke();g.hud.Refresh();
            Require(!g.Display.Performance,"restore full graphics");g.LeaveSettings();
            g.StartNew();
            g.intro.Simulate(4.95f,0,false);
            yield return null;Capture("20-road");
            g.intro.Simulate(.05f,0,false,new Vector2(0,-25/(g.player.sensitivity*g.intro.config.headLookMultiplier)));
            g.player.view.fieldOfView=55;
            yield return null;Capture("01-steering");
            g.intro.Simulate(2,1,false);yield return null;Capture("02-steering");
            foreach(float steer in new[]{-1f,0,1f})
            {
                var hands=g.intro.vehicle.hands;hands.Pose(steer,45);
                foreach(var a in hands.driver.arms)
                {
                    Transform Find(string n)=>a.wrist.GetComponentsInChildren<Transform>().First(t=>t.name==n+a.wrist.name.Substring(5));
                    Vector3 Local(Transform t)=>hands.wheel.InverseTransformPoint(t.position);
                    Vector3 row=(Local(Find("finger5-1"))-Local(Find("finger2-1"))).normalized;
                    var origin=Enumerable.Range(2,4).Select(i=>Local(Find("finger"+i+"-1"))).Aggregate(Vector3.zero,(v,b)=>v+b)/4;
                    var radial=new Vector3(Mathf.Sign(a.grip.localPosition.x)*.211f,.102f,0).normalized;
                    var f=Vector3.ProjectOnPlane(origin-Local(a.wrist),row).normalized;
                    float curl=Enumerable.Range(2,4).Min(i=>Local(Find("finger"+i+"-3")).z-origin.z);
                    Debug.Log($"STEER {steer} reach {Vector3.Distance(a.wrist.position,a.grip.TransformPoint(a.wristOffset))} forward {Vector3.Dot(f,radial)} origin {origin:F4} thumb {Vector3.Dot(Local(Find("finger1-2"))-a.grip.localPosition,radial)} curl {curl}");
                }
            }
            g.intro.Cancel();g.intro.enabled=false;g.StartNew();
            g.hud.gameObject.SetActive(false);g.Inventory.Restore(2,false,true);g.Inventory.AcquireShotgun();g.SelectWeapon(HeldWeapon.Axe);
            g.RefreshFlashlightVisual();g.player.Teleport(ForestLayout.Cabin+Vector3.forward*9,0);
            g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,false,.02f);
            g.player.view.transform.localRotation=Quaternion.Euler(13,0,0);
            g.Look.Tick(.25f,g);g.Sound.Tick(.25f,g);
            foreach(var t in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(t.name=="Branchial fans"||t.name=="Split cheeks"||t.name=="Palate and facial folds"||t.name=="Carved sockets"||t.name=="Crown thorns"||t.name=="Burial ridges")Debug.Log(t.name+" "+t.sharedMesh.vertexCount);
            foreach(var arm in g.player.hand.GetComponentsInChildren<FirstPersonArm>(true))
            {
                arm.Pose();
                Debug.Log($"WRIST {arm.name} bend {Vector3.Angle(arm.wrist.position-arm.lower.position,arm.transform.TransformDirection(arm.handForward))} reach {Vector3.Distance(arm.wrist.position,arm.transform.TransformPoint(arm.wristOffset))} local {arm.wristOffset:F4} axis {arm.handForward:F3}");
            }
            yield return null;Capture("03-axe");
            var here=g.player.transform.position;
            void Aim(Vector3 from,float yaw,float pitch)
            {
                g.player.Teleport(from,yaw);
                g.player.view.transform.localRotation=Quaternion.Euler(pitch,0,0);
                Physics.SyncTransforms();g.atmosphere.Simulate(.04f,g);g.Look.Tick(.04f,g);
            }
            Aim(ForestLayout.Cabin+new Vector3(-2.5f,0,6.74f),171,-16);
            yield return null;Capture("Watch-porch");
            Aim(ForestLayout.Lantern-Vector3.forward*2.05f,0,-9);
            yield return null;Capture("Watch-post");
            Aim(here,0,-4);yield return null;Capture("21-north");
            Aim(here,-16,-21);yield return null;Capture("22-moon");
            Aim(ForestLayout.Cabin+new Vector3(4,0,13),199,3);yield return null;Capture("23-cabin");
            Aim(new Vector3(-47,0,-60),58,4);yield return null;Capture("24-trail");
            Aim(CemeteryLayout.Centre+Vector3.back*19,0,0);yield return null;Capture("25-graveyard");
            Require(g.presence.bodyMorph.sharedMaterial.shader.name=="Last Light/Player cast silhouette","arm retargeting disabled");
            Require(g.presence.bodyRenderers.Length>1,"no carried shadow meshes");
            Debug.Log("PLAYER CASTERS "+string.Join(", ",g.presence.bodyRenderers.Select(r=>r.transform.parent.name)));
            var sun=RenderSettings.sun;
            float shadowYaw=Quaternion.LookRotation(Vector3.ProjectOnPlane(sun.transform.forward,Vector3.up)).eulerAngles.y;
            Aim(here,shadowYaw,27);g.presence.UpdateShadow();
            g.flashlightVisual.enabled=false;
            yield return null;Capture("27-shadow");
            // Isolate the silhouette on a plain receiver above the forest.
            // Keep the first-person rig in place and change only the view matrix.
            var platform=GameObject.CreatePrimitive(PrimitiveType.Cube);
            var floor=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            platform.GetComponent<Renderer>().sharedMaterial=floor;
            var stageOrigin=here+Vector3.up*65;
            platform.transform.position=stageOrigin-Vector3.up*.06f;
            platform.transform.localScale=new Vector3(18,.1f,18);
            var originalSun=sun.transform.rotation;
            float brightness=sun.intensity;
            sun.transform.rotation=Quaternion.Euler(36,shadowYaw,0);
            sun.intensity=2.2f;
            g.player.Teleport(stageOrigin,shadowYaw+24);
            var along=Vector3.ProjectOnPlane(sun.transform.forward,Vector3.up).normalized;
            var center=stageOrigin+along*1.34f;
            var observer=center+Vector3.up*2.25f;
            var aim=Quaternion.LookRotation(Vector3.down,Vector3.Cross(along,Vector3.up));
            g.player.view.worldToCameraMatrix=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(observer,aim,Vector3.one).inverse;
            g.presence.UpdateShadow();
            var visibleParts=g.player.hand.GetComponentsInChildren<Renderer>(true)
                .Where(r=>r.enabled&&!g.presence.bodyRenderers.Contains(r)).ToArray();
            foreach(var part in visibleParts)part.enabled=false;
            float fov=g.player.view.fieldOfView;
            yield return null;Capture("28-overhead");
            g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,true,.02f);
            g.presence.Simulate(.02f,g.player);
            g.player.view.fieldOfView=fov;
            g.presence.UpdateShadow();
            yield return null;Capture("29-crouch");
            g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,false,.02f);
            g.presence.ResetPresence();
            foreach(var part in visibleParts)part.enabled=true;
            g.player.view.ResetWorldToCameraMatrix();
            sun.transform.rotation=originalSun;sun.intensity=brightness;
            Object.Destroy(platform);Object.Destroy(floor);
            g.RefreshFlashlightVisual();
            Aim(here,0,13);yield return null;
            g.axe.BeginSwing(g);g.axe.Simulate(.17f,g);
            yield return null;Capture("06-windup");g.axe.Simulate(.68f,g);
            g.SelectWeapon(HeldWeapon.Shotgun);
            yield return null;Capture("04-shotgun");
            g.player.view.transform.localRotation=Quaternion.Euler(55,0,0);
            yield return null;Capture("05-down");
            g.shotgun.Fire(g);g.shotgun.Simulate(.03f,g);
            yield return null;Capture("15-recoil");g.shotgun.Simulate(1,g);g.shotgun.BeginReload(g);g.shotgun.Simulate(.82f,g);
            yield return null;Capture("16-reload");g.shotgun.Simulate(1,g);
            g.hud.gameObject.SetActive(true);
            g.hud.Refresh();yield return null;Capture("17-hud");
            g.hud.gameObject.SetActive(false);
            g.player.hand.gameObject.SetActive(false);
            var pos=g.player.transform.position;
            var eye=g.player.view.transform;
            eye.localPosition=Vector3.up*1.47f;
            g.monster.BeginEncounter(pos+Vector3.forward*4,pos);g.monster.transform.rotation=Quaternion.Euler(0,175,0);g.player.view.fieldOfView=52;g.creature.Simulate(.4f,g.monster);
            eye.LookAt(g.monster.transform.position+Vector3.up*1.28f);yield return null;Capture("09-walker");g.monster.Disappear();
            var wolf=g.wolves[0];wolf.transform.SetPositionAndRotation(pos+Vector3.forward*2.15f,Quaternion.Euler(0,205,0));
            wolf.blood.Refresh();eye.LookAt(wolf.transform.position+Vector3.up*.68f);yield return null;Capture("10-wolf");wolf.gameObject.SetActive(false);
            var h=g.norton.enemies[0];h.gameObject.SetActive(true);h.ResetMonster(pos+Vector3.forward*2.4f,Quaternion.Euler(0,175,0));
            eye.LookAt(h.AimPoint);yield return null;Capture("11-cinder");h.Retire();
            var beast=g.researchSpecimen.monster;
            g.researchSpecimen.Restore(new ResearchSave{phase=4,health=4,x=pos.x,y=pos.y,z=pos.z+3.5f,yaw=160});
            beast.Pose(3,.48f,0);eye.LookAt(beast.AimPoint+Vector3.up*.33f);yield return null;Capture("12-r09");
            var crypt=g.cemetery;
            var p=CemeteryLayout.Point(0,2);
            g.player.Teleport(p+Vector3.back*2.6f,0);eye.localPosition=Vector3.up*1.58f;
            crypt.RefreshEnvironment(g);g.RefreshFlashlightVisual();g.Look.Tick(.5f,g);
            var s=crypt.skeletons[0];s.Restore(new SkeletonSave{phase=2,health=2,x=p.x,y=p.y,z=p.z,yaw=180});s.rig.Pose(1,.25f,2,0,0,0,0);
            eye.LookAt(s.AimPoint);yield return null;Capture("13-skull");
            var boss=crypt.boss;boss.transform.rotation=Quaternion.Euler(0,180,0);
            g.player.Teleport(CemeteryLayout.BossPoint+new Vector3(1,0,-3.6f),0);
            eye.LookAt(boss.AimPoint);yield return null;Capture("14-boss");
            g.cemetery.RestoreEnvironment(g);g.hud.gameObject.SetActive(true);g.player.hand.gameObject.SetActive(true);wolf.gameObject.SetActive(true);
            foreach(var step in VerifyRoutes())yield return step;
        }
        static IEnumerable VerifyRoutes()
        {
            WorldItem Item(ItemKind kind)=>g.items.First(x=>x.kind==kind);
            g.StartNew();g.hud.Refresh();
            g.player.Teleport(ForestLayout.Cabin+Vector3.forward*12,0);
            g.Inventory.HasAxe=true;g.SelectWeapon(HeldWeapon.Axe);
            for(int i=0;i<6;i++)g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,false,.035f);
            var wolf=g.wolves[0];wolf.transform.SetPositionAndRotation(g.player.transform.position+Vector3.forward*1.33f,Quaternion.Euler(0,180,0));
            Physics.SyncTransforms();
            for(int i=0;i<113&&!wolf.Preparing;i++)wolf.Simulate(.05f,g);
            Require(wolf.Preparing,"wolf windup");
            wolf.Simulate(.43f,g);g.Combat.Scan(g);Require(g.Combat.Incoming,"melee tell");
            var p=g.player.transform.position;
            Require(g.player.BeginDodge(Vector2.right)&&!g.player.BeginDodge(Vector2.right),"grounded dodge and cooldown");
            g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,false,.08f);
            Physics.SyncTransforms();wolf.Simulate(.14f,g);
            Require(g.Combat.CounterReady&&!g.Condition.Wounded&&Vector3.Distance(g.player.transform.position,p)>.5f,"perfect dodge and displacement");
            g.player.view.transform.LookAt(wolf.transform.position+Vector3.up*.7f);
            g.axe.BeginSwing(g);g.axe.Simulate(.29f,g);
            Require(!wolf.Alive&&!g.Combat.CounterReady&&g.Combat.Finisher,"one counter defeated wolf");
            g.Combat.Scan(g);g.RefreshFlashlightVisual();g.Look.Tick(.02f,g);g.hud.Refresh();yield return null;Capture("18-counter");
            Item(ItemKind.Fuse).Use(g);g.Continue();
            Require(g.Inventory.HasFuse&&!wolf.Alive,"checkpoint recovered fuse and defeated wolf");
            Item(ItemKind.GraveSlab).Use(g);g.hud.Refresh();
            Require(!g.cemetery.OpenGrave(g),"grave triggers once");
            Require(g.cemetery.Activated&&g.State.Running,"grave opens staircase directly");
            g.cemetery.Simulate(3,g);g.cemetery.WakeBoss();
            for(int i=0;i<8;i++)g.cemetery.boss.Hit(false);
            g.cemetery.Simulate(1.25f,g);Item(ItemKind.CryptKey).Use(g);
            Require(g.Inventory.HasCryptKey&&!g.GateOpen,"warden and first key");
            Item(ItemKind.ResearchRelease).Use(g);g.hud.Refresh();
            Require(g.State.Running&&!g.researchSpecimen.Release(g),"release keeps play active and cannot restart");
            Require(g.researchSpecimen.Phase==ResearchPhase.Draining,"tank release");
            g.researchSpecimen.Simulate(10.3f,g);
            for(int i=0;i<4;i++)g.researchSpecimen.monster.Hit();
            g.researchSpecimen.Simulate(5,g);Item(ItemKind.ResearchCarcass).Use(g);
            Require(g.Inventory.HasGateKey&&!g.GateOpen,"specimen and second key");
            Item(ItemKind.PowerPanel).Use(g);Require(g.TryUnlockCryptLock()&&!g.GateOpen&&g.TryUnlockGate()&&g.GateOpen,"power and two independent locks");
            g.Continue();Require(g.GateOpen&&g.cemetery.BossDead&&g.researchSpecimen.KeyTaken,"two-key save reload");
            var charger=g.items.First(x=>x.persistentId=="trail_charger");
            ResearchEncounterVerification.Place(g,ForestLayout.Lantern+Vector3.back*1.45f,charger.GetComponent<Collider>().bounds.center);
            g.Flashlight.Restore(20,true);Physics.SyncTransforms();g.Sound.Tick(.1f,g);
            ResearchEncounterVerification.PressE(g);
            Require(g.encounters.LanternUsed&&!g.encounters.ReleaseLantern(g)&&g.Flashlight.Charge==100,"optional lantern once");
            g.Pause();g.encounters.Simulate(3,g);Require(g.encounters.Reprieve==19,"reprieve paused");g.Resume();
            g.encounters.Simulate(1,g);Require(g.encounters.Reprieve==18,"reprieve resumed");
            Item(ItemKind.ExitGate).Use(g);g.hud.Refresh();
            foreach(var step in VerifyWatch())yield return step;
            g.StartNew();Require(!g.GateOpen&&!g.encounters.LanternUsed&&!g.Inventory.HasGateKey&&!g.Inventory.HasCryptKey,"fresh start");

            // Reverse the key order. Leave one lock engaged across a reload.
            Item(ItemKind.Fuse).Use(g);Item(ItemKind.PowerPanel).Use(g);
            Item(ItemKind.ResearchRelease).Use(g);g.hud.Refresh();
            Require(g.State.Running&&g.researchSpecimen.Phase==ResearchPhase.Draining,"direct lab release");
            g.researchSpecimen.Simulate(10.3f,g);
            for(int i=0;i<4;i++)g.researchSpecimen.monster.Hit();
            g.researchSpecimen.Simulate(5,g);Item(ItemKind.ResearchCarcass).Use(g);
            Require(g.TryUnlockGate()&&!g.GateOpen,"lab key alone should not open the gate");
            g.Continue();
            Require(g.GateUnlocked&&!g.CryptUnlocked&&!g.GateOpen,"single lock recovered");
            Item(ItemKind.GraveSlab).Use(g);g.hud.Refresh();
            Require(g.State.Running&&g.cemetery.Activated,"direct grave release");
            g.cemetery.Simulate(3,g);g.cemetery.WakeBoss();
            for(int i=0;i<8;i++)g.cemetery.boss.Hit(false);
            g.cemetery.Simulate(1.25f,g);Item(ItemKind.CryptKey).Use(g);
            Require(g.TryUnlockCryptLock()&&g.GateOpen,"lab before crypt");
            Item(ItemKind.ExitGate).Use(g);
            Require(!g.Completed&&g.Finale.State==NightCircle.Phase.Crossing,"second gate entry");
            foreach(string id in new[]{"RainSoil","SilverMist","FirBoughs","Instrument","PlayerShade","BlackIron","WatchSurface"})
            {
                var shader=Resources.Load<Shader>("Blackpine/"+id);
                Require(shader&&shader.isSupported&&!ShaderUtil.ShaderHasError(shader),id+" shader unsupported or failed to compile");
            }
            Debug.Log("FOREST ESCAPE PASS: grips, melee, direct interactions, both key orders, checkpoint reloads, lantern and exit.");
        }
    }
}
