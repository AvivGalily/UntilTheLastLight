using UnityEngine;
using UnityEngine.AI;

namespace Game
{
    public sealed partial class CryptSkeleton
    {
        public Light fireCharge;
        public AudioClip fireCastClip;
        public bool FirePhase=>boss&&Alive&&Health<=4&&Phase==SkeletonPhase.Hunting;
        public float FireCooldown=>fireCooldown;
        public float FireWarning{get;private set;}
        public int FireballsFired{get;private set;}
        public Vector3 FireOrigin=>rig.head.TransformPoint(new Vector3(0,-.035f,.32f));
        public float RecoilPose=>recoilRemaining>0?Mathf.Clamp01(recoilRemaining/.30f)*Mathf.Sin(Mathf.Clamp01((RecoilSeconds-recoilRemaining)/.08f)*Mathf.PI*.5f):0;
        const float RecoilSeconds=.44f,RecoilDistance=.9f;
        float recoilRemaining,fireCooldown;
        Vector3 recoilDirection;
        bool recoilBlocked;

        static float NextFireDelay()=>Random.Range(2f,4f);
        void RestoreCombat(SkeletonSave state)
        {
            recoilRemaining=FireWarning=0;recoilBlocked=false;FireballsFired=0;
            fireCooldown=FirePhase?(state.fireCooldown>0?state.fireCooldown:NextFireDelay()):0;
        }
        void BeginRecoil(Vector3 origin)
        {
            recoilDirection=Vector3.ProjectOnPlane(transform.position-origin,Vector3.up).normalized;
            if(recoilDirection.sqrMagnitude<.01f)recoilDirection=-transform.forward;
            recoilRemaining=stagger=RecoilSeconds;recoilBlocked=false;speed=ActualSpeed=0;planning=0;FireWarning=0;
        }
        void Recoil(float dt,GameSession game)
        {
            float before=1-recoilRemaining/RecoilSeconds;
            recoilRemaining=Mathf.Max(0,recoilRemaining-dt);float after=1-recoilRemaining/RecoilSeconds;
            float step=RecoilDistance*(after*(2-after)-before*(2-before));
            if(recoilBlocked)return;
            if(!NavMesh.SamplePosition(transform.position,out var start,.6f,NavMesh.AllAreas)){recoilBlocked=true;return;}
            Vector3 from=start.position,next=from+recoilDirection*step;
            // Keep the recoil on the walkable floor and sweep the body's radius.
            // Clamping at the wall avoids both teleporting through it and a snap back.
            if(NavMesh.Raycast(from,next,out var edge,NavMesh.AllAreas)){next=edge.position;recoilBlocked=true;}
            Vector3 delta=next-from;float distance=delta.magnitude;
            if(distance>.00001f&&Physics.SphereCast(from+Vector3.up*.9f,.46f,delta.normalized,out var hit,distance,game.SolidMask,QueryTriggerInteraction.Ignore))
            {next=from+delta.normalized*Mathf.Max(0,hit.distance-.025f);recoilBlocked=true;}
            if(NavMesh.SamplePosition(next,out var floor,.12f,NavMesh.AllAreas)&&floor.position.y< -2)
            {
                next=floor.position;
                if(Physics.Raycast(next+Vector3.up*.6f,Vector3.down,out var ground,1.2f,game.SolidMask,QueryTriggerInteraction.Ignore))next.y=ground.point.y;
                transform.position=next;
            }
            else recoilBlocked=true;
        }
        void SimulateFire(float dt,GameSession game,bool recoiling)
        {
            FireWarning=0;if(!FirePhase)return;
            fireCooldown=Mathf.Max(0,fireCooldown-dt);
            Vector3 target=game.player.transform.position+Vector3.up*1.1f;
            if(!CemeteryLayout.Underground(target)||Vector3.Distance(FireOrigin,target)>28||stagger>0||recoiling||!game.Protection.Clear(FireOrigin,target))return;
            FireWarning=Mathf.Clamp01(1-fireCooldown/.65f);
            if(fireCooldown>0)return;
            if(encounter.LaunchFireball(FireOrigin,target))
            {
                FireballsFired++;fireCooldown=NextFireDelay();FireWarning=0;
                if(voice&&fireCastClip)voice.PlayOneShot(fireCastClip,.65f);
            }
        }
    }
}
