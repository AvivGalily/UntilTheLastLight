using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Game.Editor
{
    public static partial class ProjectSetup
    {
        static void BoneWall(Transform root,Vector3 position,Vector3 inward,string id)
        {
            var g=new CemeteryArt.Geometry();
            for(int side=-1;side<=1;side+=2)for(int row=0;row<6;row++)
            {
                float y=.18f+row*.44f;g.Bone(new Vector3(side*.39f,y,.06f),new Vector3(side*.39f,y+.37f,.07f),.026f);
                g.Bone(new Vector3(-.29f,y,.045f),new Vector3(.29f,y+.15f,.045f),.019f);
            }
            for(int row=0;row<3;row++)for(int side=-1;side<=1;side+=2)
            {
                var c=new Vector3(side*.19f,.53f+row*.83f,.085f);
                g.Ellipsoid(c,new Vector3(.105f,.132f,.095f),32,24,p=>p.z>c.z+.045f&&((Mathf.Pow((Mathf.Abs(p.x-c.x)-.042f)/.033f,2)+Mathf.Pow((p.y-c.y+.009f)/.030f,2)<1.15f)||(Mathf.Abs(p.x-c.x)<.013f&&p.y<c.y-.03f)));
                foreach(int s in new[]{-1,1})g.Arc(c+new Vector3(s*.042f,-.009f,.078f),.034f,.029f,.007f);
                g.Arc(c+new Vector3(0,-.091f,.045f),.072f,.035f,.009f,90,270,18);
                for(int tooth=0;tooth<8;tooth++)g.Ellipsoid(c+new Vector3((tooth-3.5f)*.013f,-.085f,.091f),new Vector3(.0045f,.009f,.006f),8,6);
            }
            var mat=AssetDatabase.LoadAssetAtPath<Material>(CemeteryArt.Folder+"/Ancient porous bone.mat");
            var panel=g.Object("Catacomb skull and femur wall "+id,root,mat);panel.transform.localPosition=position;panel.transform.localRotation=Quaternion.LookRotation(inward);panel.GetComponent<Renderer>().renderingLayerMask=SkeletonPresentation.RenderingLayer;panel.isStatic=true;
        }
        static Material TorchFlameMaterial()
        {
            string path=CemeteryArt.Folder+"/Torch soft flame.asset";var image=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!image)
            {
                image=new Texture2D(32,64,TextureFormat.RGBA32,false){name="Torch soft flame",wrapMode=TextureWrapMode.Clamp};var pixels=new Color[32*64];
                for(int y=0;y<64;y++)for(int x=0;x<32;x++){float u=(x+.5f)/32,v=(y+.5f)/64,r=(u-.5f)/(.33f-v*.16f);pixels[y*32+x]=new Color(1,1,1,Mathf.Exp(-r*r*3)*Mathf.Pow(Mathf.Sin(v*Mathf.PI),.7f));}
                image.SetPixels(pixels);image.Apply();AssetDatabase.CreateAsset(image,path);
            }
            path=CemeteryArt.Folder+"/Torch luminous flame.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetTexture("_BaseMap",image);mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite",0);mat.SetFloat("_Cull",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.SetOverrideTag("RenderType","Transparent");mat.renderQueue=3000;EditorUtility.SetDirty(mat);return mat;
        }
        static void GuardianTorches(CemeteryEncounter encounter,Transform parent)
        {
            var torches=new CryptTorch[4];var material=TorchFlameMaterial();
            for(int i=0;i<4;i++)
            {
                var root=new GameObject("Guardian chamber burning torch "+i,typeof(CryptTorch)).transform;root.SetParent(parent,false);root.position=CemeteryLayout.BossPoint+new Vector3(i%2==0?-4.5f:4.5f,0,i<2?-3.8f:3.8f);
                var torch=torches[i]=root.GetComponent<CryptTorch>();torch.phase=i*1.72f;
                var iron=new CemeteryArt.Geometry();iron.Line(Vector3.up*.08f,Vector3.up*1.83f,.036f,12);
                iron.Shell(18,3,(u,v)=>{float a=u*Mathf.PI*2,r=.075f+v*.065f;return new Vector3(Mathf.Sin(a)*r,1.73f+v*.18f,Mathf.Cos(a)*r);},Vector3.down*.008f,true);
                for(int spoke=0;spoke<8;spoke++){float a=spoke*Mathf.PI/4;iron.Line(new Vector3(Mathf.Sin(a)*.13f,1.80f,Mathf.Cos(a)*.13f),new Vector3(Mathf.Sin(a)*.105f,2.03f,Mathf.Cos(a)*.105f),.009f,8);}
                iron.Object("Forged torch basket and stand "+i,root,cryptIron);CryptBox("Torch stone foot",new Vector3(0,.08f,0),new Vector3(.38f,.16f,.38f),cryptMoss,root,false);
                var flame=new GameObject("Animated fire",typeof(ParticleSystem)).GetComponent<ParticleSystem>();flame.transform.SetParent(root,false);flame.transform.localPosition=Vector3.up*1.88f;flame.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=flame.main;main.loop=true;main.duration=2;main.startLifetime=new ParticleSystem.MinMaxCurve(.35f,.7f);main.startSpeed=new ParticleSystem.MinMaxCurve(.55f,1.0f);main.startSize=new ParticleSystem.MinMaxCurve(.14f,.29f);main.startColor=new Color(1,.48f,.06f,1);main.maxParticles=64;main.simulationSpace=ParticleSystemSimulationSpace.Local;
                var emission=flame.emission;emission.rateOverTime=30;var shape=flame.shape;shape.shapeType=ParticleSystemShapeType.Cone;shape.angle=9;shape.radius=.05f;shape.rotation=new Vector3(-90,0,0);
                var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(new Color(1,.77f,.21f),0),new GradientColorKey(new Color(1,.20f,.012f),1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.12f),new GradientAlphaKey(0,1)});
                var colour=flame.colorOverLifetime;colour.enabled=true;colour.color=gradient;var noise=flame.noise;noise.enabled=true;noise.strength=.09f;noise.frequency=1.4f;noise.scrollSpeed=1.7f;
                flame.GetComponent<ParticleSystemRenderer>().sharedMaterial=material;flame.Simulate(1,true,true);flame.Play();torch.fire=flame;
                var light=new GameObject("Torch warm light",typeof(Light)).GetComponent<Light>();light.transform.SetParent(root,false);light.transform.localPosition=Vector3.up*2.15f;light.type=LightType.Point;light.color=new Color(1,.67f,.34f);light.intensity=3.1f;light.range=9;
                light.shadows=i%2==0?LightShadows.Soft:LightShadows.None;light.shadowBias=.015f;light.shadowNormalBias=.02f;ShadowTier(light,UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow);torch.fireLight=light;
                var data=light.GetUniversalAdditionalLightData();data.renderingLayers=uint.MaxValue;data.customShadowLayers=true;data.shadowRenderingLayers=7;
                torch.crackle=root.gameObject.AddComponent<AudioSource>();torch.crackle.playOnAwake=false;torch.crackle.loop=true;torch.crackle.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Crypt/torch_crackle.wav");torch.crackle.spatialBlend=1;torch.crackle.minDistance=1;torch.crackle.maxDistance=9;torch.crackle.volume=.15f;
            }
            encounter.torches=torches;encounter.battleMusic=parent.gameObject.AddComponent<AudioSource>();encounter.battleMusic.playOnAwake=false;encounter.battleMusic.loop=true;encounter.battleMusic.spatialBlend=0;encounter.battleMusic.volume=0;
            encounter.battleMusic.clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/Crypt/crypt_battle.wav");
        }
        static void ShellSupply(Transform parent,Vector3 point,string id)
        {
            var root=new GameObject("Open 12 gauge ammunition case",typeof(BoxCollider)).transform;root.SetParent(parent,false);root.position=point+new Vector3(-.80f,.22f,.55f);root.GetComponent<BoxCollider>().size=new Vector3(.66f,.4f,.44f);CryptItem(root.gameObject,id,ItemKind.Shells).remaining=3;
            var wood=CemeteryArt.Surface("Crypt ammunition wood","Timber",new Color(.27f,.20f,.11f),2);CryptBox("Ammunition case bottom",new Vector3(0,-.14f,0),new Vector3(.64f,.04f,.42f),wood,root,false);
            foreach(float z in new[]{-.2f,.2f})CryptBox("Ammunition case side",new Vector3(0,-.04f,z),new Vector3(.64f,.19f,.025f),wood,root,false);
            foreach(float x in new[]{-.31f,.31f})CryptBox("Ammunition case end",new Vector3(x,-.04f,0),new Vector3(.025f,.19f,.40f),wood,root,false);
            var cases=new CemeteryArt.Geometry();var caps=new CemeteryArt.Geometry();for(int i=0;i<12;i++){var p=new Vector3((i%6-2.5f)*.085f,-.115f,i<6?-.08f:.08f);cases.Line(p,p+Vector3.up*.135f,.019f,14);caps.Line(p,p+Vector3.up*.025f,.021f,14);}
            cases.Object("Twelve red shotgun cartridges",root,CemeteryArt.Surface("Red shotgun cartridge cases","LabRubber",new Color(.48f,.035f,.025f),1));caps.Object("Cartridge brass bases",root,CemeteryArt.Surface("Crypt cartridge brass","LabSteel",new Color(.65f,.42f,.08f),1,.8f));
            var label=new GameObject("Ammo case front label").transform;label.SetParent(root,false);label.localPosition=new Vector3(0,-.01f,-.216f);label.localRotation=Quaternion.Euler(0,180,0);GraveText(label,"12 GA SHELLS",Vector3.zero,.56f,.12f,1.6f);
        }
    }
}
