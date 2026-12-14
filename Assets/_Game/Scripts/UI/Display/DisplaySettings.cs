using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Game
{
    // Display changes use borderless desktop resolution; no monitor mode switch.
    public sealed class DisplaySettings
    {
        const string Preference="lastlight.fullscreen";
        const string GraphicsPreference="lastlight.performance";
        readonly UniversalRenderPipelineAsset pipeline;
        readonly float renderScale,shadowDistance;
        readonly int samples,shadowMap;
        public bool Performance {get;private set;}
        int windowWidth,windowHeight,resizeFrame=-1;
        public bool Fullscreen {get;private set;}
        public DisplaySettings()
        {
            pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(pipeline)
            {
                renderScale=pipeline.renderScale;
                samples=pipeline.msaaSampleCount;shadowDistance=pipeline.shadowDistance;
                shadowMap=pipeline.mainLightShadowmapResolution;
                SetPerformance(!Application.isEditor&&PlayerPrefs.GetInt(GraphicsPreference,0)!=0);
            }
            Fullscreen=PlayerPrefs.GetInt(Preference,1)!=0;
            Apply();
        }
        // Scale the 3D target only. The screen-space canvas remains native.
        public void SetPerformance(bool value,bool persist=false)
        {
            if(!pipeline)return;
            Performance=value;
            pipeline.renderScale=value?Mathf.Min(.75f,renderScale):renderScale;
            pipeline.msaaSampleCount=1; // The forest camera already resolves edges with FXAA.
            pipeline.shadowDistance=Mathf.Min(shadowDistance,value?19:29);
            Shader.SetGlobalFloat("_FastForest",value?1:0);
            pipeline.mainLightShadowmapResolution=Mathf.Min(value?1024:2048,shadowMap);
            if(persist&&!Application.isEditor)
            {
                PlayerPrefs.SetInt(GraphicsPreference,value?1:0);
                PlayerPrefs.Save();
            }
        }
        public void RestoreGraphics()
        {
            if(!pipeline)return;
            pipeline.renderScale=renderScale;pipeline.shadowDistance=shadowDistance;
            pipeline.msaaSampleCount=samples;pipeline.mainLightShadowmapResolution=shadowMap;
            Shader.SetGlobalFloat("_FastForest",0);
        }
        public void Toggle()
        {
            SetFullscreen(!Fullscreen,true);
        }
        public void SetFullscreen(bool value,bool persist=false)
        {
            Fullscreen=value;if(persist){PlayerPrefs.SetInt(Preference,Fullscreen?1:0);PlayerPrefs.Save();}Apply();
        }
        void Apply()
        {
            // The editor Game view has its own maximize control.
            if(Application.isEditor)return;
            var desktop=Screen.currentResolution;
            int width=Fullscreen?desktop.width:Mathf.Min(1600,Mathf.RoundToInt(desktop.width*.88f));
            int height=Fullscreen?desktop.height:Mathf.Min(900,Mathf.RoundToInt(desktop.height*.88f));
            Screen.SetResolution(width,height,Fullscreen?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
            // Windows may restore its previous window size during the mode change.
            // Confirm dimensions after that transition rather than in the same frame.
            windowWidth=width;windowHeight=height;resizeFrame=Fullscreen?-1:Time.frameCount+2;
            Debug.Log($"DISPLAY REQUEST: {width}x{height}, {(Fullscreen?"FullScreenWindow":"Windowed")}");
        }
        public void Tick()
        {
            if(resizeFrame<0||Time.frameCount<resizeFrame)return;
            if(Screen.fullScreenMode!=FullScreenMode.Windowed)return;
            resizeFrame=-1;
            if(Screen.width!=windowWidth||Screen.height!=windowHeight)
                Screen.SetResolution(windowWidth,windowHeight,FullScreenMode.Windowed);
        }
    }
}
