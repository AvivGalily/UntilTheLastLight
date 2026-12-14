using UnityEngine;
using static UnityEngine.Mathf;

namespace Game
{
    public sealed partial class NightCircle
    {
        // The crypt uses paths through tunnels. Only bring its art and audio
        // into the clearing. Its agents, loot and save state stay in the crypt.
        sealed class Risen
        {
            public SkeletonPresentation rig;
            public Transform Root=>rig.transform;
            public int hp;
            public float age,gait,swing,broken;
            public bool Exposed=>hp>0&&age>=.68f;
            public Vector3 Chest=>Root.position+Vector3.up*1.42f;
        }
        readonly Risen[] guards=new Risen[2];
        public int SkeletonsRaised{get;private set;}
        public Vector3? SkeletonTarget
        {
            get
            {
                foreach(var s in guards)if(s!=null&&s.Exposed&&s.age>=1)return s.Chest;
                return null;
            }
        }
        void BuildGuards()
        {
            var original=g.cemetery.skeletons[0].rig;
            for(int i=0;i<guards.Length;i++)
            {
                var rig=Object.Instantiate(original,stage,false);
                rig.name="Watch skeleton "+i;
                rig.gameObject.SetActive(false);
                rig.transform.localScale=Vector3.one*1.18f;
                foreach(var r in rig.GetComponentsInChildren<Renderer>(true))
                {
                    r.renderingLayerMask=PlayerPresence.WorldShadowLayer;
                    r.enabled=true;
                }
                guards[i]=new Risen{rig=rig};
            }
        }
        void RaiseGuard()
        {
            foreach(var s in guards)
            {
                if(s.rig.gameObject.activeSelf)continue;
                var dir=Flat(BossPosition-Feet).normalized;
                float side=SkeletonsRaised%2==0?1:-1;
                Vector3 pos=Flat(Feet)+dir*6.48f+Vector3.Cross(dir,Vector3.up)*(side*2.68f);
                pos=Center+Vector3.ClampMagnitude(pos-Center,Boundary-.83f);
                s.Root.SetPositionAndRotation(pos-Vector3.up*2.62f,Quaternion.LookRotation(Flat(Feet-pos)));
                s.age=s.gait=s.swing=s.broken=0;s.hp=2;
                s.rig.Pose(0,0,0,0,0,1,0);
                s.rig.gameObject.SetActive(true);
                world.PlayOneShot(g.cemetery.skeletons[0].riseClip,.61f);
                SkeletonsRaised++;
                break;
            }
        }
        void DamageGuard(int slot,Vector3 hit)
        {
            var s=guards[slot];
            s.hp--;Record.hits++;
            s.swing=-.4f;
            if(s.hp==0)Record.skeletonKills++;else s.rig.Flinch();
            world.PlayOneShot(g.cemetery.skeletons[0].breakClip,s.hp==0?.66f:.29f);
            g.Combat.Contact(g,hit,s.hp==0,true);
        }
        void March(float dt)
        {
            foreach(var s in guards)
            {
                if(!s.rig.gameObject.activeSelf)continue;
                s.age+=dt;
                if(s.hp==0)
                {
                    s.broken+=dt;
                    s.rig.Pose(s.age,s.gait,0,0,0,0,Clamp01(s.broken*1.57f));
                    s.Root.position+=Vector3.down*(dt*2.48f*Ease((s.broken-.66f)/.42f));
                    if(s.broken>1.46f)s.rig.gameObject.SetActive(false);
                    continue;
                }
                var p=Flat(s.Root.position);
                var toward=Flat(Feet-p);
                if(toward.sqrMagnitude>.001f)
                    s.Root.rotation=Quaternion.RotateTowards(s.Root.rotation,Quaternion.LookRotation(toward),310*dt);
                float rise=1-Ease(s.age/.94f);
                float stride=0,attack=0;
                if(rise==0)
                {
                    if(s.swing<0)s.swing=Min(0,s.swing+dt);
                    else if(s.swing==0&&toward.magnitude<1.72f)s.swing=.58f;
                    if(s.swing>0)
                    {
                        s.swing=Max(0,s.swing-dt);
                        attack=Sin(PI*(1-s.swing/.58f)*.78f);
                        if(s.swing==0)
                        {
                            world.PlayOneShot(g.cemetery.skeletons[0].attackClip,.47f);
                            if(toward.magnitude<2.03f&&Vector3.Dot(toward.normalized,s.Root.forward)>.5f)Harm();
                            s.swing=-1.42f;
                        }
                    }
                    else
                    {
                        Vector3 velocity=toward.magnitude>1.29f?toward.normalized*2.86f:Vector3.zero;
                        foreach(var other in guards)
                        {
                            if(other==s||!other.Exposed)continue;
                            var gap=Flat(p-other.Root.position);
                            velocity+=gap.normalized*Max(0,1.09f-gap.magnitude)*4;
                        }
                        p=Center+Vector3.ClampMagnitude(p+velocity*dt-Center,Boundary);
                        stride=velocity.magnitude;
                        s.gait+=dt*stride/1.65f;
                    }
                }
                s.Root.position=p-Vector3.up*(2.62f*rise);
                s.rig.Pose(s.age,s.gait,stride,attack,0,rise,0);
            }
        }
    }
}
