using UnityEngine;
using UnityEngine.AI;
namespace Game
{
    public enum SkeletonPhase { Dormant, Emerging, Hunting, Broken }
    public sealed partial class CryptSkeleton:MonoBehaviour
    {
        public CemeteryEncounter encounter;
        public SkeletonPresentation rig;
        public Transform visual;
        public Collider hitCollider;
        public bool boss;
        public AudioSource voice;
        public AudioClip riseClip,breakClip,attackClip;
        public SkeletonPhase Phase{get;private set;}
        public int Health{get;private set;}
        public bool Alive=>Health>0;
        public bool CanBeHit=>Alive&&(boss||Phase==SkeletonPhase.Hunting||Phase==SkeletonPhase.Emerging&&phaseTime>.25f);
        public bool Settled=>Phase==SkeletonPhase.Broken&&phaseTime>=1.15f;
        public Vector3 AimPoint=>transform.position+(visual?visual.localPosition:Vector3.zero)+Vector3.up*(boss?1.75f:1.15f);
        public float ActualSpeed{get;private set;}
        public float PhaseTime=>phaseTime;
        public bool Preparing=>Alive&&windup>=0&&!delivered;
        public int Strikes{get;private set;}
        float phaseTime,clock,gait,planning,cooldown,windup=-1,speed,stagger;
        int corner;
        bool delivered;
        NavMeshPath path;
        public void Restore(SkeletonSave state=null)
        {
            state=state??new SkeletonSave{health=boss?8:2};
            Health=state.health;Phase=(SkeletonPhase)state.phase;phaseTime=state.elapsed;
            if(state.phase!=0)transform.SetPositionAndRotation(new Vector3(state.x,state.y,state.z),Quaternion.Euler(0,state.yaw,0));
            clock=gait=planning=stagger=speed=ActualSpeed=0;cooldown=1;windup=-1;Strikes=0;corner=0;delivered=false;
            RestoreCombat(state);
            if(path==null)path=new NavMeshPath();else path.ClearCorners();if(voice)voice.Stop();RefreshPose();
        }
        public SkeletonSave Capture()=>new SkeletonSave{health=Health,phase=(int)Phase,elapsed=phaseTime,x=transform.position.x,y=transform.position.y,z=transform.position.z,yaw=transform.eulerAngles.y,fireCooldown=fireCooldown};
        public void Emerge(Vector3 point)
        {
            Restore();transform.position=point;Phase=SkeletonPhase.Emerging;phaseTime=0;RefreshPose();
            if(voice&&riseClip)voice.PlayOneShot(riseClip,.7f);
        }
        public void Wake(){if(!Alive)return;Phase=SkeletonPhase.Hunting;phaseTime=0;cooldown=1.3f;RefreshPose();}
        public bool Hit(bool shotgun,Vector3? impactOrigin=null)
        {
            if(!CanBeHit)return false;
            if(boss)encounter.WakeBoss();
            if(Health>1)rig.Flinch();
            Health=Mathf.Max(0,Health-(boss?1:shotgun?2:1));stagger=.22f;windup=-1;cooldown=.65f;
            if(boss&&Alive)
            {
                if(shotgun)BeginRecoil(impactOrigin??transform.position+transform.forward*3);
                if(Health<=4&&fireCooldown<=0)fireCooldown=NextFireDelay();
            }
            if(Health==0){Break();if(boss)encounter.BossKilled();}
            else if(voice&&breakClip)voice.PlayOneShot(breakClip,.3f);
            return true;
        }
        public void Break()
        {
            Health=0;Phase=SkeletonPhase.Broken;phaseTime=0;ActualSpeed=speed=0;windup=-1;hitCollider.enabled=false;recoilRemaining=fireCooldown=FireWarning=0;
            if(voice){voice.Stop();if(breakClip)voice.PlayOneShot(breakClip,.7f);}RefreshPose();
        }
        public void SetPaused(bool value){if(!voice)return;if(value)voice.Pause();else voice.UnPause();}
        public void Simulate(float dt,GameSession game)
        {
            if(dt<=0||!game.State.Running)return;
            if(Phase==SkeletonPhase.Dormant){RefreshPose();return;}
            phaseTime+=dt;clock+=dt;ActualSpeed=0;
            if(Phase==SkeletonPhase.Broken){RefreshPose();return;}
            if(Phase==SkeletonPhase.Emerging){if(phaseTime>=1.6f)Wake();RefreshPose();return;}
            stagger=Mathf.Max(0,stagger-dt);cooldown=Mathf.Max(0,cooldown-dt);
            bool recoiling=recoilRemaining>0;
            if(recoiling)Recoil(dt,game);
            Vector3 destination=game.player.transform.position,delta=destination-transform.position;
            float distance=Vector3.ProjectOnPlane(delta,Vector3.up).magnitude;
            if(CemeteryLayout.Underground(destination)&&Mathf.Abs(delta.y)<2&&stagger<=0&&!recoiling)
            {
                if(windup<0&&distance<(boss?2.1f:1.35f)&&cooldown==0&&game.Protection.Clear(AimPoint,destination+Vector3.up)) {windup=0;delivered=false;}
                if(windup<0&&distance>(boss?1.8f:1.05f))Move(dt,destination,game);
                if(delta.sqrMagnitude>.001f){delta.y=0;transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta),1-Mathf.Exp(-dt*9));}
            }
            if(windup>=0)
            {
                windup+=dt;
                if(windup>=.55f&&!delivered)
                {
                    delivered=true;cooldown=boss?1.8f:1.6f;
                    if(voice&&attackClip)voice.PlayOneShot(attackClip,.55f);
                    if(Mathf.Abs(destination.y-transform.position.y)<1.5f&&game.Protection.Clear(AimPoint,destination+Vector3.up))
                    {
                        float reach=boss?2.5f:1.7f;
                        if(game.Combat.Avoid(game,this,distance,reach))stagger=1.1f;
                        else if(distance<reach&&game.ReceiveSkeletonAttack(boss))Strikes++;
                    }
                }
                if(windup>=1.05f)windup=-1;
            }
            SimulateFire(dt,game,recoiling);
            gait=Mathf.Repeat(gait+ActualSpeed*dt/1.65f,1);RefreshPose();
        }
        void Move(float dt,Vector3 destination,GameSession game)
        {
            if(path==null)path=new NavMeshPath();planning-=dt;
            if(planning<=0)
            {
                planning=.35f;corner=1;
                if(!NavMesh.SamplePosition(transform.position,out var a,.6f,NavMesh.AllAreas)||!NavMesh.SamplePosition(destination,out var b,.6f,NavMesh.AllAreas)
                    ||!NavMesh.CalculatePath(a.position,b.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete){path.ClearCorners();return;}
            }
            speed=Mathf.MoveTowards(speed,boss?2.6f:3.25f,dt*8);float remaining=speed*dt,travelled=0;var points=path.corners;
            for(int i=0;i<12&&remaining>.0001f;i++)
            {
                while(corner<points.Length&&(transform.position-points[corner]).sqrMagnitude<.0001f)corner++;
                if(corner>=points.Length)break;
                Vector3 next=Vector3.MoveTowards(transform.position,points[corner],remaining);
                if(!NavMesh.SamplePosition(next,out var surface,.12f,NavMesh.AllAreas))break;
                next=surface.position;Vector3 d=next-transform.position;
                if(next.y> -2||d.magnitude<.00001f||Physics.SphereCast(transform.position+Vector3.up*.9f,boss ? .46f : .26f,d.normalized,out _,d.magnitude,game.SolidMask,QueryTriggerInteraction.Ignore))break;
                travelled+=d.magnitude;remaining-=d.magnitude;transform.position=next;
            }
            ActualSpeed=travelled/dt;
        }
        public void RefreshPose()
        {
            bool emerging=Phase==SkeletonPhase.Emerging,broken=Phase==SkeletonPhase.Broken;
            visual.gameObject.SetActive(boss||Phase!=SkeletonPhase.Dormant);
            float rise=emerging?1-Mathf.SmoothStep(0,1,phaseTime/1.6f):0;
            visual.localPosition=Vector3.down*(rise*1.9f);hitCollider.enabled=CanBeHit;
            if(hitCollider is CapsuleCollider capsule)capsule.center=Vector3.up*(capsule.height*.5f-rise*1.9f);
            float strike=windup>=0?Mathf.Sin(Mathf.Clamp01(windup/1.05f)*Mathf.PI):0;
            float summon=boss&&encounter?encounter.SummonPose:0;
            float recoil=RecoilPose;
            rig.Pose(clock,gait,ActualSpeed,strike,summon,rise,broken?Mathf.Clamp01(phaseTime/1.15f):0,boss?windup:-1,recoil,FireWarning);
            if(fireCharge){fireCharge.enabled=FireWarning>0;fireCharge.intensity=FireWarning*(2.8f+Mathf.Sin(clock*37)*.4f);}
        }
    }
}
