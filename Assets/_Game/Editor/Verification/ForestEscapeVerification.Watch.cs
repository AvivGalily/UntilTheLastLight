using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Game.Editor
{
    public static partial class ForestEscapeVerification
    {
        static IEnumerable VerifyWatch()
        {
            using var reel=new WatchReel();
            var w=g.Finale;
            const float step=1f/30;
            void Geometry()
            {
                var guardian=GameObject.Find("The Sundered Mother");
                var filters=guardian.GetComponentsInChildren<MeshFilter>();
                long count=0;
                foreach(var f in filters)count+=f.sharedMesh.GetIndexCount(0)/3;
                Debug.Log($"WATCH GEOMETRY {w.State} visibleTriangles={count} meshes={filters.Length}");
            }
            bool seen=false;
            int peak=0;
            float lastSummon=-100;
            int summoned=0;
            void Tick(bool use=false,bool shooting=false,bool track=false,Vector3 moveTo=default,bool skeleton=false)
            {
                Vector2 look=Vector2.zero;
                Vector2 move=Vector2.zero;
                if((shooting||track)&&w.Fighting)
                {
                    var aim=skeleton?w.SkeletonTarget??w.Target:w.Target;
                    if(track){aim=moveTo;aim.y=g.player.view.transform.position.y;}
                    var a=Quaternion.LookRotation(aim-g.player.view.transform.position).eulerAngles;
                    var q=g.player.view.transform.eulerAngles;
                    look=new Vector2(DeltaAngle(q.y,a.y),-DeltaAngle(q.x,a.x))/g.player.sensitivity;
                    if(track)
                    {
                        var travel=Quaternion.Euler(0,-a.y,0)*(moveTo-g.player.transform.position);
                        move=new Vector2(travel.x,travel.z).normalized;
                    }
                }
                w.Tick(step,move,look,true,false,use,shooting,false);
                Require(w.Hearts>=0&&w.Hearts<=4&&w.Hearts==4-w.Record.wounds+w.Record.recovered,"heart totals");
                Require(w.Recovery>=0&&w.Recovery<1,"invalid recovery progress");
                if(w.State==NightCircle.Phase.Hunt)Require(w.Record.recovered==0&&w.Recovery==0,"first form must not heal");
                if(w.State==NightCircle.Phase.Pyre&&w.Age==0)Require(w.Hearts==4&&w.Recovery==0,"transition must fill all hearts");
                if(!w.Fighting||w.Age<.05f){lastSummon=-100;summoned=w.SkeletonsRaised+w.HatchlingsRaised;}
                peak=Max(peak,w.ActiveSummons);
                Require(w.ActiveSummons<=2,"too many simultaneous reinforcements");
                int count=w.SkeletonsRaised+w.HatchlingsRaised;
                if(count>summoned)
                {
                    Require(count==summoned+1&&w.Age>=(w.State==NightCircle.Phase.Pyre?5.59f:2.59f),"early or simultaneous summons");
                    Require(w.Age-lastSummon>=(w.State==NightCircle.Phase.Pyre?6.49f:7.49f),"summons too close together");
                    lastSummon=w.Age;summoned=count;
                }
            }
            void Expose(string name)
            {
                g.atmosphere.Simulate(step,g);g.Look.Tick(step,g);g.hud.Refresh();Capture(name);
            }
            Require(w.State==NightCircle.Phase.Crossing&&!g.Completed,"gate did not start the crossing");
            Require(g.Save.Load(out _).watch.reached,"missing fight checkpoint");
            for(int n=0;n<231;n++)
            {
                Tick();
                reel.Take();
                if(n==12||n==78||n==95||n==112||n==183||n==210||n==229)
                {yield return null;Expose("Watch-"+n);}
            }
            Require(w.Fighting&&w.HP==30&&w.Last==-1&&w.Nearby==0,"opening or first station");
            Geometry();
            var start=g.player.transform.position;
            g.player.Teleport(NightCircle.Station(1)+Vector3.forward,0);
            Tick(true);Require(w.Last==-1&&w.Nearby==1&&!w.CanLight,"an unmarked lamp lit");
            g.player.Teleport(start,0);
            float initialRange=Vector3.Distance(start,w.BossPosition);
            Tick(true);Require(w.Safe&&w.Last==0&&w.Remaining==5,"lamp 1 on");
            g.Pause();Tick();Require(w.Remaining==5,"pause froze lamp");g.Resume();
            for(int i=0;i<150;i++)
            {
                bool target=w.SkeletonTarget.HasValue;
                Tick(shooting:target,skeleton:target);
                if(i==102){yield return null;Expose("Watch-summon");}
                if(i==94)
                {
                    Require(w.RockWarning&&w.Impacts==0,"rockfall must be marked before impact");
                    float elapsed=w.Age;
                    g.Pause();for(int p=0;p<60;p++)Tick();g.Resume();
                    Require(w.RockWarning&&w.Age==elapsed,"storm must pause with player");
                }
                if(i==108){yield return null;Expose("Watch-stones");}
                if(i==116){yield return null;Expose("Watch-debris");}
            }
            Debug.Log($"WATCH STORM skeletons={w.SkeletonsRaised} slain={w.Record.skeletonKills} impacts={w.Impacts} hearts={w.Hearts}");
            Require(w.SkeletonsRaised==1&&w.Record.skeletonKills==1&&w.Impacts==3,"skeleton combat and three protected impacts");
            Require(w.Remaining==0&&w.Hearts==4,"light expiry or shield");
            Require(Vector3.Distance(g.player.transform.position,w.BossPosition)<initialRange-6,"the light repelled the boss");
            Tick(true,true);Require(w.Last==0&&w.HP==30&&w.Record.lights==1,"repeat lamp or sealed armour");
            for(int i=0;i<1000&&g.State.Running;i++)
            {
                Tick();
                if(i==101){yield return null;Expose("Watch-danger");}
                seen|=w.Warning;
            }
            Require(seen&&g.State.Mode==ScreenMode.Dead,"unlit player must be hunted");
            g.Continue();Require(g.State.Running&&w.Fighting&&w.HP==30&&w.Hearts==4&&w.Record.shots==0,"arena continue");
            Require(w.Impacts==0&&!w.RockWarning&&!w.SkeletonTarget.HasValue&&w.Record.skeletonKills==0,"retry leaked summons");
            // Step under an exposed marker after the first, protected impact.
            // A single rock should hurt and the cooldown must absorb overlap.
            Tick(true);
            for(int i=0;i<145&&w.Impacts==0;i++)Tick();
            Require(w.Impacts==1&&w.Hearts==4,"first impact inside the light");
            var stone=GameObject.Find("Rockfall perimeter");
            Require(stone&&Vector3.Distance(stone.transform.position,NightCircle.Station(0))>4.13f,"exposed rock marker");
            g.player.Teleport(stone.transform.position+Vector3.up*.04f,0);
            for(int i=0;i<19&&w.Impacts<3;i++)Tick();
            Require(w.Impacts==3&&w.Hearts==3,"exposed stone damage");
            // Check the lock on a separate attempt. The winning run below
            // must reach every marker entirely on foot.
            for(int i=0;i<40&&w.Remaining>0;i++)Tick();
            g.player.Teleport(NightCircle.Station(w.Suggested)+Vector3.right,0);
            Tick(true);Require(w.NeedsCenter&&w.Safe,"second lamp should signal a crossing");
            for(int i=0;i<155&&w.Remaining>0;i++)Tick();
            g.player.Teleport(NightCircle.Station(w.Suggested)+Vector3.right,0);
            Tick(true);Require(w.NeedsCenter&&w.Nearby==w.Suggested&&w.Remaining==0,"opposite lamp bypassed the centre");
            for(int i=0;i<1000&&g.State.Running;i++)Tick();
            Require(g.State.Mode==ScreenMode.Dead,"unprotected pursuit after storm");
            g.Continue();
            // Faster wins can end before post six. Exercise both full-length
            // routes separately with a two-second aiming delay at every post.
            for(int attempt=0;attempt<2;attempt++)
            {
                int walked=0;
                for(int n=0;n<2400&&g.State.Running&&w.Record.lights<6;n++)
                {
                    var destination=w.Waypoint;
                    bool middle=w.NeedsCenter;
                    bool approach=w.Fighting&&w.Remaining<=0;
                    bool use=w.CanLight&&Vector3.Distance(g.player.transform.position,destination)<2.51f;
                    Tick(use,w.Fighting&&w.Remaining>0&&w.Remaining<=3,approach&&!use,destination);
                    if(middle&&!w.NeedsCenter)
                    {
                        Require(Vector3.Distance(g.player.transform.position,destination)<NightCircle.RelayRadius+.2f,"long route skipped the relay");
                        walked++;
                    }
                }
                Debug.Log($"WATCH LONG ROUTE {attempt} lamps={w.Record.lights} centre={walked} hp={w.Hearts} shots={w.Record.shots} boss={w.HP}");
                Require(walked>=2&&walked==w.Crossings&&w.Record.lights==6&&g.State.Running,"delayed shots across the two relays");
                // In each case take a real hit, then isolate the two recovery
                // rates in the clearing before replaying the winning route.
                Require(w.State==NightCircle.Phase.Pyre&&w.Safe,"sixth lamp in second phase");
                for(int i=0;i<145;i++)Tick();
                Require(w.Hearts==4&&w.Recovery==0,"ward did not restore full health");
                for(int i=0;i<320&&w.Hearts==4;i++)Tick();
                Require(w.Hearts==3&&w.Recovery==0&&w.Record.recovered>0,"damage did not restart recovery");
                bool sheltered=attempt==0;
                if(!sheltered)
                {
                    // Staying put invites another strike. Its timer must
                    // restart, even when a partial heart was already visible.
                    for(int i=0;i<250&&w.Hearts>2;i++)Tick();
                    Require(w.Hearts==2&&w.Recovery==0,"second hit failed to interrupt recovery");
                }
                int injured=w.Hearts;
                int frames=sheltered?45:90;
                int post=sheltered?w.Suggested:(w.Last+4)%8;
                g.player.Teleport(NightCircle.Station(post)+Vector3.right,0);
                // Sprint across an unlit chord to avoid the telegraphed rocks.
                var escape=NightCircle.Station((post+2)%8);
                for(int i=0;i<frames-1;i++)
                {
                    Tick(sheltered&&i==0,track:!sheltered,moveTo:escape);
                    Require(w.Safe==sheltered&&w.Hearts==injured,$"recovery interrupted at frame {i} hp={w.Hearts} wounds={w.Record.wounds} progress={w.Recovery}");
                    if(i==20)
                    {
                        var progress=w.Recovery;
                        g.Pause();for(int n=0;n<120;n++)Tick();g.Resume();
                        Require(progress>0&&progress==w.Recovery&&w.Hearts==injured,"recovery while paused");
                    }
                }
                Tick(track:!sheltered,moveTo:escape);
                Require(w.Hearts==injured+1&&w.Recovery<.0001f,"missing timed heart");
                Debug.Log($"WATCH RECOVERY light={sheltered} time={frames*step:F2} wounds={w.Record.wounds} restored={w.Record.recovered}");
                g.Continue();
            }
            int firstStorms=0,firstImpacts=0,verifiedCrossings=0;
            bool enteredCentre=false,seenRelay=false,seenPursuit=false,seenRecovery=false;
            for(int n=0;n<3300&&!g.Completed&&g.State.Running;n++)
            {
                var p=w.Waypoint;
                int station=w.Suggested;
                bool crossing=w.NeedsCenter;
                bool move=w.Fighting&&w.Remaining<=0;
                bool activate=w.CanLight&&Vector3.Distance(g.player.transform.position,p)<2.51f;
                Tick(activate,w.Fighting&&!move,move&&!activate,p,w.Record.skeletonKills<1);
                if(activate)
                {
                    Require(w.Last==station&&w.Safe,"did not reach next lamp on foot");
                    Require(w.Suggested!=station,"next target repeated the same post");
                    if(w.NeedsCenter)Require(Mathf.Abs(w.Suggested-station)==4,"relay did not lead to the opposite post");
                }
                reel.Take();
                if(crossing&&!w.NeedsCenter)
                {
                    Require(Vector3.Distance(g.player.transform.position,p)<NightCircle.RelayRadius+.2f,"relay unlocked from outside");
                    verifiedCrossings++;
                }
                if(move&&crossing&&!seenRelay&&Vector3.Distance(g.player.transform.position,p)<10)
                {seenRelay=true;yield return null;Expose("Watch-route");}
                if(move&&!crossing&&verifiedCrossings>0&&!enteredCentre)
                {enteredCentre=true;yield return null;Expose("Watch-across");}
                if(w.Safe&&!seenPursuit&&w.SkeletonTarget.HasValue&&Vector3.Distance(w.SkeletonTarget.Value,NightCircle.Station(w.Last))<4.13f)
                {seenPursuit=true;yield return null;Expose("Watch-intruder");}
                if(!seenRecovery&&w.Recovery>.57f)
                {seenRecovery=true;yield return null;Expose("Watch-recovery");}
                if(n==149)Require(w.Record.shots==14,"held fire should deliver 14 shots in one lamp");
                if(n==28||n==138||n==166){yield return null;Expose("Watch-duel-"+n);}
                if(w.State==NightCircle.Phase.Split&&Abs(w.Age-2.37f)<.0167f)
                {Require(w.HP==5&&!w.RockWarning&&!w.SkeletonTarget.HasValue,"split must begin at five and clear hazards");firstStorms=w.Storms;firstImpacts=w.Impacts;yield return null;Expose("Watch-split");}
                if(w.State==NightCircle.Phase.Pyre&&w.Age==0)
                {Require(w.HP==30,"second form needs thirty");Geometry();yield return null;Expose("Watch-pyre");}
                if(w.State==NightCircle.Phase.Pyre&&Abs(w.Age-2.59f)<.0167f)
                {yield return null;Expose("Watch-volley");}
                if(n%90==0)Debug.Log($"WATCH FIGHT {n} {w.State} hp={w.HP} lamps={w.Record.lights} hits={w.Record.hits} player={w.Hearts} boss={w.BossPosition} playerPos={g.player.transform.position}");
            }
            Debug.Log($"WATCH BALANCE seconds={w.Record.seconds:F2} skeletons={w.SkeletonsRaised} spiders={w.HatchlingsRaised} peak={peak} shots={w.Record.shots} wounds={w.Record.wounds}");
            Debug.Log($"WATCH ROUTE lamps={w.Record.lights} health={w.Hearts} state={w.State} boss={w.HP} crossings={w.Crossings} verified={verifiedCrossings} intruder={seenPursuit}");
            Require(seenPursuit&&seenRelay&&enteredCentre&&verifiedCrossings>=1&&verifiedCrossings==w.Crossings,"cross-arena route");
            Require(g.Completed&&g.State.Mode==ScreenMode.Complete&&w.Record.victory&&w.Record.hits>=55&&w.Record.lights>=3,"watch victory");
            Require(firstStorms>0&&w.Impacts-firstImpacts>=4&&w.HatchlingsRaised>0&&w.SkeletonsRaised>=2&&w.Record.skeletonKills>0,"second form attacks");
            Debug.Log($"WATCH VICTORY storms={w.Storms} impacts={w.Impacts} summons={w.SkeletonsRaised} slain={w.Record.skeletonKills} shots={w.Record.shots} health={w.Hearts}");
            int killed=w.Record.skeletonKills,restored=w.Record.recovered;
            Debug.Log($"WATCH HEALTH hearts={w.Hearts} wounds={w.Record.wounds} restored={restored}");
            yield return null;Expose("19-end");reel.Take();int hits=w.Record.hits;
            g.Continue();Require(g.Completed&&g.State.Mode==ScreenMode.Complete&&w.Record.hits==hits&&w.Record.skeletonKills==killed&&w.Record.recovered==restored,"completed save with stats");
            g.hud.Refresh();g.hud.buttons[0].onClick.Invoke();Require(g.State.Mode==ScreenMode.Title,"return to title");
            Debug.Log("NORTH GATE PASS: crossing, lamp expiry, dark armour, pursuit, death, retry, 30-5-30, victory, records, title.");
        }
    }
}
