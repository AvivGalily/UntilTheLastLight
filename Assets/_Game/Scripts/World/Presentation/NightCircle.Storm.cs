using UnityEngine;
using static Game.FoundryMesh;
using static UnityEngine.Mathf;

namespace Game
{
    public sealed partial class NightCircle
    {
        const float Radius=1.84f,WarningTime=1.62f;
        sealed class Drop
        {
            public Transform marker,clock,stone;
            public readonly Transform[] shards=new Transform[6];
            public Vector3 point;
            public float elapsed;
            public bool live;
            public void Hide()
            {
                live=false;
                marker.gameObject.SetActive(false);
                stone.gameObject.SetActive(false);
                foreach(var t in shards)t.gameObject.SetActive(false);
            }
        }
        readonly Drop[] drops=new Drop[4];
        float nextRain;
        public bool RockWarning{get;private set;}
        public int Storms{get;private set;}
        public int Impacts{get;private set;}

        void BuildStorm()
        {
            BuildGuards();
            var b=new FoundryMesh();
            var rust=C(1,.014f,.004f,1);
            var light=C(1,.059f,.037f,1);
            b.Lathe(Vector3.zero,rust,72,.012f,Radius,.096f,Radius,.092f,Radius-.104f,.012f,Radius-.11f);
            for(int i=0;i<24;i++)
            {
                var d=Rad(i*PI/12);
                b.Rod(d*(Radius-.12f),d*(Radius-(i%3==0?.48f:.24f))+Vector3.up*.056f,.026f,light,5);
            }
            var perimeter=b.Finish("Rockfall perimeter",owned);
            b.Lathe(Vector3.zero,light,56,.03f,Radius,.072f,Radius,.07f,Radius-.084f,.03f,Radius-.09f);
            var clock=b.Finish("Time to impact",owned);
            var warning=FinishMaterial("Broken ground",owned,-1,2.15f);
            var material=Resources.Load<Material>("Blackpine/WatchStone");
            var stones=new Mesh[drops.Length];
            for(int n=0;n<stones.Length;n++)
            {
                b.Boulder(n,32);
                stones[n]=b.Finish("Fractured granite",owned);
            }
            b.Boulder(12,10);
            var splinter=b.Finish("Rock chip",owned);
            Transform Rock(Mesh mesh,float size)
            {
                var t=Place(mesh,material,stage,Vector3.zero,size>.4f).transform;
                t.localScale=Vector3.one*size;
                return t;
            }
            for(int i=0;i<drops.Length;i++)
            {
                var d=drops[i]=new Drop();
                d.marker=Place(perimeter,warning,stage,Vector3.zero,false).transform;
                d.clock=Place(clock,warning,d.marker,Vector3.zero,false).transform;
                d.stone=Rock(stones[i],1.14f);
                for(int j=0;j<d.shards.Length;j++)d.shards[j]=Rock(splinter,.154f+.038f*j);
            }
        }
        void ClearThreats(bool second)
        {
            foreach(var s in guards){s.hp=0;s.rig.gameObject.SetActive(false);}
            foreach(var d in drops)d.Hide();
            RockWarning=false;
            summonSkeleton=true;
            nextSummon=second?5.6f:2.6f;
            nextRain=second?1.13f:2.03f;
        }
        void StartStorm()
        {
            // Fix targets at the start of the warning so a successful dodge stays safe.
            var origin=Flat(Feet);
            var forward=Flat(BossPosition-origin).normalized;
            var right=Vector3.Cross(Vector3.up,forward)*(Storms%2==0?1:-1);
            int count=State==Phase.Pyre?4:3;
            for(int i=0;i<count;i++)
            {
                var d=drops[i];
                Vector3 offset=i==0?Vector3.zero:i==1?forward*5.81f+right*1.53f:
                    i==2?forward*3.84f-right*3.11f:forward*1.16f+right*4.78f;
                d.point=Center+Vector3.ClampMagnitude(origin+offset-Center,Boundary);
                d.live=true;d.elapsed=-i*.23f;
                d.marker.position=d.point;
            }
            Storms++;
            world.PlayOneShot(g.cemetery.stoneClip,.67f);
            nextRain=State==Phase.Pyre?5.65f:7.46f;
        }
        void Storm(float dt)
        {
            nextRain-=dt;
            if(nextRain<=0)StartStorm();
            RockWarning=false;
            for(int i=0;i<drops.Length;i++)
            {
                var d=drops[i];
                if(!d.live)continue;
                float previous=d.elapsed;
                d.elapsed+=dt;
                if(d.elapsed<0)continue;
                float age=d.elapsed-WarningTime;
                if(age<0)
                {
                    if(previous<=0){d.marker.gameObject.SetActive(true);d.stone.gameObject.SetActive(true);}
                    bool danger=Flat(Feet-d.point).sqrMagnitude<=Radius*Radius;
                    RockWarning|=danger;
                    float t=d.elapsed/WarningTime;
                    d.clock.localScale=V(1-t,1,1-t);
                    bool guarded=Remaining>0&&Flat(d.point-Station(Last)).sqrMagnitude<4.13f*4.13f;
                    float height=Lerp(16,guarded?3.32f:.68f,t*t);
                    d.stone.SetPositionAndRotation(d.point+Vector3.up*height,Quaternion.Euler(187*t,77*i+151*t,143*t));
                    continue;
                }
                if(previous<WarningTime)
                {
                    d.marker.gameObject.SetActive(false);Impacts++;
                    float dist=Flat(Feet-d.point).magnitude;
                    if(dist<=Radius)Harm();
                    bool deflected=Remaining>0&&Flat(d.point-Station(Last)).sqrMagnitude<4.13f*4.13f;
                    d.stone.gameObject.SetActive(!deflected);
                    world.PlayOneShot(breakOut,.12f+.37f*Clamp01(1-dist/7));
                    foreach(var shard in d.shards)shard.gameObject.SetActive(true);
                }
                if(age>1.15f){d.Hide();continue;}
                d.stone.position=d.point+Vector3.up*(.49f+Sin(Min(1,age*3)*PI)*.14f-1.86f*Ease((age-.23f)/.91f));
                for(int j=0;j<d.shards.Length;j++)
                {
                    var shard=d.shards[j];
                    float h=(d.stone.gameObject.activeSelf?.41f:3.26f)+age*(3.1f+j*.53f-10.7f*age);
                    if(h<-.31f){shard.gameObject.SetActive(false);continue;}
                    var offset=Rad(i+2.4f*j)*(.48f+age*(1.47f+j*.29f));
                    shard.SetPositionAndRotation(d.point+offset+Vector3.up*h,Quaternion.Euler(422*age,66*j,231*age));
                }
            }
        }
    }
}
