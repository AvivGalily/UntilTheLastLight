using UnityEngine;

namespace Game
{
    // Keep stings on their own voices. Attacks, dialogue and warnings retain priority.
    public sealed class ForestSoundscape
    {
        readonly AudioSource bed,run,trail,impact,foley,bell,wind;
        readonly float windLevel;
        readonly AudioClip step,dodge,bone,flesh,gate;
        readonly AudioClip[] whispers=new AudioClip[3];
        readonly AudioLowPassFilter filter;
        readonly System.Random random;
        float clock,nextWhisper,intensity;
        int last=-1;
        bool finale;
        static AudioClip Load(string id)=>Resources.Load<AudioClip>("Blackpine/"+id);
        public ForestSoundscape(GameSession game)
        {
            random=new System.Random(game.tuning.seed+537);
            var outside=GameObject.Find("Forest wind");
            if(outside&&outside.TryGetComponent<AudioSource>(out var breeze)){wind=breeze;windLevel=breeze.volume;}
            AudioSource Voice(string label,bool spatial=false)
            {
                var node=new GameObject(label);node.transform.SetParent(game.transform,false);
                var source=node.AddComponent<AudioSource>();
                source.playOnAwake=false;source.dopplerLevel=0;source.spatialBlend=spatial?.94f:0;
                source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=2;source.maxDistance=26;
                source.priority=160;
                return source;
            }
            bed=Voice("Forest harmonics");run=Voice("North gate pursuit");
            trail=Voice("Voices in the brush",true);filter=trail.gameObject.AddComponent<AudioLowPassFilter>();
            impact=Voice("Impact texture",true);foley=Voice("Dodge cloth");bell=Voice("Distant gate bell",true);
            bed.loop=run.loop=true;bed.clip=Load("hollow");run.clip=Load("homeward");
            var snarl=Load("snarl");
            foreach(var wolf in game.wolves)if(!wolf.growlClip)wolf.growlClip=snarl;
            step=Load("sidestep");dodge=Load("opening");bone=Load("marrow");flesh=Load("rupture");
            gate=Load("gate");
            for(int i=0;i<3;i++)whispers[i]=Load("whisper"+i);
            Reset();
        }
        public void Reset()
        {
            bed.Stop();run.Stop();trail.Stop();impact.Stop();foley.Stop();bell.Stop();bell.pitch=1;
            if(wind)wind.volume=windLevel;
            clock=bed.volume=run.volume=intensity=0;nextWhisper=13;finale=false;
        }
        public void Lantern(Vector3 p)
        {
            bell.transform.position=p+Vector3.up*2;bell.pitch=1.24f;bell.PlayOneShot(gate,.52f);
        }
        public void Step()=>foley.PlayOneShot(step,.34f);
        public void Dodge()=>foley.PlayOneShot(dodge,.29f);
        public void Impact(Vector3 point,bool skeletal,bool fatal)
        {
            impact.transform.position=point;
            impact.pitch=(fatal?.76f:.93f)+(float)random.NextDouble()*.12f;
            impact.PlayOneShot(skeletal?bone:flesh,fatal?.68f:.47f);
        }
        public void Tick(float dt,GameSession g)
        {
            if(dt<=0||!g.State.Running)return;
            clock+=dt;var eyes=g.player.view.transform;
            bool crypt=g.cemetery&&g.cemetery.Underground;
            bool scripted=g.forestEncounter&&g.forestEncounter.OwnsMonster;
            bool priority=scripted||g.monster.Attack.WindingUp||g.Combat.Incoming;
            bool score=(g.cemetery&&g.cemetery.MusicEngaged)||(g.norton&&g.norton.MusicEngaged);
            float gain=(priority||g.encounters&&g.encounters.Reprieve>0)?.12f:score?.24f:1;
            intensity=Mathf.MoveTowards(intensity,Mathf.Max(g.Dread.Value,g.Combat.Pressure),dt*.75f);
            if(wind)
            {
                float outside=crypt?0:ForestLayout.InBuilding(eyes.position)?.36f:1;
                wind.volume=Mathf.MoveTowards(wind.volume,windLevel*outside*(priority?.3f:1),dt*.5f);
            }
            if(!bed.isPlaying)bed.Play();
            bed.pitch=crypt?.72f:Mathf.Lerp(.89f,1.05f,intensity);
            float target=crypt?.095f:g.IsSafe?.021f:.048f+.114f*intensity;
            bed.volume=Mathf.MoveTowards(bed.volume,target*gain,dt*.34f);
            bool exiting=g.GateOpen&&!crypt;
            if(exiting&&!finale)
            {
                bell.transform.position=ForestLayout.Gate+Vector3.up*5;
                bell.maxDistance=380;bell.minDistance=45;bell.PlayOneShot(gate,.65f);run.Play();finale=true;
            }
            float progress=Mathf.InverseLerp(230,12,Vector3.Distance(eyes.position,ForestLayout.Gate));
            run.volume=Mathf.MoveTowards(run.volume,exiting?gain*(.075f+progress*.18f):0,dt*.48f);
            if(priority||crypt||g.IsSafe||intensity>.68f)
            {
                trail.volume=Mathf.MoveTowards(trail.volume,0,dt*.8f);
                nextWhisper=Mathf.Max(clock+5,nextWhisper);return;
            }
            if(clock<nextWhisper)return;
            float yaw=(random.Next(2)==0?-1:1)*(70+random.Next(67));
            var offset=Quaternion.Euler(0,yaw,0)*g.player.transform.forward*(6+random.Next(7));
            trail.transform.position=eyes.position+offset;
            bool muffled=!g.Protection.Clear(eyes.position,trail.transform.position);
            filter.cutoffFrequency=muffled?850:6200;
            trail.volume=muffled?.12f:.24f;trail.pitch=.72f+(float)random.NextDouble()*.31f;
            last=(last+1+random.Next(2))%whispers.Length;trail.PlayOneShot(whispers[last]);
            nextWhisper=clock+17+random.Next(24);
        }
    }
}
