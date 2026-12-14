using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Game
{
    // Runtime instances keep the scene palette, imported meshes and other users of
    // the same skin (including the opening cast) independent of these changes.
    public sealed class ForestLook
    {
        readonly Dictionary<Material,Material> variants=new Dictionary<Material,Material>();
        readonly List<Object> owned=new List<Object>();
        readonly ParticleSystem dust,shards;
        readonly Texture2D reflector;
        readonly Vignette lens;
        readonly ColorAdjustments grade;
        readonly Material hand;
        readonly MoonlitForest forest;
        internal Material GroundMaterial=>forest.GroundMaterial;
        float pressure;
        T Own<T>(T resource) where T:Object {owned.Add(resource);return resource;}
        public ForestLook(GameSession g)
        {
            // With exponential-squared fog the far forest has < 0.4% residual
            // contrast by 92 metres. Cull it before building the draw lists.
            g.player.view.farClipPlane=Mathf.Min(g.player.view.farClipPlane,94f);
            var camera=g.player.view.GetUniversalAdditionalCameraData();
            camera.antialiasing=AntialiasingMode.FastApproximateAntialiasing;
            var layer=new GameObject("Moonlight and lens",typeof(Volume)).GetComponent<Volume>();
            layer.transform.SetParent(g.transform,false);layer.isGlobal=true;layer.priority=10;
            var profile=Own(ScriptableObject.CreateInstance<VolumeProfile>());layer.sharedProfile=profile;
            lens=profile.Add<Vignette>();lens.intensity.Override(.20f);lens.smoothness.Override(.59f);
            grade=profile.Add<ColorAdjustments>();grade.colorFilter.Override(new Color(.958f,.994f,1));
            grade.saturation.Override(-10);grade.contrast.Override(16);
            var glow=profile.Add<Bloom>();glow.intensity.Override(.24f);glow.threshold.Override(1.08f);
            glow.scatter.Override(.54f);
            forest=new MoonlitForest(g,owned);
            reflector=Beam();
            if(g.creature)
            {
                Grade(g.creature.animator);g.creature.blood.lacerations=.67f;
            }
            if(g.norton)foreach(var h in g.norton.enemies)Grade(h.animator);
            foreach(var wolf in g.wolves){Grade(wolf.animator);wolf.blood.lacerations=.8f;}
            if(g.researchSpecimen)Grade(g.researchSpecimen.monster.animator);
            if(g.cemetery)
            {
                Grade(g.cemetery.boss.rig);
                foreach(var skeleton in g.cemetery.skeletons)Grade(skeleton.rig);
            }
            Grade(g.player.hand);
            foreach(var item in variants)if(item.Key.name=="PlayerSkin")hand=item.Value;
            var details=new CreatureDetails(owned);
            details.Attach(g);
            new TrailUnderstory().Grow(g,owned);
            dust=Fragments(g,new Color(.19f,.008f,.018f),"Impact droplets",.19f);
            shards=Fragments(g,new Color(.68f,.57f,.40f),"Dry bone chips",.39f);
        }
        Texture2D Beam()
        {
            const int size=256;
            var tex=Own(new Texture2D(size,size,TextureFormat.RGBA32,false,true){name="Reflector spill",wrapMode=TextureWrapMode.Clamp});
            var pixels=new Color32[size*size];
            for(int i=0;i<pixels.Length;i++)
            {
                float x=(i%size+.5f)/128-1,y=(i/size+.5f)/128-1;
                float r=Mathf.Sqrt(x*x+y*y),angle=Mathf.Atan2(y,x);
                float ring=Mathf.Sin(r*52+Mathf.Sin(angle*6)*.45f)*.033f+Mathf.Sin(r*19)*.042f;
                float value=Mathf.Clamp01(1-.52f*Mathf.SmoothStep(0,1,r)+ring*r+.02f*Mathf.Cos(13*angle)*r);
                pixels[i]=new Color(value,value,value,1);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
        void Grade(Component group)
        {
            foreach(var r in group.GetComponentsInChildren<Renderer>(true))
            {
                var mats=r.sharedMaterials;bool changed=false;
                for(int i=0;i<mats.Length;i++)
                {
                    var src=mats[i];if(!src)continue;
                    if(!variants.TryGetValue(src,out var mat))
                    {
                        Color tint;float normal,gloss;
                        switch(src.name)
                        {
                            case "Crawler throat":case "CinderThroat":case "R09 dark throat":tint=Color.white;normal=.7f;gloss=.23f;break;
                            case "Crawler living skin":tint=new Color(.73f,.77f,.79f);normal=1.24f;gloss=.94f;break;
                            case "Crawler irregular teeth":case "CinderTeeth":tint=new Color(.72f,.64f,.49f);normal=.72f;gloss=.52f;break;
                            case "CinderSkin":case "CinderLimb":tint=new Color(.69f,.75f,.74f);normal=.94f;gloss=.75f;break;
                            case "CinderGums":case "Crawler wet gums":case "R09 wet gill tissue":tint=new Color(.79f,.43f,.52f);normal=.85f;gloss=.76f;break;
                            case "Textured wolf eyes":case "CinderEyes":tint=Color.white;normal=.48f;gloss=.95f;break;
                            case "Crawler saliva":tint=new Color(1,1.12f,1.24f);normal=.62f;gloss=1;break;
                            case "R09 irregular teeth and claws":tint=new Color(1.28f,1.2f,1.02f);normal=.75f;gloss=.63f;break;
                            case "WolfSkin":tint=new Color(.72f,.68f,.63f);normal=.87f;gloss=.49f;break;
                            case "Exposed wolf bone":tint=new Color(.8f,.75f,.64f);normal=.93f;gloss=.57f;break;
                            case "R09 mottled amphibian skin":case "R09 gill armour":tint=new Color(.56f,.77f,.73f);normal=.75f;gloss=1;break;
                            case "R09 folded ventral dermis":tint=new Color(.86f,.78f,.67f);normal=.72f;gloss=.85f;break;
                            case "Ancient porous bone":case "Warden grave-stained bone":tint=new Color(.9f,.81f,.71f);normal=1.15f;gloss=.56f;break;
                            case "Ossuary blackened iron":tint=new Color(.66f,.76f,.81f);normal=1.18f;gloss=.92f;break;
                            case "PlayerSkin":tint=Color.white;normal=.75f;gloss=.51f;break;
                            case "PlayerSleeve":tint=new Color(1.42f,1.36f,1.13f);normal=.8f;gloss=.35f;break;
                            default:continue;
                        }
                        mat=Own(new Material(src){name=src.name+" • forest"});variants[src]=mat;
                        switch(src.name)
                        {
                            case "Crawler living skin":mat.SetFloat("_Hide",1);break;
                            case "CinderSkin":case "CinderLimb":mat.SetFloat("_Hide",2);break;
                            case "WolfSkin":mat.SetFloat("_Hide",3);break;
                            case "R09 mottled amphibian skin":mat.SetFloat("_Hide",4);break;
                            case "Crawler throat":case "CinderThroat":case "R09 dark throat":mat.SetFloat("_Hide",5);break;
                            case "Crawler irregular teeth":case "CinderTeeth":case "R09 irregular teeth and claws":mat.SetFloat("_Hide",6);break;
                            case "Exposed wolf bone":mat.SetFloat("_Hide",7);break;
                        }
                        if(src.name=="PlayerSleeve")
                        {
                            mat.shader=Shader.Find("Last Light/Intro interior");
                            mat.SetFloat("_Pattern",.82f);mat.SetFloat("_GrainScale",78);
                            mat.SetFloat("_GrainDepth",.125f);mat.SetFloat("_Cuff",1);
                        }
                        if(src.name=="PlayerSkin")mat.SetFloat("_Weathering",.88f);
                        if(src.name=="Textured wolf eyes"||src.name=="CinderEyes")mat.SetFloat("_EyeReturn",.78f);
                        mat.SetColor("_BaseColor",src.GetColor("_BaseColor")*tint);
                        mat.SetFloat("_BumpScale",normal);mat.SetFloat("_Smoothness",gloss);
                        if(src.name=="Crawler living skin")
                        {
                            mat.SetFloat("_VeinDepth",.98f);mat.SetFloat("_CinderDecay",.83f);mat.SetFloat("_Subsurface",.13f);
                            mat.SetFloat("_SkinSpecular",.043f);mat.SetFloat("_IlluminanceRolloff",.23f);
                        }
                        if(src.name=="CinderSkin"||src.name=="CinderLimb")
                        {mat.SetFloat("_CinderDecay",1);mat.SetFloat("_VeinDepth",.87f);}
                        if(src.name=="R09 mottled amphibian skin")mat.SetFloat("_VeinDepth",.58f);
                        if(src.name=="WolfSkin")mat.SetFloat("_VeinDepth",.42f);
                    }
                    mats[i]=mat;changed=true;
                }
                if(changed)r.sharedMaterials=mats;
            }
        }
        ParticleSystem Fragments(GameSession g,Color color,string label,float size)
        {
            var ps=Object.Instantiate(g.deathSequence.spray,g.transform);
            ps.name=label;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer=ps.GetComponent<ParticleSystemRenderer>();
            var mat=Own(new Material(renderer.sharedMaterial));mat.color=color;renderer.sharedMaterial=mat;
            renderer.renderMode=ParticleSystemRenderMode.Mesh;
            var main=ps.main;main.startColor=Color.white;main.maxParticles=96;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.09f,.38f);main.gravityModifier=1;
            main.startSize=new ParticleSystem.MinMaxCurve(.026f*size,.084f*size);main.startSpeed=new ParticleSystem.MinMaxCurve(.55f,2.7f);
            var shape=ps.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=54;shape.radius=.07f;
            var emission=ps.emission;emission.enabled=false;return ps;
        }
        public void Impact(Vector3 point,bool bone,bool fatal)
        {
            var ps=bone?shards:dust;
            ps.transform.position=point;ps.transform.rotation=Quaternion.LookRotation(Vector3.up+Random.insideUnitSphere*.68f);
            ps.Emit(fatal?34:17);ps.Pause();
        }
        public void Tick(float dt,GameSession g)
        {
            if(!g.State.Running||dt<=0)return;
            forest.Tick(dt,g);
            bool underground=g.cemetery&&g.cemetery.Underground;
            if(g.flashlightVisual.cookie!=(underground?null:reflector))
                g.flashlightVisual.cookie=underground?null:reflector;
            pressure=Mathf.MoveTowards(pressure,Mathf.Max(g.Dread.Value,g.Combat.Pressure),dt*.49f);
            lens.intensity.value=.18f+.085f*pressure;
            grade.saturation.value=-8-13*pressure;
            if(hand)hand.SetColor("_BaseColor",g.Flashlight.Active?new Color(1.26f,1.084f,.973f):new Color(.96f,.87f,.81f));
            Advance(dust,dt);Advance(shards,dt);
        }
        static void Advance(ParticleSystem ps,float dt)
        {if(ps.particleCount>0){ps.Simulate(dt,false,false,false);ps.Pause();}}
        public void Opening(float dt,GameSession g)=>forest.Tick(dt,g);
        public void Reset(){forest.Reset();dust.Clear();shards.Clear();pressure=0;lens.intensity.value=.18f;grade.saturation.value=-8;}
        public void Dispose(){forest.Dispose();foreach(var obj in owned)if(obj)Object.Destroy(obj);}
    }
}
