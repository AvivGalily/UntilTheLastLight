using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game
{
    // All lighting and art variants are per session. None of the generated
    // meshes are used by physics, interaction, navigation or light protection.
    sealed class MoonlitForest
    {
        readonly List<Object> owned;
        readonly Material previousSky;
        readonly Texture2D weather;
        readonly MeshRenderer haze;
        internal Material GroundMaterial{get;private set;}
        float seconds;
        Material speedometer,tachometer;
        T Keep<T>(T item) where T:Object {owned.Add(item);return item;}
        public MoonlitForest(GameSession g,List<Object> resources)
        {
            owned=resources;
            weather=Keep(Noise());
            Shader.SetGlobalTexture("_BlackpineNoise",weather);
            Shader.SetGlobalFloat("_WeatherSeconds",0);
            var moon=RenderSettings.sun;
            if(!moon&&g.cemetery)moon=g.cemetery.moon;
            previousSky=RenderSettings.skybox;
            if(moon&&previousSky)
            {
                moon.transform.rotation=Quaternion.Euler(20,164,0);
                moon.color=new Color(.52f,.72f,.93f);moon.intensity=.79f;
                moon.shadowStrength=.91f;
                var sky=Keep(new Material(previousSky));
                sky.SetVector("_MoonDirection",-moon.transform.forward);
                sky.SetColor("_Horizon",new Color(.145f,.215f,.254f));
                sky.SetColor("_Zenith",new Color(.035f,.062f,.112f));
                RenderSettings.skybox=sky;
                RenderSettings.fogColor=new Color(.135f,.20f,.23f);
                RenderSettings.ambientSkyColor=new Color(.154f,.216f,.29f);
                RenderSettings.ambientEquatorColor=new Color(.088f,.126f,.156f);
                RenderSettings.ambientGroundColor=new Color(.051f,.057f,.051f);
            }
            foreach(var safe in g.shelters)
            {
                if(!safe||!safe.lamp)continue;
                safe.lamp.color=new Color(1,.656f,.346f);
                safe.lamp.intensity=7;
            }
            if(g.intro)
            {
                var dial=Resources.Load<Shader>("Blackpine/Instrument");
                speedometer=Keep(new Material(dial){name="Trip meter"});
                tachometer=Keep(new Material(dial){name="Engine speed"});
                tachometer.SetFloat("_Tach",1);
                var vehicle=g.intro.vehicle.transform;
                foreach(Transform child in vehicle)
                {
                    if(child.name=="Instrument face")
                    {
                        child.GetComponent<Renderer>().sharedMaterial=child.localPosition.x<-.44f?speedometer:tachometer;
                        child.localPosition+=Vector3.back*.018f;
                    }
                    if(child.name=="Gauge marking"||child.name=="Gauge needle")child.gameObject.SetActive(false);
                    if(child.name=="Dashboard amber glow")
                    {
                        var glow=child.GetComponent<Light>();glow.color=new Color(1,.64f,.38f);glow.intensity=.23f;
                    }
                }
                foreach(var lamp in g.intro.vehicle.headlights)
                {
                    lamp.intensity=32;lamp.spotAngle=58;lamp.innerSpotAngle=32;
                    lamp.color=new Color(1,.867f,.65f);
                }
            }
            var renderers=Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            var soils=new List<MeshRenderer>();
            Material loam=null,gravel=null;
            foreach(var r in renderers)
            {
                if(r.gameObject.scene!=g.gameObject.scene)continue;
                var mat=r.sharedMaterial;
                if(!mat)continue;
                switch(mat.name)
                {
                    case "Forest floor":loam=mat;soils.Add(r);break;
                    case "Service trail soil":gravel=mat;soils.Add(r);break;
                    case "Intro forest soil":case "Intro dirt road":soils.Add(r);break;
                    case "Intro wheel rut":r.enabled=false;break;
                }
            }
            GroundMaterial=loam;
            if(loam&&gravel)
            {
                var shade=Keep(RootShade(g));
                var groundShader=Resources.Load<Shader>("Blackpine/RainSoil");
                Material Surface(float track)
                {
                    var mat=Keep(new Material(groundShader){name="Wet soil "+track});
                    mat.SetTexture("_BaseMap",loam.GetTexture("_BaseMap"));mat.SetTexture("_BumpMap",loam.GetTexture("_BumpMap"));
                    mat.SetTexture("_Gravel",gravel.GetTexture("_BaseMap"));mat.SetTexture("_Pebbles",gravel.GetTexture("_BumpMap"));
                    mat.SetTexture("_Canopy",shade);mat.SetFloat("_Track",track);return mat;
                }
                var earth=Surface(0);GroundMaterial=earth;var path=Surface(1.72f);var road=Surface(3);
                foreach(var r in soils)
                    r.sharedMaterial=r.sharedMaterial==gravel?path:r.name=="Winding dirt road"?road:earth;
            }
            new FirCanopy().Install(g,renderers,owned);
            haze=Scattering(g.player.view);
        }
        // Atlas of soft contact shadows in metres. The east strip is
        // reserved for the separate opening road, outside the walkable map.
        static Texture2D RootShade(GameSession game)
        {
            const int side=1536;
            const float factor=side/416f;
            var pixels=new byte[side*side];
            foreach(var group in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(group.gameObject.scene!=game.gameObject.scene)continue;
                var pos=group.transform.position;
                string id=group.name;
                bool pine=id.StartsWith("blackpine_0",System.StringComparison.Ordinal);
                bool rock=id.StartsWith("moss_rock_",System.StringComparison.Ordinal);
                if(!rock&&!pine)continue;
                float x=(pos.x-(pos.x>400?594:62))*factor+side*.5f-.5f;
                float y=(pos.z-(pos.x>400?150:0))*factor+side*.5f-.5f;
                float radius=(pine?2.93f:1.37f)*Mathf.Clamp(group.transform.lossyScale.x,.55f,2.5f)*factor;
                for(int i=Mathf.Max(0,(int)(y-radius));i<=y+radius&&i<side;i++)
                for(int j=Mathf.Max(0,(int)(x-radius));j<=x+radius&&j<side;j++)
                {
                    float d=((i-y)*(i-y)+(j-x)*(j-x))/(radius*radius);
                    float shade=Mathf.Max(0,1-d);
                    int k=i*side+j;
                    pixels[k]=(byte)Mathf.Max(pixels[k],243*shade*shade*shade);
                }
            }
            var atlas=new Texture2D(side,side,TextureFormat.R8,true,true){name="Under the canopy",wrapMode=TextureWrapMode.Clamp};
            atlas.SetPixelData(pixels,0);atlas.Apply(true,true);return atlas;
        }
        MeshRenderer Scattering(Camera view)
        {
            var go=new GameObject("Moon shafts",typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=LayerMask.NameToLayer("Decor");go.transform.SetParent(view.transform,false);
            go.transform.localPosition=Vector3.forward;
            var mesh=Keep(new Mesh{name="Aerial perspective",vertices=new[]{new Vector3(-1,-1),new Vector3(-1,3),new Vector3(3,-1)},triangles=new[]{0,1,2}});
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.GetComponent<MeshRenderer>();
            r.sharedMaterial=Keep(new Material(Resources.Load<Shader>("Blackpine/SilverMist")));
            r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return r;
        }
        // Wrap the corners of the lattice itself to avoid seams on long roads.
        static Texture2D Noise()
        {
            const int side=256;
            var texture=new Texture2D(side,side,TextureFormat.RGBA32,true,true){name="Wind field",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            var random=new System.Random(56811);
            var lattice=new float[side*side];for(int i=0;i<lattice.Length;i++)lattice[i]=(float)random.NextDouble();
            float Sample(int x,int y,int size,int seed)
            {
                int mask=size-1;
                float u=x*size/(float)side,v=y*size/(float)side;
                int a=(int)u,b=(int)v;
                float At(int i,int j)=>lattice[(((i&mask)+seed)&255)+256*((j+seed*3)&mask)];
                u-=a;v-=b;u=u*u*(3-2*u);v=v*v*(3-2*v);
                return Mathf.Lerp(Mathf.Lerp(At(a,b),At(a+1,b),u),Mathf.Lerp(At(a,b+1),At(a+1,b+1),u),v);
            }
            var colors=new Color32[lattice.Length];
            for(int y=0;y<side;y++)for(int x=0;x<side;x++)
            {
                float a=.61f*Sample(x,y,8,13)+.25f*Sample(x,y,16,5)+.14f*Sample(x,y,32,10);
                float b=.64f*Sample(x,y,16,34)+.24f*Sample(x,y,32,77)+.12f*Sample(x,y,64,131);
                colors[x+y*side]=new Color(a,b,lattice[x+y*side],1);
            }
            texture.SetPixels32(colors);texture.Apply(true,true);return texture;
        }
        public void Tick(float dt,GameSession game)
        {
            seconds+=dt;Shader.SetGlobalFloat("_WeatherSeconds",seconds);
            haze.enabled=!game.cemetery||!game.cemetery.Underground;
            if(game.intro&&game.intro.Active&&speedometer)
            {
                var car=game.intro.vehicle;
                float speed=Mathf.Clamp(car.ForwardSpeed,0,33.33f);
                float rpm=(.105f+speed*.057f+.11f*car.Boost+.003f*Mathf.Sin(seconds*37));
                speedometer.SetFloat("_Level",speed*.03f);
                tachometer.SetFloat("_Level",Mathf.Clamp01(rpm));
                speedometer.SetFloat("_Odometer",58371+Mathf.Floor(car.Distance/100));
                tachometer.SetFloat("_Odometer",Mathf.Round(rpm*800)*10);
            }
        }
        public void Reset(){seconds=0;Shader.SetGlobalFloat("_WeatherSeconds",0);haze.enabled=true;}
        public void Dispose()
        {
            if(Shader.GetGlobalTexture("_BlackpineNoise")!=weather)return;
            Shader.SetGlobalTexture("_BlackpineNoise",null);
            if(previousSky)RenderSettings.skybox=previousSky;
        }
    }
}
