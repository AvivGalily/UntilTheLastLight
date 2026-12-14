using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Game.FoundryMesh;

namespace Game
{
    // The guardian shares the high-resolution shell pieces between all
    // her heads and legs. Hatchlings use a second, much lighter set.
    internal sealed class BroodShell
    {
        public readonly Mesh Thorax,Skull,Jaw,Thigh,Shank,Neck;
        public readonly Material Chitin;
        public BroodShell(List<Object> owned,bool young=false)
        {
            if(young)Chitin=FinishMaterial("Blackpine • nymph",owned,1,1.45f);
            else
            {
                Chitin=new Material(Resources.Load<Material>("Blackpine/WatchShell")){name="Ember carapace"};
                owned.Add(Chitin);
            }
            var shell=C(.126f,.071f,.046f);var plate=C(.195f,.127f,.075f);
            var blue=C(.043f,.067f,.078f);var pit=C(.005f,.003f,.007f);
            var bone=C(.53f,.35f,.19f);var meat=C(.194f,.029f,.016f);
            var pore=C(.54f,.038f,.007f,.205f);var eye=C(1,.098f,.019f,.47f);
            var m=new FoundryMesh(young?Detail.Brood:Detail.Guardian);
            m.Oval(V(0,.16f,-1.06f),V(.984f,.858f,1.37f),shell,36,12,0,.036f);
            m.Oval(Vector3.zero,V(.854f,.646f,1.06f),blue,32);
            for(int n=0;n<7;n++)
            {
                float z=-1.98f+.296f*n;
                float r=Sqrt(1-Pow((z+1.06f)/1.52f,2));
                m.Oval(V(0,.32f-.21f*(z+1),z),V(1.04f*r,.785f*r,.29f),n%2==0?plate:blue,24,21,0,.036f);
                foreach(int s in new[]{-1,1})
                {
                    var a=V(s*.17f,.32f+.759f*r-.21f*(z+1),z+.025f);
                    m.Bend(a,V(s*1.075f*r,a.y-.096f,z+.23f),V(s*1.032f*r,a.y-.69f*r,z-.086f),.014f,.047f,.007f,pore,meat,12,7);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<4;j++)
                {
                    float z=.54f-j*.355f;
                    m.Oval(V(.647f*s,.105f,z),V(.31f,.398f,.286f),plate,18,17,s*-21);
                    m.Oval(V(.803f*s,.31f,z),V(.089f,.074f,.084f),pore,12);
                }
                for(int i=0;i<6;i++)m.Oval(V(s*(.46f-.043f*i),.47f-.062f*i,.618f+.063f*i),V(.156f,.189f,.204f),shell,14,22,s*27);
            }
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<7;j++)
                {
                    float z=.88f-j*.222f,u=j/6f;
                    m.Bend(V(s*.667f,.05f,z),V(s*.72f,-.52f,z+.04f),V(s*.024f,-.618f+.16f*Abs(.5f-u),z+.131f),
                        .061f,.112f,.052f,shell,plate,10,8,.063f);
                    m.Oval(V(s*(.12f+.14f*u),-.51f,z),V(.134f,.15f,.182f),meat,14);
                }
                // Grasping forelimbs curled against the underside.
                m.Bend(V(s*.561f,-.06f,.62f),V(s*1.21f,-.125f,1.614f),V(s*.82f,-.614f,1.591f),
                    .149f,.214f,.141f,plate,blue,17,13,.089f);
                m.Bend(V(s*.839f,-.597f,1.585f),V(s*.695f,-1.041f,1.743f),V(s*.397f,-.536f,1.846f),
                    .148f,.103f,.002f,meat,bone,16,12,.065f);
            }
            if(!young)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    for(int i=0;i<8;i++)
                    {
                        float u=i/7f;
                        var p=V(s*(.121f+.493f*u),.29f-.348f*u,.89f-.311f*u);
                        m.Bend(p,p+V(s*.136f,.183f,.173f),p+V(s*.316f,.291f,-.315f),
                            .051f,.122f,.021f,plate,blue,11,9,.041f);
                    }
                    for(int j=0;j<6;j++)
                    {
                        var a=V(s*.862f,.429f,-1.86f+.282f*j);
                        m.Bend(a,a+V(s*.268f,-.154f,.079f),a+V(.026f*s,-.584f,.07f),
                            .028f,.124f,.031f,plate,shell,10,9,.08f);
                    }
                }
            }
            Thorax=m.Finish("Vaulted abdomen • interlocked tergites",owned);
            m.Oval(Vector3.zero,V(.538f,.515f,.54f),blue,32,-17,0,.04f);
            m.Oval(V(0,-.108f,.37f),V(.386f,.312f,.228f),meat,28,19);
            m.Oval(V(0,-.141f,.425f),V(.337f,.248f,.22f),pit,24,23);
            m.Oval(V(0,-.192f,.421f),V(.152f,.095f,.229f),C(.51f,.023f,.002f,.095f),20);
            for(int k=0;k<3;k++)
                m.Oval(V(0,.415f-k*.067f,.301f+k*.062f),V(.202f-k*.045f,.137f,.139f),plate,18,25);
            var random=new System.Random(222);
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                m.Oval(V(s*.258f,.186f,.221f),V(.292f,.334f,.298f),shell,26,0,s*-27,.049f);
                m.Bend(V(s*.045f,.305f,.498f),V(s*.321f,.63f,.387f),V(s*.574f,.303f,-.211f),.048f,.153f,.008f,plate,blue,14,12,.071f);
                for(int i=0;i<4;i++)
                {
                    float x=new[]{.146f,.278f,.377f,.45f}[i], y=new[]{.216f,.264f,.199f,.099f}[i];
                    float r=new[]{.077f,.053f,.051f,.041f}[i],z=.543f-x*x*.78f;
                    var p=V(s*x,y,z);
                    m.Oval(p,V(r*1.51f,r*1.39f,r*1.45f),pit,18);
                    m.Oval(p+V(.009f*s,.011f,r*.82f),V(r,r*.82f,r),C(.013f,.001f,.001f),20);
                    m.Oval(p+V(.014f*s,-.003f,r*1.671f),V(r*.78f,r*.37f,r*.24f),i==0?eye:pore,16,0,s*22);
                    m.Oval(p+V(.003f*s,.014f,r*1.94f),V(r*.262f,r*.27f,r*.087f),eye,10);
                    m.Bend(p+V(-s*r*1.16f,-.014f,r*1.42f),p+V(s*r*.67f,r*1.36f,r*2.05f),
                        p+V(s*r*1.5f,r*.69f,r*.44f),.021f,.058f,.036f,shell,plate,9,9);
                }
                for(int i=0;i<5;i++)
                {
                    float k=i*.044f;
                    m.Bend(V(s*(.046f+.036f*i),.09f,.593f-.006f*i),V(s*(.473f+.031f*i),.145f+k,.473f-.028f*i),
                        V(s*(.373f+.034f*i),-.314f+.016f*i,.45f-.042f*i),.019f,.064f,.016f,meat,shell,13,9,.1f);
                }
                for(int i=0;i<(young?0:24);i++)
                {
                    float u=(float)random.NextDouble(),r=.012f+.021f*(float)random.NextDouble();
                    m.Oval(V(s*(.354f+(float)random.NextDouble()*.107f),.11f-.286f*u,.421f),
                        V(r,r*1.35f,r),i%5==1?meat:plate,8);
                }
                for(int i=0;i<9;i++)
                {
                    float u=i/8f;
                    var a=V(s*(.018f+.303f*u),.093f-u*u*.18f,.61f-.123f*u*u);
                    m.Bend(a,a+V(.017f*s,-.066f,.103f),a+V(-.046f*s,-.113f-.132f*Abs(Sin(17*u)),.037f),.029f,.021f,.001f,meat,bone,9,7);
                    var lower=V(s*u*.306f,-.382f+.104f*u*u,.568f-u*u*.109f);
                    m.Bend(lower,lower+V(.019f*s,.062f,.136f),lower+V(-s*.041f,.071f+.132f*Abs(Cos(9*u)),.085f),
                        .028f,.018f,.001f,plate,bone,8,7);
                    m.Oval(lower,V(.046f,.057f,.061f),meat,10);
                }
                for(int i=0;i<3;i++)
                {
                    float t=i*.094f;
                    m.Bend(V(.468f*s,.045f-t,.201f),V(.692f*s,-.152f-t,.17f),V(.47f*s,-.38f-t,.395f),.084f,.091f,.002f,plate,blue,10,9,.11f);
                }
            }
            if(!young)
            {
                // Fold the cheeks over the gums. Vary the two sides so that
                // the head remains readable when only the eyes catch the light.
                for(int s=-1;s<=1;s+=2)
                {
                    for(int k=0;k<7;k++)
                    {
                        float u=k/6f;
                        var brow=V(s*(.071f+.056f*k),.319f-.083f*u,.474f-.193f*u*u);
                        m.Bend(brow,brow+V(s*.094f,.214f,.028f),V(s*(.174f+.403f*u),.376f+.086f*Cos(4*u),-.032f),
                            .026f,.074f,.016f,plate,shell,12,9,.102f);
                        var lower=V(s*(.063f+.043f*k),-.401f+.098f*u,.492f-.02f*u);
                        m.Bend(lower,lower+V(s*.177f,-.118f,.084f),V(.471f*s,-.168f+.175f*u,.174f),
                            .027f,.062f,.011f,meat,blue,11,8,.09f);
                    }
                    for(int i=0;i<11;i++)
                    {
                        float u=i/10f;
                        var a=V(s*(.012f+.262f*u),.045f-.061f*u,.55f-.033f*u);
                        m.Bend(a,a+V(0,-.061f,.069f),a+V(-.023f*s,-.124f-.052f*Sin(5*i+s),.058f),
                            .016f,.011f,.001f,shell,bone,6,6);
                    }
                }
            }
            Skull=m.Finish("Eight ember ocelli • serrated palate",owned);
            m.Oval(Vector3.zero,V(.116f,.206f,.155f),plate,20,17);
            m.Bend(V(0,-.038f,.03f),V(.18f,-.537f,.411f),V(-.234f,-.439f,.498f),.116f,.109f,.001f,plate,bone,18,12,.047f);
            for(int n=0;n<5;n++)
            {
                var p=V(-.004f,-.258f-.029f*n,.24f+.039f*n);
                m.Bend(p,p+V(-.054f,.018f,.029f),p+V(-.116f,.067f,.051f),.024f,.014f,.001f,meat,bone,5,7);
            }
            Jaw=m.Finish("Grasping chelicera",owned);
            // All axial parts use local Y as their length axis.
            m.Bend(Vector3.zero,V(0,.5f,.068f),Vector3.up,.158f,.23f,.118f,shell,blue,18,14,.066f);
            for(int i=0;i<4;i++)m.Oval(V(0,.161f+.198f*i,.048f),V(.194f-i*.011f,.14f,.203f-i*.012f),plate,14,13);
            m.Oval(Vector3.up,V(.159f,.165f,.155f),blue,18);
            m.Oval(V(0,1,.112f),V(.081f,.072f,.062f),pore,12);
            if(!young)for(int i=0;i<5;i++)
            {
                float t=i*.145f+.101f;
                m.Bend(V(-.142f,t,.116f),V(0,t+.086f,.301f),V(.142f,t,.116f),
                    .014f,.033f,.014f,shell,bone,8,6);
            }
            Thigh=m.Finish("Armoured femur",owned);
            m.Bend(Vector3.zero,V(0,.5f,-.152f),Vector3.up,.144f,.083f,.006f,blue,bone,18,14,.071f);
            for(int i=0;i<5;i++)
            {
                var t=V(0,.048f+.115f*i,.024f-.021f*i);
                m.Bend(t,t+V(0,.07f,.114f),t+V(0,.175f,.107f),.065f,.042f,.001f,plate,shell,6,7);
            }
            Shank=m.Finish("Scythe tarsus",owned);
            m.Bend(Vector3.zero,V(0,.49f,.115f),Vector3.up,.332f,.23f,.322f,meat,plate,24,18,.15f);
            for(int i=0;i<6;i++)m.Oval(V(0,.1f+.14f*i,-.067f),V(.309f,.128f,.255f),blue,18,11);
            Neck=m.Finish("Branching throat",owned);
        }
    }

    internal sealed class BroodMother
    {
        public readonly Transform Root,Chest;
        public readonly Transform[] Heads;
        readonly Transform[] jaws,necks,hips=new Transform[8],legs=new Transform[8];
        readonly Vector3[] feet=new Vector3[8],from=new Vector3[8],to=new Vector3[8];
        readonly float[] swing=new float[8];
        readonly bool small;
        bool planted;
        float beat,lastPhase;
        public BroodMother(Transform stage,BroodShell skin,bool young)
        {
            small=young;
            Root=Node(young?"Hatchling":"The Sundered Mother",stage,Vector3.zero);
            Transform Part(Mesh m,Transform t)=>Place(m,skin.Chitin,t,Vector3.zero,!young).transform;
            Chest=Part(skin.Thorax,Root);
            Heads=new Transform[young?1:3];jaws=new Transform[Heads.Length*2];necks=new Transform[Heads.Length];
            for(int i=0;i<Heads.Length;i++)
            {
                necks[i]=Part(skin.Neck,Root);Heads[i]=Part(skin.Skull,Root);
                for(int j=0;j<2;j++)jaws[2*i+j]=Part(skin.Jaw,Heads[i]);
            }
            for(int i=0;i<8;i++){hips[i]=Part(skin.Thigh,Root);legs[i]=Part(skin.Shank,Root);}
            Root.gameObject.SetActive(false);
        }
        public void Spawn(Vector3 p)
        {
            planted=false;beat=lastPhase=0;
            Root.gameObject.SetActive(true);Root.position=p;Root.rotation=Quaternion.Euler(0,180,0);
            Pose(0,0,0,0,0,0,0,Vector3.zero);
        }
        static void Link(Transform part,Vector3 a,Vector3 b,float width)
        {
            var d=b-a;part.localPosition=a;
            part.localRotation=Quaternion.FromToRotation(Vector3.up,d.normalized);
            part.localScale=V(width,Max(.001f,d.magnitude),width);
        }
        public void Pose(float dt,float time,float growth,float rise,float fall,float bite,float charge,Vector3 velocity)
        {
            float size=small?.38f:1.4f+.53f*growth;
            Root.localScale=Vector3.one*size;
            float speed=velocity.magnitude;
            beat+=dt*(.66f+speed/(size*2.13f));
            float breath=Sin(time*3.72f);
            var core=V(.062f*Sin(beat*PI*2),1.10f+growth*.16f+.061f*breath+.064f*Sin(beat*PI*4)-.916f*fall+.226f*charge,.32f*bite);
            Chest.localPosition=core;
            Chest.localRotation=Quaternion.Euler(-5-12*charge+10*bite-38*fall,5*Sin(beat*2*PI),4*Sin(beat*2*PI)+48*fall);
            for(int i=0;i<Heads.Length;i++)
            {
                float side=i==0?0:i==1?-1:1;
                float factor=i==0?1:SmoothStep(0,1,InverseLerp(.13f,.93f,growth));
                if(Heads[i].gameObject.activeSelf!=(factor>.02f))
                {Heads[i].gameObject.SetActive(factor>.02f);necks[i].gameObject.SetActive(factor>.02f);}
                if(factor<=.02f)continue;
                float pulse=Sin(time*3.09f+side*1.91f);
                Vector3 start=core+V(side*.41f,0,.413f);
                var q=core+V(side*(1.32f+.114f*pulse)+.045f*breath,.207f+.075f*pulse+growth*(i==0?.93f:.15f)+charge*.19f-bite*.34f-.361f*fall,1.144f+.24f*growth+.273f*bite);
                var head=Heads[i];head.localPosition=Vector3.Lerp(start,q,factor);
                head.localRotation=Quaternion.Euler(9+6*pulse-14*charge+31*fall,-side*20+5*breath,side*9+4*pulse+42*fall);
                head.localScale=Vector3.one*factor*(i==0?1.15f:.96f);
                Link(necks[i],start,head.localPosition,factor);
                for(int j=0;j<2;j++)
                {
                    int s=j==0?-1:1;
                    var jaw=jaws[2*i+j];jaw.localPosition=V(.355f*s,-.138f,.441f);
                    jaw.localScale=V(s,1,1);
                    jaw.localRotation=Quaternion.Euler(-13+8*pulse+19*bite,0,s*(7+26*charge-17*bite+5*pulse));
                }
            }
            for(int i=0;i<8;i++)
            {
                int j=i/2,side=i%2==0?-1:1;
                var hip=core+V(side*.54f,.026f,.59f-j*.425f);
                var reach=V(side*(j==0||j==3?1.94f:2.56f),.008f,2.44f-j*1.635f);
                float lane=((j+i%2)&1)*.5f;
                float phase=Repeat(beat+lane,1);
                var anchor=Root.TransformPoint(reach);
                if(!planted){feet[i]=from[i]=to[i]=anchor;swing[i]=1;}
                if(phase<Repeat(lastPhase+lane,1)||Vector3.Distance(feet[i],anchor)>1.13f*size)
                {
                    if(swing[i]>=.95f)
                    {
                        from[i]=feet[i];to[i]=anchor+velocity*(.29f/(.66f+speed/(size*2.13f)));
                        swing[i]=0;
                    }
                }
                swing[i]=Min(1,swing[i]+dt*(1.75f+speed/size*1.35f));
                float t=swing[i];feet[i]=Vector3.Lerp(from[i],to[i],SmoothStep(0,1,t));
                Vector3 foot=Root.InverseTransformPoint(feet[i]);
                foot.y=.015f+Sin(PI*t)*(.12f+Min(.42f,speed*.132f));
                foot=Vector3.Lerp(foot,reach,1-rise);
                foot=Vector3.Lerp(foot,reach*.57f+Vector3.up*.42f,fall);
                var knee=MonsterPresentation.SolveJoint(hip,foot,V(side*.76f,1.56f,reach.z*.26f),1.87f,2.54f);
                knee=Vector3.Lerp(knee,reach*.86f+Vector3.up*.48f,fall);
                Link(hips[i],hip,knee,1.16f);Link(legs[i],knee,foot,1.36f);
            }
            lastPhase=beat;planted=rise>=.99f;
        }
    }
}
