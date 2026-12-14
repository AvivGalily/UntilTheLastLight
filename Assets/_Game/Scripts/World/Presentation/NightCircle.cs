using UnityEngine;
using static UnityEngine.Mathf;
using static Game.FoundryMesh;

namespace Game
{
    [System.Serializable] public sealed class WatchRecord
    {
        public bool reached,victory;
        public int shots,hits,lights,kills,wounds,skeletonKills,recovered;
        public float seconds;
    }

    public sealed partial class NightCircle
    {
        public enum Phase { Outside, Crossing, Hunt, Split, Pyre, Falling, Won }
        public Phase State{get;private set;}
        public bool Active=>State!=Phase.Outside&&State!=Phase.Won;
        public bool Fighting=>State==Phase.Hunt||State==Phase.Pyre;
        public bool Equipped=>Active&&grip&&grip.gameObject.activeSelf;
        public const int MaxHealth=30,SplitHealth=5;
        public int HP{get;private set;}
        public const int MaxHearts=4;
        const float HeartSeconds=3f;
        public int Hearts{get;private set;}
        public float Recovery{get;private set;}
        public float Remaining{get;private set;}
        const float ShotInterval=.20f,CoolingInterval=1.32f;
        const int SummonLimit=2;
        public float Cooling=>Max(0,delay-ShotInterval);
        public int HatchlingsRaised{get;private set;}
        public int ActiveSummons
        {
            get
            {
                int count=0;
                foreach(var s in guards)if(s!=null&&s.hp>0)count++;
                foreach(int hp in life)if(hp>0)count++;
                return count;
            }
        }
        public int Last{get;private set;}
        public float Fade{get;private set;}
        public float Age{get;private set;}
        public int Nearby{get;private set;}
        // Each circuit visits all eight posts. Adjacent legs, diagonals and
        // crossings use the same index for the HUD, markers and interaction.
        static readonly int[] Circuit={0,1,5,4,2,6,7,3};
        public const float RingRadius=15.5f,Boundary=RingRadius+3.4f,RelayRadius=3.35f;
        const float Expansion=RingRadius-11.28f;
        int routeSign=1;
        public int Suggested=>NextStation(Record.lights,routeSign);
        public static int NextStation(int activations,int sign)
        {
            int index=activations%Circuit.Length;
            return (8+sign*Circuit[index])%8;
        }
        public bool NeedsCenter{get;private set;}
        public Vector3 Waypoint=>NeedsCenter?Center:Station(Suggested);
        public bool CanLight=>Fighting&&Remaining<=0&&!NeedsCenter&&Nearby==Suggested;
        public int Crossings{get;private set;}
        public bool Guiding=>Fighting&&Remaining<=1.45f;
        public bool Safe=>Remaining>0&&Last>=0&&(Feet-Station(Last)).sqrMagnitude<=4.13f*4.13f;
        public bool Warning=>Fighting&&!Safe&&(stopped>1.56f||wind>0);
        public bool Casting=>Fighting&&fire<.86f;
        public Vector3 BossPosition=>mother.Root.position;
        public Vector3 Target=>mother.Chest.position;
        public WatchRecord Record{get;private set;}=new WatchRecord();
        public static Vector3 Station(int i)=>Center+Rad(PI+.117f+i*PI/4)*RingRadius;
        readonly GameSession g;
        readonly int[] life=new int[3];
        readonly float[] nips=new float[3];
        sealed class Flare { public Transform body;public Vector3 speed;public float age; }
        Vector3 Feet=>g.player.transform.position;
        Vector3 Eyes=>g.player.view.transform.position;
        Vector3 oldSpot,travel,biteTarget;
        float timer,delay,stopped,grace,wind,fire,nextSummon,recoil,hurt,charge,growth,stepSound;
        int chain;
        bool onStage,summonSkeleton;
        static float Ease(float t)=>SmoothStep(0,1,Clamp01(t));
        static Vector3 Flat(Vector3 v){v.y=0;return v;}
        void Change(Phase next){State=next;Age=0;g.hud.Invalidate();}
        public void Reset()
        {
            if(stage)
            {
                stage.gameObject.SetActive(false);grip.gameObject.SetActive(false);
                g.player.view.fieldOfView=g.player.fieldOfView;
                g.player.hand.gameObject.SetActive(true);
                g.player.handLight.gameObject.SetActive(true);g.RefreshFlashlightVisual();
                g.presence.flashlightGrip.gameObject.SetActive(true);
            }
            onStage=false;State=Phase.Outside;Record=new WatchRecord();
            Fade=0;
        }
        public void Restore(WatchRecord data,bool completed)
        {
            if(completed&&data!=null&&data.victory){Record=data;State=Phase.Won;return;}
            // Completed pre-arena checkpoints get the new ending on Continue.
            if((completed||data!=null&&data.reached)&&g.GateOpen)
            {
                g.Completed=false;g.State.Set(ScreenMode.Playing);Begin(true);
            }
        }
        public void Begin(bool retry=false)
        {
            if(State!=Phase.Outside||!g.State.Running||!g.GateOpen||g.Completed)return;
            Build();stage.gameObject.SetActive(true);
            g.monster.Disappear();g.foley.StopMovementAudio();g.damage.ResetFeedback();g.Combat.Reset();g.Sound.Reset();
            g.horrorAudio.ResetSequence(g.tuning.seed);
            g.axe.ResetCombat();g.shotgun.ResetCombat();
            g.axe.heldModel.gameObject.SetActive(false);g.shotgun.heldModel.gameObject.SetActive(false);
            g.flashlightVisual.enabled=false;
            g.player.handLight.gameObject.SetActive(false);g.presence.flashlightGrip.gameObject.SetActive(false);
            g.player.hand.gameObject.SetActive(false);
            g.presence.ResetPresence();g.player.view.fieldOfView=63;
            Record=new WatchRecord{reached=true};
            Change(Phase.Crossing);
            if(!retry)g.SaveCheckpoint("watch_checkpoint");
            onStage=false;
            HP=MaxHealth;Hearts=MaxHearts;Recovery=Remaining=Fade=timer=stopped=delay=wind=recoil=hurt=charge=growth=stepSound=0;
            Storms=Impacts=SkeletonsRaised=HatchlingsRaised=0;ClearThreats(false);
            grace=1;fire=3.7f;chain=0;Last=Nearby=-1;
            routeSign=retry?-routeSign:1;NeedsCenter=false;Crossings=0;
            travel=Vector3.zero;
            foreach(var p in flares){p.body.gameObject.SetActive(false);p.age=0;}
            foreach(var d in debris)d.gameObject.SetActive(false);
            for(int i=0;i<life.Length;i++){life[i]=0;nips[i]=0;brood[i].Root.gameObject.SetActive(false);}
            pickup.gameObject.SetActive(true);grip.gameObject.SetActive(false);flash.intensity=breach.intensity=0;breach.transform.localPosition=V(0,.55f,-1.21f);
            mother.Spawn(Center);mother.Root.position=Center-Vector3.up*5;
            shell.Chitin.SetFloat("_Hot",0);shell.Chitin.SetFloat("_Power",2.25f);
            score.pitch=.79f;score.Play();world.PlayOneShot(arrival,.52f);
            g.Notify("",0);
            SetLamps();GuideRoute();Opening(0);
            if(retry)EnterHunt();
        }
        void EnterStage()
        {
            if(onStage)return;
            onStage=true;g.player.Teleport(Center+V(0,0,-14.22f-Expansion),0);
            g.atmosphere.ResetSequence(g.tuning.seed, Eyes);
            g.Dread.Reset();g.player.view.fieldOfView=59;
        }
        void EnterHunt()
        {
            EnterStage();
            pickup.gameObject.SetActive(false);prop.gameObject.SetActive(true);g.player.hand.gameObject.SetActive(true);grip.gameObject.SetActive(true);
            Fade=breach.intensity=0;
            foreach(var d in debris)d.gameObject.SetActive(false);
            g.player.Teleport(Center+V(0,.02f,-10.56f-Expansion),0);
            g.player.view.transform.localPosition=Vector3.up*g.tuning.player.standingHeight;
            g.player.view.fieldOfView=g.player.fieldOfView;
            g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,false,.02f);
            mother.Spawn(Center+Vector3.forward*2.04f);
            oldSpot=Feet;Change(Phase.Hunt);FindLamp();SetLamps();GuideRoute();Hold(1);Physics.SyncTransforms();
        }
        void Hold(float amount)
        {
            grip.localPosition=gripRest+V(-.04f,-.52f,-.19f)*(1-amount)+V(.003f*Sin(timer*2),.005f*Sin(timer*2.8f),-.062f*recoil);
            grip.localRotation=gripRotation*Quaternion.Euler(39*(1-amount)-recoil*6,0,(1-amount)*-28);
            flash.intensity=Max(0,(recoil-.58f)*14);
        }
        void Opening(float dt)
        {
            float t=Age;var camera=g.player.view;var eye=camera.transform;
            bool Passed(float mark)=>t>=mark&&t-dt<mark;
            if(t<1.5f)
            {
                float u=Ease(t/1.62f);
                var p=ForestLayout.Gate+V(-2.39f*(1-u),0,Lerp(-4.73f,2.93f,u));
                g.player.Teleport(p,0);
                eye.localPosition=V(0,1.64f+.026f*Sin(t*12),0);
                eye.LookAt(ForestLayout.Gate+V(.21f,1.54f,3.4f));
                Fade=Ease((t-1.07f)/.43f);return;
            }
            EnterStage();Fade=1-Ease((t-1.5f)/.48f);
            float stoop=Ease((t-1.5f)/1.48f)-Ease((t-3.12f)/1.46f);
            float reach=Ease((t-3.1f)/1.09f),look=Ease((t-3.23f)/1.36f);
            float impact=Sin(t*59)*.049f*Clamp01(1-Abs(t-5.56f)/.78f);
            eye.localPosition=V(.028f*stoop,1.68f-.53f*stoop+impact,.69f*stoop);
            var pickupPoint=Center+V(0,.72f,-12.95f-Expansion);
            eye.LookAt(Vector3.Lerp(pickupPoint,Center+V(0,1.56f,2),look));
            camera.fieldOfView=Lerp(52,67,look);
            if(Passed(3.24f))world.PlayOneShot(relay,.88f);
            if(Passed(4.68f)){voice.pitch=.59f;voice.PlayOneShot(growl,.86f);}
            if(Passed(5.22f))world.PlayOneShot(breakOut,.85f);
            if(t>=2.54f)
            {
                g.player.hand.gameObject.SetActive(true);grip.gameObject.SetActive(true);
                Hold(1);
                // The grip meets the prop on the case before either moves.
                var pose=Quaternion.Slerp(pickup.rotation,grip.rotation,reach);
                var center=Vector3.Lerp(pickupPoint,prop.position,reach)+Vector3.up*(.162f*Sin(PI*reach));
                grip.rotation=pose;
                grip.position=center-pose*prop.localPosition;
                bool carried=t>=3.10f;
                pickup.gameObject.SetActive(!carried);prop.gameObject.SetActive(carried);
                if(!carried)
                {
                    float reachIn=1-Ease((t-2.54f)/.56f);
                    grip.position+=eye.TransformVector(V(.48f,-.55f,-.44f))*reachIn;
                }
            }
            float rise=Ease((t-5.05f)/1.51f);
            camera.fieldOfView-=17*Sin(PI*Clamp01((t-4.74f)/2.83f));
            mother.Root.position=Center+V(0,-4.85f*(1-rise)+.56f*Sin(rise*PI),2.04f);
            mother.Pose(dt,t,0,rise,0,0,Sin(rise*PI),Vector3.zero);
            breach.intensity=48*Sin(PI*rise);
            Burst(t-5.26f,Center+Vector3.forward*2);
            if(t>=7.57f)EnterHunt();
        }
        void Burst(float time,Vector3 p)
        {
            for(int i=0;i<debris.Length;i++)
            {
                float t=time-.023f*(i%9);
                var part=debris[i];float y=t*(5.5f+i%8*.89f)-9.8f*t*t;
                bool up=t>0&&y>0;
                part.gameObject.SetActive(up);
                if(!up)continue;
                part.position=p+Rad(i*2.4f)*(1+t*(2+i%5)) +Vector3.up*y;
                part.localRotation=Quaternion.Euler(277*t,42*i,392*t);
            }
        }
        public void Tick(float dt,Vector2 move,Vector2 look,bool run,bool dodge,bool use,bool shoot,bool skip)
        {
            if(!Active||dt<=0||!g.State.Running)return;
            g.CountWatchTime(dt);Age+=dt;timer+=dt;
            if(State==Phase.Crossing){if(skip&&Age>.56f)EnterHunt();else Opening(dt);return;}
            g.damage.Simulate(dt);g.Combat.Tick(dt);
            recoil=MoveTowards(recoil,0,dt*7);hurt=MoveTowards(hurt,0,dt*4);
            if(!Fighting)
            {
                Transition(dt);Hold(1);return;
            }
            Record.seconds+=dt;
            if(dodge&&g.player.BeginDodge(move))g.Sound.Step();
            g.player.Simulate(g.tuning.player,move,look,run,false,dt);
            var offset=Flat(Feet-Center);
            if(offset.magnitude>Boundary)g.player.controller.Move(Vector3.ClampMagnitude(offset,Boundary)-offset);
            g.foley.Simulate(dt,g);g.presence.Simulate(dt,g.player);
            if(Remaining>0)
            {
                // A creature may already be mid-swing when the five seconds
                // expire. Allow a first step out, without cancelling its attack.
                if(Remaining<=dt+.0001f&&Safe)grace=Max(grace,.85f+dt);
                Remaining=Max(0,Remaining-dt);
                if(Remaining<.0001f){Remaining=0;SetLamps();world.PlayOneShot(relay,.52f);}
                else bulbs[Last].intensity=24+3*Sin(timer*6)+(Remaining<1?9*Sin(timer*26):0);
            }
            FindLamp();if(use)TryLamp();
            GuideRoute();
            if(State==Phase.Pyre&&Hearts<MaxHearts)
            {
                // Keep partial progress on leaving a ward. Only an actual hit
                // restarts the timer, so blocked attacks do not delay healing.
                Recovery+=dt*(Safe?2f:1f)/HeartSeconds;
                int earned=FloorToInt(Recovery+.00001f);
                if(earned>0)
                {
                    Recovery=Max(0,Recovery-earned);
                    RestoreHearts(earned);
                }
            }
            if(Flat(Feet-oldSpot).sqrMagnitude>1.95f*1.95f){oldSpot=Feet;stopped=0;}else stopped+=dt;
            grace=Max(0,grace-dt);
            // Keep the fraction of a frame left on a held shot. Releasing
            // the trigger or stalling a frame cannot bank a burst.
            if(delay>0)delay-=dt;
            if(shoot&&delay<=0)Shoot();
            else delay=Max(0,delay);
            Hold(1);
            if(!Fighting)return;
            Hunt(dt);
            if(!g.State.Running)return;
            Young(dt);Projectiles(dt);
            if(g.State.Running){March(dt);Storm(dt);}
        }
        void SetLamps()
        {
            for(int i=0;i<lamps.Length;i++)
            {
                bool live=Last==i&&Remaining>0;
                bulbs[i].enabled=live;rings[i].gameObject.SetActive(live);
                lamps[i].sharedMaterial=live?lanterns.On:i==Suggested&&!NeedsCenter?lanterns.Ready:lanterns.Spent;
            }
        }
        void FindLamp()
        {
            if(NeedsCenter&&Flat(Feet-Center).sqrMagnitude<=RelayRadius*RelayRadius)
            {
                NeedsCenter=false;Crossings++;SetLamps();
                world.PlayOneShot(relay,.86f);
            }
            float best=999;Nearby=-1;
            for(int i=0;i<8;i++)
            {
                var d=Flat(Feet-Station(i)).sqrMagnitude;
                if(d<best&&d<3.29f*3.29f){best=d;Nearby=i;}
                if(d<.46f*.46f)
                {
                    var direction=Flat(Feet-Station(i));
                    if(direction.sqrMagnitude<.00001f)direction=Vector3.forward;
                    g.player.controller.Move(direction.normalized*(.46f-Sqrt(d)));
                }
            }
        }
        bool TryLamp()
        {
            if(!CanLight)return false;
            Last=Nearby;Remaining=5;Record.lights++;
            NeedsCenter=Abs(Suggested-Last)==4;
            SetLamps();g.Sound.Lantern(Station(Last));world.PlayOneShot(relay,.73f);
            FindLamp();
            return true;
        }
        void Hunt(float dt)
        {
            bool second=State==Phase.Pyre;
            var boss=mother.Root;
            var toward=Flat(Feet-boss.position);
            float dist=toward.magnitude;
            var dir=toward.normalized;
            // Pursuit and strikes depend on distance, even inside a lit post.
            // The ward absorbs harm on the player without repelling the creatures.
            Vector3 desired=stopped>3.1f?dir*5.45f:
                dir*(second?2.72f:2.25f)+Vector3.Cross(dir,Vector3.up)*Sin(timer*1.43f)*.94f;
            if(dist<(second?7.27f:5.54f))desired=Vector3.zero;
            // Circle a player running directly at the face instead of being
            // pushed backwards along the full diameter of the clearing.
            var stride=g.player.transform.TransformDirection(g.player.LocalTravelDirection);
            if(dist<10.6f&&Vector3.Dot(stride,dir)<-.48f)
            {
                var side=Vector3.Cross(stride,Vector3.up);
                desired=side*(Vector3.Dot(side,dir)>0?-4.1f:4.1f);
            }
            var facing=wind>0?Flat(biteTarget-boss.position):toward;
            if(facing.sqrMagnitude>.0025f)boss.rotation=Quaternion.RotateTowards(boss.rotation,Quaternion.LookRotation(facing),dt*175);
            const float biteTime=1.12f;
            float reach=second?7.81f:6.09f;
            if(dist<reach&&wind==0)
            {
                // The slow lunge commits to the original position so a sprint
                // through the middle can carry the player clear of the jaws.
                biteTarget=Feet;
                wind=biteTime;voice.pitch=.82f;voice.PlayOneShot(growl,.5f);
            }
            float bite=0;
            if(wind>0)
            {
                bite=Sin(PI*Clamp01(1-wind/biteTime));wind=Max(0,wind-dt);
                if(wind==0)
                {
                    if(dist<reach+.57f&&Flat(Feet-biteTarget).sqrMagnitude<3.4f*3.4f)Harm();
                    wind=-1.95f;
                }
            }
            else if(wind<0)wind=Min(0,wind+dt);
            travel=Vector3.MoveTowards(travel,desired,dt*12);
            boss.position=Center+Vector3.ClampMagnitude(Flat(boss.position-Center+travel*dt),Boundary-4.43f);
            // Keep the face outside the near plane even after a sprint,
            // or when the player dashes straight into the bite.
            Vector3 away=Flat(boss.position-Feet);
            float spacing=second?7.17f:5.46f;
            if(away.magnitude<spacing)
            {
                Vector3 outward=away.sqrMagnitude<.0001f?-boss.forward:away.normalized;
                boss.position=Flat(Feet)+outward*spacing;
                travel=Vector3.ProjectOnPlane(travel,outward);
            }
            stepSound-=dt;
            if(stepSound<=0&&travel.magnitude>1.3f)
            {
                stepSound=.5f;world.PlayOneShot(relay,Clamp01(1-dist/20)*.16f);
            }
            fire-=dt;nextSummon-=dt;
            charge=Clamp01(1-fire/.91f);
            shell.Chitin.SetFloat("_Power",2.32f+charge*5);
            shell.Chitin.SetFloat("_Hot",hurt*.79f+charge*.29f);
            mother.Pose(dt,timer,growth,1,0,bite,charge,travel);
            if(fire<=0)
            {
                int count=second?3:1;
                for(int i=0;i<count;i++)
                {
                    var head=mother.Heads[i];
                    var start=head.TransformPoint(V(0,-.11f,.646f));
                    var delta=Flat(Eyes-start).normalized;
                    float spread=i==0?0:i==1?1.62f:-1.62f;
                    Launch(start,Eyes-Vector3.up*.42f+Vector3.Cross(delta,Vector3.up)*spread,second?9.1f:7.5f);
                }
                voice.pitch=.81f;voice.PlayOneShot(breakOut,.46f);
                fire=second?2.71f:4.08f;
            }
            if(nextSummon<=0)
            {
                // One schedule for both species. Skip a full wave instead
                // of replacing a fallen enemy immediately.
                nextSummon=second?6.5f:7.5f;
                if(ActiveSummons>=SummonLimit)return;
                if(summonSkeleton)RaiseGuard();
                else Hatch();
                summonSkeleton=!summonSkeleton;
            }
        }
        void Hatch()
        {
            for(int i=0;i<life.Length;i++)
            {
                if(life[i]>0)continue;
                life[i]=2;nips[i]=1.19f;
                var boss=mother.Root;
                var side=boss.right*(HatchlingsRaised%2==0?3.4f:-3.4f);
                brood[i].Spawn(Center+Vector3.ClampMagnitude(Flat(boss.position-Center)+side,Boundary-1.68f));
                HatchlingsRaised++;
                voice.pitch=1.24f;voice.PlayOneShot(growl,.78f);
                break;
            }
        }
        void Young(float dt)
        {
            for(int i=0;i<life.Length;i++)
            {
                if(life[i]<=0)continue;
                var young=brood[i];var pos=young.Root.position;
                Vector3 delta=Flat(Feet-pos);float dist=delta.magnitude;
                var speed=dist>1.21f?delta.normalized*3.33f:Vector3.zero;
                young.Root.position=Center+Vector3.ClampMagnitude(Flat(pos-Center+speed*dt),Boundary);
                if(dist>.015f)young.Root.rotation=Quaternion.LookRotation(delta);
                nips[i]-=dt;
                if(nips[i]<=0&&dist<1.65f){Harm();nips[i]=2.08f;}
                young.Pose(dt,timer+i,0,1,0,Clamp01((nips[i]-1.73f)*3),0,speed);
            }
        }
        void RestoreHearts(int amount)
        {
            int restored=Min(amount,MaxHearts-Hearts);
            Record.recovered+=restored;
            Hearts+=restored;
            if(Hearts==MaxHearts){Recovery=0;g.damage.ResetFeedback();}
        }
        void Harm()
        {
            if(!Fighting||grace>0||Safe||g.player.Evading||!g.State.Running)return;
            grace=1.52f;Recovery=0;Hearts--;Record.wounds++;
            g.damage.Trigger();g.foley.Hit(Hearts==0);
            if(Hearts<=0){g.State.Set(ScreenMode.Dead);g.foley.StopMovementAudio();}
        }
        void Launch(Vector3 start,Vector3 target,float speed)
        {
            foreach(var f in flares)
            {
                if(f.age>0)continue;
                f.body.position=start;
                f.speed=(target-start).normalized*speed;
                f.body.rotation=Quaternion.LookRotation(f.speed);
                f.body.gameObject.SetActive(true);f.age=4.6f;
                return;
            }
        }
        void Projectiles(float dt)
        {
            foreach(var f in flares)
            {
                if(f.age<=0)continue;
                var d=f.speed*dt;var p=f.body.position;var next=p+d;
                Vector3 body=Feet+Vector3.up*1.11f;
                Vector3 near=p+d*Clamp01(Vector3.Dot(body-p,d)/Max(.0001f,d.sqrMagnitude));
                Vector3 miss=near-body;miss.y*=.55f;
                bool hit=miss.sqrMagnitude<.69f*.69f;
                bool deflect=Remaining>0&&Flat(next-Station(Last)).sqrMagnitude<4.13f*4.13f;
                f.body.position=next;f.body.Rotate(Vector3.forward,dt*590,Space.Self);
                f.age-=dt;
                if(hit||deflect||next.y<.15f||f.age<=0)
                {
                    f.age=0;f.body.gameObject.SetActive(false);
                    if(hit&&!deflect)Harm();
                    if(deflect)world.PlayOneShot(relay,.15f);
                }
            }
        }
        void Shoot()
        {
            Record.shots++;chain++;recoil=1;
            report.PlayOneShot(g.shotgun.fireClip,.29f);
            delay=Max(delay,-ShotInterval*.5f)+(chain==6?CoolingInterval:ShotInterval);
            if(chain==6)chain=0;
            Vector3 origin=Eyes,d=g.player.view.transform.forward;
            float nearest=60;int picked=-2;
            void Test(Vector3 p,float r,int index)
            {
                Vector3 delta=p-origin;float z=Vector3.Dot(delta,d);
                float h=r*r-(delta-z*d).sqrMagnitude;
                if(h<=0||z<=0||z-Sqrt(h)>=nearest)return;
                nearest=Max(.03f,z-Sqrt(h));picked=index;
            }
            float scale=mother.Root.localScale.x;
            Test(mother.Chest.position,1.06f*scale,-1);
            Test(mother.Chest.TransformPoint(V(0,.12f,-1.06f)),1.03f*scale,-1);
            foreach(var head in mother.Heads)if(head.gameObject.activeSelf)Test(head.position,.721f*scale,-1);
            for(int i=0;i<life.Length;i++)if(life[i]>0)Test(brood[i].Chest.position,.693f,i);
            for(int i=0;i<guards.Length;i++)
            {
                var guard=guards[i];
                if(!guard.Exposed)continue;
                Test(guard.Chest,.49f,i+life.Length);
                Test(guard.rig.head.position,.308f,i+life.Length);
                Test(guard.Root.position+Vector3.up*.68f,.39f,i+life.Length);
            }
            if(picked==-2)return;
            var hit=origin+d*nearest;
            if(picked>=life.Length){DamageGuard(picked-life.Length,hit);return;}
            if(picked>=0)
            {
                life[picked]--;Record.hits++;
                if(life[picked]==0){brood[picked].Root.gameObject.SetActive(false);Record.kills++;}
                g.Combat.Contact(g,hit,life[picked]==0,false);return;
            }
            if(Remaining<=0){g.Look.Impact(hit,true,false);g.Notify(g.Text("watch_hide"),1.31f);return;}
            HP--;Record.hits++;hurt=1;
            g.Combat.Contact(g,hit,HP==0,false);
            if(State==Phase.Hunt&&HP==SplitHealth)BeginChange(Phase.Split);
            else if(State==Phase.Pyre&&HP==0)BeginChange(Phase.Falling);
        }
        void BeginChange(Phase phase)
        {
            Change(phase);Remaining=wind=0;SetLamps();ClearThreats(phase==Phase.Split);GuideRoute();
            foreach(var f in flares){f.age=0;f.body.gameObject.SetActive(false);}
            for(int i=0;i<life.Length;i++){life[i]=0;brood[i].Root.gameObject.SetActive(false);}
            g.foley.StopMovementAudio();flash.intensity=0;
            voice.pitch=phase==Phase.Split?.61f:.43f;voice.PlayOneShot(growl,1);
            world.PlayOneShot(breakOut,.85f);
            oldSpot=mother.Root.position;
        }
        void Transition(float dt)
        {
            bool split=State==Phase.Split;
            float t=Clamp01(Age/(split?3.44f:3.06f));
            float amount=Ease((t-.12f)/.703f);
            var root=mother.Root;
            if(split)
            {
                growth=amount;
                root.position=Vector3.Lerp(oldSpot,Center+(Center-Feet).normalized*2.91f,amount);
                if(Flat(Feet-root.position).sqrMagnitude>.0001f)root.rotation=Quaternion.LookRotation(Flat(Feet-root.position));
            }
            var aim=root.position+Vector3.up*(split?2.1f+1.45f*amount:2.5f-1.67f*amount);
            g.player.view.transform.rotation=Quaternion.Slerp(g.player.view.transform.rotation,Quaternion.LookRotation(aim-Eyes),1-Exp(-dt*6));
            float pulse=Sin(PI*t);
            breach.transform.position=root.position+Vector3.up*.52f;
            breach.intensity=51*pulse;Burst(Age-.65f,root.position);
            shell.Chitin.SetFloat("_Hot",pulse*.73f);shell.Chitin.SetFloat("_Power",split?3+6*pulse:4*(1-amount));
            mother.Pose(dt,timer,growth,1,split?0:amount,0,pulse,Vector3.zero);
            if(t<1)return;
            foreach(var part in debris)part.gameObject.SetActive(false);
            breach.intensity=0;
            if(split)
            {
                HP=MaxHealth;RestoreHearts(MaxHearts);Change(Phase.Pyre);score.pitch=1.13f;
                chain=0;delay=stopped=0;oldSpot=Feet;fire=2.25f;grace=1.1f;
                travel=Vector3.zero;FindLamp();GuideRoute();
                var yaw=g.player.view.transform.eulerAngles.y;
                g.player.Teleport(Feet,yaw);
                g.player.Simulate(g.tuning.player,Vector2.zero,Vector2.zero,false,false,.01f);
            }
            else
            {
                Record.victory=true;g.Completed=true;Change(Phase.Won);
                g.SaveCheckpoint("Prototype completed");g.State.Set(ScreenMode.Complete);
            }
        }
    }
}
