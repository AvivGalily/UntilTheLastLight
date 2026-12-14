using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace Game
{
    // Opt-in player verification. Normal launches do not create this component.
    public sealed class StandaloneDisplayCheck:MonoBehaviour
    {
        [Serializable] public sealed class Measurement {public string mode;public int width,height;public bool passed;}
        [Serializable] public sealed class Report {public string version;public bool passed;public Measurement[] measurements;}
        string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Attach()
        {
            var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-verify-display");
            if(Application.isEditor)return;
            if(Array.IndexOf(args,"-verify-forest-render")>=0)
            {
                Application.runInBackground=true;
                new GameObject("Opt-in forest render check").AddComponent<StandaloneDisplayCheck>();
                return;
            }
            if(at<0||at+1>=args.Length)return;
            Application.runInBackground=true;
            new GameObject("Opt-in display check").AddComponent<StandaloneDisplayCheck>().output=args[at+1];
        }
        // The camera follows a fixed arc in the forest and the arena without entering
        // gameplay or writing a checkpoint. A hidden player may skip the swap
        // chain. Explicitly submit each frame and fence small batches on the GPU.
        static IEnumerator MeasureForest(GameSession game)
        {
            // Direct off-screen requests skip URP's normal per-frame light
            // setup. Match enabled cameras before gathering visible lights.
            bool linear=QualitySettings.activeColorSpace==ColorSpace.Linear;
            Debug.Log($"RENDER CHECK linear intensity before={UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity} camera={linear}");
            UnityEngine.Rendering.GraphicsSettings.lightsUseLinearIntensity=linear;
            UnityEngine.Rendering.GraphicsSettings.lightsUseColorTemperature=true;
            game.enabled=false;
            game.hud.gameObject.SetActive(false);
            game.Flashlight.Restore(100,true);
            game.RefreshFlashlightVisual();
            var camera=game.player.view;
            camera.enabled=false;
            var surface=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
            surface.Create();
            camera.targetTexture=surface;
            var request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=surface};
            var probe=new Texture2D(1,1,TextureFormat.RGB24,false);
            void Flush()
            {
                var previous=RenderTexture.active;
                RenderTexture.active=surface;
                probe.ReadPixels(new Rect(0,0,1,1),0,0,false);
                RenderTexture.active=previous;
            }
            bool originalMode=game.Display.Performance;
            foreach(string view in new[]{"north","trail","arena"})
            foreach(bool performance in new[]{false,true})
            {
                game.Display.SetPerformance(performance);
                bool arena=view=="arena",trail=view=="trail";
                if(arena)game.Finale.PrepareRenderCheck();
                else game.player.Teleport(trail?new Vector3(-47,0,-60):ForestLayout.Cabin+Vector3.forward*9,trail?58:0);
                camera.transform.localPosition=Vector3.up*game.tuning.player.standingHeight;
                game.atmosphere.ResetSequence(game.tuning.seed,camera.transform.position);
                Physics.SyncTransforms();
                string scene=view+(performance?"-fast":"");
                const int batchSize=5;
                double start=Time.realtimeSinceStartupAsDouble,elapsed=0;
                int count=0;
                for(int batch=0;batch<100;batch++)
                {
                    double previous=Time.realtimeSinceStartupAsDouble;
                    for(int i=0;i<batchSize;i++)
                    {
                        if(arena)game.Finale.PoseRenderCheck((batch*batchSize+i)/30f);
                        else camera.transform.localRotation=Quaternion.Euler(trail?4:9,18*Mathf.Sin((float)(Time.realtimeSinceStartupAsDouble-start)),0);
                        game.Look.Opening(Time.unscaledDeltaTime,game);
                        game.atmosphere.Simulate(Time.unscaledDeltaTime,game);
                        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera,request);
                        yield return null;
                    }
                    Flush();
                    if(batch<2)continue;
                    elapsed+=Time.realtimeSinceStartupAsDouble-previous;
                    count+=batchSize;
                    if(elapsed>=4)break;
                }
                Debug.Log($"FOREST RENDER {scene} {surface.width}x{surface.height} frames={count} meanFPS={count/elapsed:F1} meanMS={elapsed*1000/count:F1}");
                var original=RenderTexture.active;
                RenderTexture.active=surface;
                var shot=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
                shot.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0,false);
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.consoleLogPath),"Render-"+scene+".png"),shot.EncodeToPNG());
                RenderTexture.active=original;
                Destroy(shot);
            }
            game.Display.SetPerformance(originalMode);
            camera.targetTexture=null;
            surface.Release();Destroy(surface);Destroy(probe);
        }
        IEnumerator Start()
        {
            // The opt-in automation changes window focus/size while the desktop
            // remains usable. Keep incidental pointer/submit input off menu buttons.
            foreach(var events in FindObjectsByType<UnityEngine.EventSystems.EventSystem>(FindObjectsSortMode.None))events.enabled=false;
            var game=FindFirstObjectByType<GameSession>();
            if(output==null)
            {
                yield return MeasureForest(game);
                Application.Quit(0);
                yield break;
            }
            bool original=game.Display.Fullscreen;
            var records=new List<Measurement>();var desktop=Screen.currentResolution;
            foreach(bool mode in new[]{true,false,true})
            {
                game.Display.SetFullscreen(mode);game.hud.Invalidate();yield return new WaitForSecondsRealtime(1.5f);
                bool passed=Screen.fullScreenMode==(mode?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed)
                    &&(mode?Screen.width==desktop.width&&Screen.height==desktop.height:Screen.width<desktop.width&&Screen.height<desktop.height);
                records.Add(new Measurement{mode=Screen.fullScreenMode.ToString(),width=Screen.width,height=Screen.height,passed=passed});
                Debug.Log($"DISPLAY CHECK: {records.Count} {Screen.fullScreenMode}, {Screen.width}x{Screen.height}, pass={passed}");
            }
            game.Display.SetFullscreen(original);bool success=records.TrueForAll(m=>m.passed);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            File.WriteAllText(output,JsonUtility.ToJson(new Report{version=Application.version,passed=success,measurements=records.ToArray()},true));
            Debug.Log(success?"DISPLAY CHECK PASS":"DISPLAY CHECK FAIL");Application.Quit(success?0:1);
        }
    }
}
