using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game.Editor
{
    // Optional, fixed-rate gallery capture. The save and the game clock are the
    // verification session's. No desktop screenshots or personal data.
    public static partial class ForestEscapeVerification
    {
        sealed class WatchReel : System.IDisposable
        {
            const string DirectoryName="Logs/WatchReel";
            RenderTexture surface;
            Texture2D frame;
            int index;
            StreamWriter events;
            public WatchReel()
            {
                if(System.Environment.GetEnvironmentVariable("LASTLIGHT_CAPTURE_WATCH")!="1")return;
                Directory.CreateDirectory(DirectoryName);
                events=new StreamWriter(DirectoryName+"/events.csv");
                surface=new RenderTexture(1152,648,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
                surface.Create();
                frame=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
            }
            public void Take()
            {
                if(!surface)return;
                var w=g.Finale;
                g.atmosphere.Simulate(1f/30,g);g.Look.Tick(1f/30,g);
                if(w.Equipped)w.Hand.Pose();
                g.presence.UpdateShadow();
                g.hud.Refresh();
                var camera=g.player.view;
                var canvas=g.hud.GetComponent<Canvas>();
                camera.targetTexture=surface;canvas.renderMode=RenderMode.ScreenSpaceCamera;
                canvas.worldCamera=camera;canvas.planeDistance=.065f;Canvas.ForceUpdateCanvases();
                var previous=RenderTexture.active;
                try
                {
                    RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=surface});
                    RenderTexture.active=surface;
                    frame.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0,false);
                    File.WriteAllBytes(Path.Combine(DirectoryName,index.ToString("D4")+".jpg"),frame.EncodeToJPG(94));
                    events.WriteLine($"{index},{w.State},{w.Record.shots},{w.Record.hits},{w.Record.lights},{w.Record.wounds},{w.SkeletonsRaised},{w.Record.skeletonKills},{w.Storms},{w.Impacts},{w.Crossings}");
                    index++;
                }
                finally
                {
                    RenderTexture.active=previous;
                    camera.targetTexture=null;canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                }
            }
            public void Dispose()
            {
                if(!surface)return;
                events.Dispose();surface.Release();
                Object.DestroyImmediate(surface);Object.DestroyImmediate(frame);
                Debug.Log("WATCH REEL "+index+" frames");
            }
        }
    }
}
