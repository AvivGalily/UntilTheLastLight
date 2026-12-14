using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace Game.Editor
{
    public static partial class ForestEscapeVerification
    {
        const string MotionSession="LastLight.Motion";
        const string Shots="Logs/CreatureMotion";
        public static void Motion(){SessionState.SetBool(MotionSession,true);Run();}
        static void ProfileRig(Transform root,Animator animator,string id)
        {
            using var log=new StreamWriter(Shots+"/"+id+".txt");
            foreach(var b in animator.GetComponentsInChildren<Transform>(true))
                log.WriteLine($"{b.name} {b.parent.name} {root.InverseTransformPoint(b.position):F3} scale={b.lossyScale:F2}");
            foreach(var skin in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh=new Mesh();
                skin.BakeMesh(mesh,false);
                var points=mesh.vertices;
                var tr=root.worldToLocalMatrix*Matrix4x4.TRS(skin.transform.position,skin.transform.rotation,Vector3.one);
                var mats=skin.sharedMaterials;
                log.WriteLine($"{skin.name} {points.Length} verts {skin.bounds.size:F3} {mesh.bounds.size:F3}");
                for(int i=0;i<mesh.subMeshCount;i++)
                {
                    var ids=mesh.GetIndices(i).Distinct().ToArray();
                    if(ids.Length==0)continue;
                    using var f=new BinaryWriter(File.Create(Shots+"/"+id+i+".bin"));
                    var bounds=new Bounds(tr.MultiplyPoint3x4(points[ids[0]]),Vector3.zero);
                    foreach(int idx in ids)
                    {
                        var p=tr.MultiplyPoint3x4(points[idx]);bounds.Encapsulate(p);
                        f.Write(p.x);f.Write(p.y);f.Write(p.z);
                    }
                    var m=mats[i];
                    log.WriteLine($"{i} {m.name} {m.shader.name} {ids.Length} min={bounds.min:F3} max={bounds.max:F3}");
                }
                Object.DestroyImmediate(mesh);
            }
        }
        // Film the actual rigs at a fixed simulation step. A tracking camera
        // stays clear of the actor and the player coordinate used by navigation.
        static IEnumerator Film()
        {
            const float dt=1/24f;
            const int frames=72;
            var folder=Shots+"/Frames";Directory.CreateDirectory(folder);
            var camera=g.player.view;
            var eye=camera.transform;
            var rt=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);rt.Create();
            var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
            camera.targetTexture=rt;
            var w=g.wolves[0];var h=g.norton.enemies[0];
            var b=g.researchSpecimen.monster;var c=g.cemetery;
            var subject=new[]{g.monster.transform,w.transform,h.transform,b.transform,c.skeletons[0].transform,c.boss.transform};
            var heights=new[]{1.11f,.68f,.61f,1.22f,1.02f,1.62f};
            var distances=new[]{4.6f,2.95f,3.24f,3.99f,2.92f,4.76f};
            var names=new[]{"walker","wolf","cinder","research","skeleton","warden"};
            var facing=Quaternion.Euler(0,180,0);
            c.RestoreEnvironment(g);w.gameObject.SetActive(true);
            for(int i=0;i<subject.Length;i++)
            {
                // Reload the isolated initial checkpoint instead of repeatedly
                // replacing the same file between shots on Windows.
                Require(g.Save.Exists,"missing isolated capture checkpoint");
                g.State.Set(ScreenMode.Pause);
                g.Continue();
                Require(g.State.Running,"reload capture checkpoint");
                g.hud.gameObject.SetActive(false);g.player.hand.gameObject.SetActive(false);
                var actor=subject[i];float elevation=heights[i];
                var origin=ForestLayout.Cabin+Vector3.forward*20;
                var spawn=origin+Vector3.forward*7.65f;
                if(i>=4)
                {
                    spawn=i==4?CemeteryLayout.Point(0,2):CemeteryLayout.BossPoint;
                    origin=spawn+Vector3.back*3.4f;
                }
                g.player.Teleport(origin,0);eye.localPosition=Vector3.up*1.5f;
                g.monster.Disappear();
                if(i==0)g.monster.BeginEncounter(spawn,origin);
                if(i==1)w.ResetWolf(false);
                if(i==2){h.gameObject.SetActive(true);h.ResetMonster(spawn,facing);}
                if(i==3)g.researchSpecimen.Restore(new ResearchSave{phase=4,health=4,x=spawn.x,y=spawn.y,z=spawn.z,yaw=180});
                if(i>=4)
                {
                    c.RefreshEnvironment(g);
                    var s=i==4?c.skeletons[0]:c.boss;
                    s.Restore(new SkeletonSave{phase=2,health=i==4?2:8,x=spawn.x,y=spawn.y,z=spawn.z,yaw=180});
                }
                actor.SetPositionAndRotation(spawn,facing);g.RefreshFlashlightVisual();
                camera.fieldOfView=44;Physics.SyncTransforms();
                float distance=0;var previous=actor.position;
                for(int n=0;n<frames;n++)
                {
                    float t=n*dt,u=n/(frames-1f);
                    if(i==0)
                    {
                        float z=Mathf.Min(t,2.1f);
                        actor.position=spawn+new Vector3(.39f*Mathf.Sin(z*2),0,-z*2.66f);
                        actor.rotation=Quaternion.Euler(0,180-15*Mathf.Cos(z*2),0);
                        if(t>1.9f)g.monster.Attack.Tick(dt,true,true,true,g.tuning.monster);
                        g.creature.Simulate(dt,g.monster);
                    }
                    if(i==1){w.Simulate(dt,g);if(n==53)w.Hit();}
                    if(i==2){h.Simulate(dt,g);if(n==50)h.Hit(1);}
                    if(i==3)b.Simulate(dt,g);
                    if(i>=4)
                    {
                        var s=i==4?c.skeletons[0]:c.boss;
                        float travel=Mathf.Min(1.85f,t)*1.52f;
                        actor.position=spawn+Vector3.back*travel;
                        float strike=Mathf.Clamp01((t-1.85f)/1.05f);
                        s.rig.Pose(t,Mathf.Repeat(travel/1.65f,1),t<1.85f?1.52f:0,
                            Mathf.Sin(strike*Mathf.PI),0,0,0,i==5?t-1.85f:-1,0,0);
                    }
                    distance+=Vector3.Distance(actor.position,previous);previous=actor.position;
                    var center=actor.position+Vector3.up*(elevation+Mathf.SmoothStep(0,1,u)*elevation*.26f);
                    float angle=i<4?Mathf.Lerp(53,-9,Mathf.SmoothStep(0,1,u)):Mathf.Lerp(i==5?31:12,-7,u);
                    float zoom=Mathf.SmoothStep(1,i==5?.59f:.67f,Mathf.InverseLerp(.51f,1,u));
                    eye.position=center+Quaternion.Euler(0,angle,0)*Vector3.back*distances[i]*zoom+Vector3.up*Mathf.Lerp(.18f,.056f,u);
                    eye.LookAt(center);g.Look.Tick(dt,g);g.RefreshFlashlightVisual();
                    RenderPipeline.SubmitRenderRequest(camera,request);
                    var old=RenderTexture.active;RenderTexture.active=rt;
                    frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);RenderTexture.active=old;
                    File.WriteAllBytes($"{folder}/{i*frames+n:D4}.jpg",frame.EncodeToJPG(95));
                    yield return null;
                }
                Debug.Log($"MOTION {names[i]} distance={distance:F3} frames={frames}");
                Require(distance>1.2f&&!float.IsInfinity(distance),"motion path "+names[i]);
                if(i==2)h.Retire();
                if(i>=4)c.RestoreEnvironment(g);
            }
            camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(frame);
        }
        static IEnumerator VerifyMotion(GameSession game)
        {
            g=game;Directory.CreateDirectory(Shots);
            g.intro.enabled=false;g.StartNew();g.hud.gameObject.SetActive(false);g.player.hand.gameObject.SetActive(false);
            var pos=ForestLayout.Cabin+Vector3.forward*11;
            g.player.Teleport(pos,0);g.RefreshFlashlightVisual();g.Look.Tick(.1f,g);
            var camera=g.player.view;camera.fieldOfView=38;
            var eye=camera.transform;
            var rt=new RenderTexture(1200,800,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);rt.Create();
            var frame=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            camera.targetTexture=rt;
            void Render(string file)
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=rt});
                var old=RenderTexture.active;RenderTexture.active=rt;
                frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0,false);
                RenderTexture.active=old;
                File.WriteAllBytes(Shots+"/"+file+".png",frame.EncodeToPNG());
            }
            void Inspect(string id,Transform actor,Animator animator,float focus,float distance)
            {
                if(animator)ProfileRig(actor,animator,id);
                var center=actor.position+Vector3.up*focus;
                foreach(int angle in new[]{0,67})
                {
                    eye.position=center+Quaternion.Euler(0,angle,0)*actor.forward*distance+Vector3.up*.13f;eye.LookAt(center);
                    g.RefreshFlashlightVisual();Render(id+angle);
                }
                Debug.Log("PROFILE "+id);
            }
            yield return null;
            var origin=pos+Vector3.forward*5;var rot=Quaternion.Euler(0,180,0);
            g.monster.BeginEncounter(origin,pos);g.monster.transform.rotation=rot;
            g.creature.Simulate(.55f,g.monster);
            Inspect("walker",g.monster.transform,g.creature.animator,1.48f,2.3f);g.monster.Disappear();
            var w=g.wolves[0];w.ResetWolf(false);w.transform.SetPositionAndRotation(origin,rot);
            w.blood.Refresh();Inspect("wolf",w.transform,w.animator,.79f,1.87f);w.gameObject.SetActive(false);
            var h=g.norton.enemies[0];h.gameObject.SetActive(true);h.ResetMonster(origin,rot);
            Inspect("cinder",h.transform,h.animator,.86f,1.83f);h.Retire();
            var b=g.researchSpecimen.monster;
            g.researchSpecimen.Restore(new ResearchSave{phase=4,health=4,x=origin.x,y=origin.y,z=origin.z,yaw=180});
            b.Pose(0,0,0);Inspect("research",b.transform,b.animator,1.89f,1.8f);
            var c=g.cemetery;var point=CemeteryLayout.Point(0,2);
            g.player.Teleport(point+Vector3.back*2.5f,0);
            c.RefreshEnvironment(g);g.RefreshFlashlightVisual();g.Look.Tick(.2f,g);
            var s=c.skeletons[0];s.Restore(new SkeletonSave{phase=2,health=2,x=point.x,y=point.y,z=point.z,yaw=180});
            Inspect("skeleton",s.transform,null,1.45f,1.4f);
            var boss=c.boss;boss.transform.rotation=rot;
            g.player.Teleport(CemeteryLayout.BossPoint+Vector3.back*3,0);
            Inspect("warden",boss.transform,null,2.15f,2.2f);
            camera.targetTexture=null;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(frame);
            var motion=Film();
            while(motion.MoveNext())yield return motion.Current;
            Debug.Log("CREATURE MOTION PASS");
        }
    }
}
