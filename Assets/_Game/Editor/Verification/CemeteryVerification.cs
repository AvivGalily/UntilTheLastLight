using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
namespace Game.Editor
{
    public static class CemeteryVerification
    {
        static IEnumerator routine;static int frame=-1;static double deadline;
        static void Require(bool value,string message){if(!value)throw new Exception("Cemetery: "+message);}
        public static void Run()
        {
            if(File.Exists("Logs/CemeteryVerification.json"))File.Delete("Logs/CemeteryVerification.json");
            SessionState.SetBool("LastLight.CemeteryVerify",true);SessionState.SetString("LastLight.CemeterySave",Path.Combine(Path.GetTempPath(),"Cemetery-"+Guid.NewGuid().ToString("N")));
            EditorSceneManager.OpenScene(ProjectSetup.Root+"/Scenes/ForestGame.unity");Attach();EditorApplication.isPlaying=true;
        }
        [InitializeOnLoadMethod]static void Resume(){if(SessionState.GetBool("LastLight.CemeteryVerify",false))Attach();}
        static void Attach(){GameSession.VerificationSaveDirectory=SessionState.GetString("LastLight.CemeterySave",null);deadline=EditorApplication.timeSinceStartup+240;frame=-1;routine=null;EditorApplication.update-=Step;EditorApplication.update+=Step;}
        static void Step()
        {
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            try
            {
                Require(EditorApplication.timeSinceStartup<deadline,"timed out");if(frame==Time.frameCount)return;frame=Time.frameCount;
                if(routine==null){var game=UnityEngine.Object.FindFirstObjectByType<GameSession>();if(!game||game.State==null)return;game.enabled=false;game.intro.enabled=false;game.StartNew();game.hud.gameObject.SetActive(false);routine=Verify(game);}
                if(!routine.MoveNext())Finish(0);
            }
            catch(Exception e){Debug.LogException(e);Finish(1);}
        }
        static void Finish(int exit){EditorApplication.update-=Step;SessionState.SetBool("LastLight.CemeteryVerify",false);GameSession.VerificationSaveDirectory=null;if(Application.isBatchMode)EditorApplication.Exit(exit);else EditorApplication.isPlaying=false;}
        static void Place(GameSession game,Vector3 p,Vector3 aim){ResearchEncounterVerification.Place(game,p,aim);game.cemetery.RefreshEnvironment(game);}
        static void Axe(GameSession game,CryptSkeleton enemy)
        {
            game.Inventory.HasAxe=true;game.Inventory.Weapon=HeldWeapon.Axe;game.axe.ResetCombat();
            Place(game,enemy.transform.position+Vector3.back*1.8f,enemy.AimPoint);
            Require(game.axe.BeginSwing(game),"axe failed to swing");game.axe.Simulate(.28f,game);game.axe.Simulate(.55f,game);
        }
        static void Shot(GameSession game,CryptSkeleton enemy)
        {
            game.Inventory.RestoreWeapon(true,2,20,HeldWeapon.Shotgun);game.shotgun.ResetCombat();Place(game,enemy.transform.position+Vector3.back*3.3f,enemy.AimPoint);Require(game.shotgun.Fire(game),"shot failed");
        }
        static SkeletonSave LiveAt(Vector3 p,int health=2)=>new SkeletonSave{phase=2,health=health,x=p.x,y=p.y,z=p.z,yaw=180};
        internal static void SeedRecoveredKey(GameSession game)
        {
            var p=CemeteryLayout.BossPoint;game.Inventory.HasCryptKey=true;
            game.cemetery.Restore(new CryptSave{activated=true,slide=CemeteryLayout.SlideSeconds,bossAwake=true,boss=new SkeletonSave{phase=3,health=0,elapsed=2,x=p.x,y=p.y,z=p.z}},true);
        }
        static CryptSave GuardianState(int health,float fireDelay=0)=>new CryptSave{activated=true,slide=CemeteryLayout.SlideSeconds,bossAwake=true,boss=GuardianAt(CemeteryLayout.BossPoint,health,fireDelay)};
        static SkeletonSave GuardianAt(Vector3 point,int health,float fireDelay=0)
        {var state=LiveAt(point,health);state.fireCooldown=fireDelay;return state;}
        static void Orbit(GameSession game,float angle)
        {Place(game,CemeteryLayout.BossPoint+new Vector3(Mathf.Cos(angle)*5,0,Mathf.Sin(angle)*5),game.cemetery.boss.AimPoint);}
        static IEnumerator VerifyGuardianAbilities(GameSession game)
        {
            game.StartNew();var crypt=game.cemetery;var boss=crypt.boss;
            Require(crypt.projectiles.Length>=6&&boss.fireCharge&&boss.fireCastClip,"guardian fireball pool or warning missing");
            crypt.Restore(GuardianState(5));
            for(int i=0;i<100;i++){Orbit(game,i*.065f);boss.Simulate(.05f,game);Physics.SyncTransforms();yield return null;}
            Require(boss.Health==5&&!boss.FirePhase&&boss.FireballsFired==0,"guardian shoots before reaching four health");
            boss.Restore(GuardianAt(CemeteryLayout.BossPoint,5));Shot(game,boss);Vector3 origin=boss.transform.position;
            Require(boss.Health==4&&boss.FirePhase&&boss.FireCooldown>=2&&boss.FireCooldown<=4,"actual fourth damaging shot does not unlock timed fire phase");
            boss.Simulate(.1f,game);Physics.SyncTransforms();Vector3 partial=boss.transform.position;
            Require(Vector3.Dot(partial-origin,Vector3.forward)>.25f&&boss.RecoilPose>.5f,"actual shotgun hit has no backward translation or animated recoil: delta="+(partial-origin)+", pose="+boss.RecoilPose);
            float remaining=boss.FireCooldown;game.Pause();crypt.Simulate(9,game);
            Require(boss.transform.position==partial&&boss.FireCooldown==remaining,"pause advances knockback/fire countdown");game.Resume();
            for(int i=0;i<7;i++){boss.Simulate(.05f,game);Physics.SyncTransforms();yield return null;}
            Require(Mathf.Abs(Vector3.ProjectOnPlane(boss.transform.position-origin,Vector3.up).magnitude-.9f)<.025f,"unobstructed recoil is not smooth and complete: delta="+(boss.transform.position-origin));
            game.SaveCheckpoint("Guardian fire countdown");game.Continue();Require(boss.Health==4&&Mathf.Abs(boss.FireCooldown-remaining+.35f)<.005f,"low-health phase/countdown did not survive save/load");
            boss.Restore(GuardianAt(CemeteryLayout.BossPoint+Vector3.forward*5.3f,5));Shot(game,boss);origin=boss.transform.position;
            for(int i=0;i<9;i++){boss.Simulate(.05f,game);Physics.SyncTransforms();yield return null;}
            Require(Vector3.Distance(origin,boss.transform.position)<.8f&&!Physics.CheckSphere(boss.transform.position+Vector3.up*.9f,.43f,game.SolidMask,QueryTriggerInteraction.Ignore),"recoil pushes guardian into/through the burial hall wall");
            crypt.Restore(GuardianState(4));game.Condition.Restore(false);float elapsed=0,lastShot=-1;int shots=0;bool warning=false;
            for(int i=0;i<420&&shots<5;i++)
            {
                Orbit(game,i*.065f);boss.Simulate(.05f,game);Physics.SyncTransforms();elapsed+=.05f;warning|=boss.FireWarning>0&&boss.fireCharge.enabled;
                foreach(var projectile in crypt.projectiles)projectile.Simulate(.05f,game);
                Require(game.State.Running,"orbiting player cannot evade guardian attacks");
                if(boss.FireballsFired>shots)
                {
                    float gap=lastShot<0?elapsed:elapsed-lastShot;
                    Require(gap>=1.99f&&gap<=4.06f,"guardian fireball cadence outside 2-4 active seconds: "+gap);lastShot=elapsed;shots=boss.FireballsFired;
                }
                yield return null;
            }
            Require(shots==5&&warning,"guardian does not repeatedly fire with a visible mouth warning");
            crypt.Restore(GuardianState(4,.05f));Place(game,CemeteryLayout.BossPoint+Vector3.back*4,boss.AimPoint);game.Condition.Restore(false);boss.Simulate(.05f,game);
            var fireball=crypt.projectiles.First(p=>p.Flying);fireball.Simulate(.05f,game);Require(fireball.Flying&&fireball.transform.position.y< -1.5f,"underground fireball expires at the surface floor height");
            Vector3 flight=fireball.transform.position;game.Pause();crypt.Simulate(8,game);Require(fireball.Flying&&fireball.transform.position==flight,"paused fireball moves");game.Resume();
            for(int i=0;i<20&&fireball.Flying;i++){fireball.Simulate(.05f,game);yield return null;}
            Require(fireball.PlayerImpacts==1&&game.Condition.FireRecoveryRemaining>0&&!game.Condition.Dead,"real guardian projectile does not hit/wound the player");
            crypt.Restore(GuardianState(4,.05f));Place(game,CemeteryLayout.BossPoint+Vector3.back*4,boss.AimPoint);game.Condition.Restore(false);boss.Simulate(.05f,game);fireball=crypt.projectiles.First(p=>p.Flying);
            Place(game,game.player.transform.position+Vector3.right*2,boss.AimPoint);
            for(int i=0;i<24&&fireball.Flying;i++){fireball.Simulate(.05f,game);yield return null;}
            Require(fireball.PlayerImpacts==0&&game.Condition.FireRecoveryRemaining==0,"fireball follows or hits a dodging player");
            crypt.Restore(GuardianState(4));Vector3 wallOrigin=CemeteryLayout.Point(0,2)+Vector3.up*1.2f;Place(game,CemeteryLayout.Point(2,2),wallOrigin);
            Require(crypt.LaunchFireball(wallOrigin,game.player.transform.position+Vector3.up*1.1f),"wall test could not launch");fireball=crypt.projectiles.First(p=>p.Flying);
            for(int i=0;i<30&&fireball.Flying;i++){fireball.Simulate(.05f,game);yield return null;}
            Require(!fireball.Flying&&fireball.PlayerImpacts==0&&Vector3.Distance(wallOrigin,fireball.transform.position)<3,"guardian projectile travels through a crypt wall");
            crypt.Restore(GuardianState(4));Place(game,CemeteryLayout.BossPoint+Vector3.back*4,boss.AimPoint);crypt.LaunchFireball(boss.FireOrigin,game.player.transform.position+Vector3.up);
            for(int i=0;i<4;i++)Axe(game,boss);
            Require(crypt.BossDead&&crypt.projectiles.All(p=>!p.gameObject.activeSelf)&&!boss.fireCharge.enabled&&!boss.FirePhase,"guardian death leaves fireballs or a burning mouth active");
            game.StartNew();Require(!boss.FirePhase&&boss.FireCooldown==0&&crypt.projectiles.All(p=>!p.gameObject.activeSelf),"new game retains guardian fire phase/projectiles");
        }
        static IEnumerator Verify(GameSession game)
        {
            var crypt=game.cemetery;Require(crypt,"encounter missing");
            Require(crypt.torches.Length==4&&crypt.torches.All(t=>t.fireLight.enabled&&t.fire&&t.crackle.clip)&&crypt.battleMusic&&crypt.battleMusic.clip,"guardian torches or music missing");
            Require(crypt.boss.rig.armoured&&crypt.boss.rig.sword&&crypt.boss.rig.sword.parent==crypt.boss.rig.forearms[1],"guardian sword not held by its animated right arm");
            game.Flashlight.Restore(100,true);game.RefreshFlashlightVisual();float surfaceIntensity=game.flashlightVisual.intensity,surfaceAngle=game.flashlightVisual.spotAngle;
            Require(Array.IndexOf(game.hud.mapKeys,"map_cemetery")>=0,"cemetery is missing from the discoverable paper map");
            var graves=crypt.GetComponentsInChildren<GraveInscription>();Require(graves.Length==13&&graves.All(g=>g.born>=1800&&g.died<=1950&&g.Age>=1&&g.Age<=95)&&graves.Select(g=>g.Age).Distinct().Count()==13,"implausible or duplicated grave dates");
            Require(!crypt.Activated&&!crypt.Open&&!game.Inventory.HasCryptKey&&!game.CryptUnlocked,"fresh crypt progress");Require(!crypt.TakeKey(game),"living guardian can be looted");
            var c=CemeteryLayout.Centre;Place(game,c+new Vector3(0,0,-4.6f),c+new Vector3(0,.29f,-2.9f));ResearchEncounterVerification.PressE(game);
            Require(game.State.Running,"E must keep play active");
            Require(crypt.Activated,"actual E did not activate central ledger: "+game.InteractionPrompt);
            crypt.Simulate(.9f,game);Vector3 moved=crypt.slab.position;game.Pause();crypt.Simulate(10,game);Require(crypt.slab.position==moved&&!crypt.Open,"pause moves the slab");game.Resume();
            game.SaveCheckpoint("Crypt partial opening");game.Continue();Require(crypt.Activated&&Mathf.Abs(crypt.SlideTime-.9f)<.01f,"partial stone slide did not reload");
            crypt.Simulate(2,game);Physics.SyncTransforms();yield return null;yield return null;Require(crypt.Open&&Vector3.Distance(crypt.slab.position,moved)>1,"ledger never slides aside");
            Require(Physics.Raycast(c+Vector3.up,Vector3.down,out var stairHit,12,game.SolidMask,QueryTriggerInteraction.Ignore)&&stairHit.point.y< -1,"ground or trail still covers open stairwell");
            Place(game,c+new Vector3(0,0,-4.9f),c+new Vector3(0,0,10));game.player.transform.rotation=Quaternion.identity;
            for(int i=0;i<130;i++)
            {
                game.player.Simulate(game.tuning.player,Vector2.up,Vector2.zero,false,false,.05f);Physics.SyncTransforms();Require(game.player.transform.position.y> -7.1f,"player fell through stairs or floor");yield return null;
                if(game.player.transform.position.z>=CemeteryLayout.TunnelOrigin.z-.5f)break;
            }
            Require(Mathf.Abs(game.player.transform.position.y-CemeteryLayout.Floor)<.35f,"physical descending stairs blocked: "+game.player.transform.position);
            crypt.RefreshEnvironment(game);Require(crypt.Underground&&!crypt.moon.enabled&&RenderSettings.ambientIntensity==0&&RenderSettings.reflectionIntensity==0,"surface illumination leaks into crypt");
            game.RefreshFlashlightVisual();Require(game.flashlightVisual.enabled&&game.flashlightVisual.intensity>surfaceIntensity&&game.flashlightVisual.spotAngle>surfaceAngle,"crypt flashlight did not gain a broader, brighter beam");
            game.Flashlight.Restore(5,true);game.RefreshFlashlightVisual();Require(game.flashlightVisual.enabled&&game.flashlightVisual.range>=16,"low battery leaves the crypt unnavigable");
            game.Flashlight.Toggle();game.RefreshFlashlightVisual();Require(!game.flashlightVisual.enabled&&game.flashlightVisual.intensity==0,"switched-off torch still lights crypt");
            game.Flashlight.Restore(0,true);game.RefreshFlashlightVisual();Require(!game.flashlightVisual.enabled,"empty battery still lights crypt");
            game.Flashlight.Restore(100,true);game.RefreshFlashlightVisual();
            var ammunition=game.items.First(i=>i.persistentId=="crypt_guardian_shells");game.Inventory.RestoreWeapon(true,2,0,HeldWeapon.Shotgun);
            Place(game,ammunition.transform.position+Vector3.back,ammunition.GetComponent<Collider>().bounds.center);ResearchEncounterVerification.PressE(game);
            Require(game.Inventory.SpareShells==12&&ammunition.remaining==0,"actual E did not collect twelve side-room shotgun shells");
            var route=new NavMeshPath();Require(NavMesh.CalculatePath(game.player.transform.position,CemeteryLayout.BossPoint,NavMesh.AllAreas,route)&&route.status==NavMeshPathStatus.PathComplete,"stair-to-warden route disconnected");
            var enemy=crypt.skeletons[0];Vector3 p=CemeteryLayout.Point(0,2);enemy.Emerge(p);Require(enemy.visual.localPosition.y< -1.5f,"emergence starts above the floor");
            enemy.Simulate(.75f,game);float rising=enemy.visual.position.y;game.Pause();enemy.Simulate(8,game);Require(enemy.visual.position.y==rising,"paused skeleton keeps emerging");game.Resume();enemy.Simulate(1,game);Require(enemy.Phase==SkeletonPhase.Hunting&&enemy.visual.localPosition.y==0,"emergence never finishes");
            enemy.Restore(LiveAt(p));Axe(game,enemy);Require(enemy.Health==1,"first axe hit must leave one health");Axe(game,enemy);Require(enemy.Health==0&&enemy.Phase==SkeletonPhase.Broken,"second axe hit does not break skeleton");enemy.Simulate(1.2f,game);Require(enemy.Settled&&Quaternion.Angle(enemy.rig.pelvis.localRotation,Quaternion.identity)>60,"skeleton does not break apart");
            enemy.Restore(LiveAt(p));Shot(game,enemy);Require(!enemy.Alive,"one shotgun hit did not kill ordinary skeleton");
            enemy.Restore(LiveAt(CemeteryLayout.Point(-2,5)));game.Inventory.RestoreWeapon(true,2,20,HeldWeapon.Shotgun);game.shotgun.ResetCombat();Place(game,CemeteryLayout.Point(0,4),enemy.AimPoint);Require(game.shotgun.Fire(game)&&enemy.Health==2,"shot travels through crypt walls");
            enemy.Restore(LiveAt(CemeteryLayout.Point(2,1)));Place(game,CemeteryLayout.Point(0,3),CemeteryLayout.Point(2,1)+Vector3.up);Vector3 origin=enemy.transform.position;
            for(int i=0;i<180&&Vector3.Distance(enemy.transform.position,game.player.transform.position)>2;i++){enemy.Simulate(.05f,game);Physics.SyncTransforms();yield return null;}
            Require(Vector3.Distance(origin,enemy.transform.position)>9&&Vector3.Distance(enemy.transform.position,game.player.transform.position)<2.2f,"skeleton cannot pursue through branch/loop: "+enemy.transform.position);
            game.Condition.Restore(false);game.Condition.Tick(11,false,game.tuning.player);
            for(int i=0;i<45&&enemy.Strikes==0;i++){enemy.Simulate(.05f,game);game.Condition.Tick(.05f,false,game.tuning.player);yield return null;}
            Require(enemy.Strikes>0&&game.Condition.PhysicalWound,"pursuing skeleton did not land a contact attack");game.Condition.Restore(false);
            Vector3 paused=enemy.transform.position;game.Pause();enemy.Simulate(10,game);Require(enemy.transform.position==paused,"paused skeleton pursues");game.Resume();
            Place(game,CemeteryLayout.BossPoint+Vector3.back*4,crypt.boss.AimPoint);game.Condition.Restore(false);crypt.Simulate(.05f,game);Require(crypt.BossAwake,"guardian did not wake in chamber");
            for(int i=0;i<65;i++){crypt.Simulate(.05f,game);yield return null;}
            Require(crypt.Summons>=1&&crypt.skeletons.Any(s=>s.Alive&&s.Phase==SkeletonPhase.Emerging),"guardian did not summon skeletons from floor");
            Require(crypt.MusicEngaged&&crypt.battleMusic.isPlaying&&crypt.battleMusic.volume>0,"guardian chamber did not start battle score");
            float scoreVolume=crypt.battleMusic.volume;game.Pause();crypt.Simulate(9,game);Require(crypt.battleMusic.volume==scoreVolume&&AudioListener.pause,"paused boss music advances");game.Resume();
            for(int hit=0;hit<7;hit++)
            {
                if(hit%2==0)Axe(game,crypt.boss);else Shot(game,crypt.boss);
                Require(crypt.boss.Health==7-hit&&!crypt.BossDead,"guardian health is not eight mixed weapon hits");
            }
            game.SaveCheckpoint("Guardian wounded");game.Continue();Require(crypt.boss.Health==1&&crypt.BossAwake,"wounded guardian resets on reload");
            Axe(game,crypt.boss);Require(crypt.BossDead&&crypt.skeletons.All(s=>s.Phase==SkeletonPhase.Dormant||!s.Alive),"guardian death did not end summoned skeletons");
            Require(!crypt.MusicEngaged&&!crypt.battleMusic.isPlaying,"guardian death leaves battle music playing");
            crypt.Simulate(1.25f,game);Require(crypt.keyCollider.enabled&&crypt.keyVisual.parent==crypt.boss.rig.neck,"corpse key is not attached to neck or cannot be picked up");
            Place(game,crypt.boss.transform.position+Vector3.back*.9f,crypt.keyCollider.bounds.center);ResearchEncounterVerification.PressE(game);
            Require(game.Inventory.HasCryptKey&&crypt.KeyTaken&&!crypt.keyVisual.gameObject.activeSelf,"actual E did not collect second neck key: "+game.InteractionPrompt);Require(!crypt.TakeKey(game),"duplicate key pickup");
            game.SetPower(true);Require(!game.GateOpen&&game.TryUnlockCryptLock()&&!game.GateOpen,"second key alone opens the gate");
            game.Inventory.HasGateKey=true;game.researchSpecimen.Restore(new ResearchSave{phase=5,health=0},true);
            var first=game.items.First(i=>i.kind==ItemKind.GateLock);Place(game,ForestLayout.Cabin+new Vector3(2.14f,0,-2.2f),first.GetComponent<Collider>().bounds.center);ResearchEncounterVerification.PressE(game);
            Require(game.GateOpen&&game.GateUnlocked&&game.CryptUnlocked,"both keys and fuse do not open gate");
            game.SaveCheckpoint("Cemetery verification");game.Continue();Require(game.GateOpen&&game.Inventory.HasCryptKey&&crypt.BossDead&&crypt.KeyTaken&&crypt.Open,"key/boss/gate state did not reload");
            Place(game,CemeteryLayout.TunnelOrigin,CemeteryLayout.Centre);game.player.transform.rotation=Quaternion.Euler(0,180,0);
            for(int i=0;i<135;i++){game.player.Simulate(game.tuning.player,Vector2.up,Vector2.zero,false,false,.05f);Physics.SyncTransforms();yield return null;if(game.player.transform.position.z<c.z-4.2f)break;}
            Require(game.player.transform.position.y> -.35f,"player cannot climb back out of the crypt: "+game.player.transform.position);crypt.RefreshEnvironment(game);Require(!crypt.Underground&&crypt.moon.enabled&&RenderSettings.ambientIntensity>0,"surface lighting not restored");
            game.RefreshFlashlightVisual();Require(Mathf.Approximately(game.flashlightVisual.intensity,surfaceIntensity)&&Mathf.Approximately(game.flashlightVisual.spotAngle,surfaceAngle),"crypt beam settings leak into forest");
            game.StartNew();Require(!game.Inventory.HasCryptKey&&!game.CryptUnlocked&&!game.GateOpen&&!crypt.Activated&&crypt.boss.Health==8&&!crypt.BossAwake,"new game retains crypt progression");
            enemy.Restore(LiveAt(p));Place(game,p+Vector3.back*1.15f,enemy.AimPoint);game.Condition.Restore(true);game.Condition.Tick(11,false,game.tuning.player);
            for(int i=0;i<45&&game.State.Running;i++){enemy.Simulate(.05f,game);yield return null;}
            Require(game.Condition.Dead&&game.State.Mode==ScreenMode.Dead,"lethal skeleton strike did not use its own death flow");
            game.StartNew();crypt.boss.Restore(LiveAt(CemeteryLayout.BossPoint,8));Place(game,CemeteryLayout.BossPoint+Vector3.back*1.8f,crypt.boss.AimPoint);game.Condition.Restore(false);
            for(int i=0;i<21;i++)crypt.boss.Simulate(.05f,game);Place(game,CemeteryLayout.BossPoint+Vector3.back*5,crypt.boss.AimPoint);crypt.boss.Simulate(.6f,game);
            Require(crypt.boss.Strikes==0&&game.Condition.SwordRecoveryRemaining==0,"retreating from a sword windup cannot dodge it");
            crypt.boss.Restore(LiveAt(CemeteryLayout.BossPoint,8));Place(game,CemeteryLayout.BossPoint+Vector3.back*1.8f,crypt.boss.AimPoint);game.Condition.Restore(false);float elapsed=0,firstSword=-1;
            for(int i=0;i<140&&game.State.Running;i++)
            {game.Condition.Tick(.05f,false,game.tuning.player);crypt.boss.Simulate(.05f,game);elapsed+=.05f;if(crypt.boss.Strikes==1&&firstSword<0){firstSword=elapsed;Require(!game.Condition.Dead,"one sword blow kills a healthy player");}yield return null;}
            Require(crypt.boss.Strikes==2&&game.Condition.Dead&&game.State.Mode==ScreenMode.Dead&&elapsed-firstSword<5,"two real sword strikes within five seconds are not lethal");
            var abilities=VerifyGuardianAbilities(game);while(abilities.MoveNext())yield return abilities.Current;
            File.WriteAllText("Logs/CemeteryVerification.json",JsonUtility.ToJson(new Receipt{passed=true,checkedAt=DateTime.UtcNow.ToString("o"),verification="13 dated graves with 13 distinct realistic ages; real E stone slide; pause and partial save; physical stairs down/up; connected branching navmesh; flashlight-only environment; emergence/pause; exactly two axe hits or one shot; wall occlusion, branch pursuit and landed contact attack; guardian summoning; eight mixed hits and wounded reload; all active skeletons collapse; actual E neck key; independent two-key/fuse gate; save/load and New Game reset"},true));
            Debug.Log("CEMETERY ENCOUNTER PASS: dated graves, actual E slide/key and twelve shells, real bidirectional stairs, dark corridors and four chamber torches, branch pursuit and lethal skeleton combat, emergence, weapon counts, armoured summoning boss, dodgeable sword and two strikes in less than five seconds, battle score starts/pauses/stops, death cascade, two-key gate, shotgun recoil with wall collision, four-health fire phase, five shots every 2-4 seconds, visible warning, real projectile hit/dodge/wall occlusion, pause/save/death/reset.");
        }
        [Serializable]sealed class Receipt{public bool passed;public string checkedAt,verification;}
    }
}
