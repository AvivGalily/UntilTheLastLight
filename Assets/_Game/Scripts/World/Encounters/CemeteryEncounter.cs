using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace Game
{
    public sealed class CemeteryEncounter:MonoBehaviour
    {
        public Transform slab,slabClosed,slabOpen;
        public CryptSkeleton boss;
        public CryptSkeleton[] skeletons;
        public SpatFireball[] projectiles=new SpatFireball[0];
        public Transform[] emergencePoints;
        public Transform keyVisual,lockTurn;
        public Collider keyCollider;
        public AudioSource stoneVoice;
        public AudioClip stoneClip;
        public Light moon;
        public CryptTorch[] torches=new CryptTorch[0];
        public AudioSource battleMusic;
        public bool MusicEngaged{get;private set;}
        public float SlideTime{get;private set;}
        public bool Open=>SlideTime>=CemeteryLayout.SlideSeconds;
        public bool Activated{get;private set;}
        public bool BossAwake{get;private set;}
        public bool BossDead=>boss&&!boss.Alive;
        public bool KeyTaken{get;private set;}
        public bool Underground{get;private set;}
        public float SummonPose=>BossAwake&&!BossDead?Mathf.Clamp01(1-summonTimer)*Mathf.Clamp01(summonTimer*3):0;
        public int Summons{get;private set;}
        float spawnTimer=5,summonTimer=5,keyClock;
        int spawnSequence;
        Renderer[] keyRenderers;
        MaterialPropertyBlock glow;
        bool lightingStored,moonEnabled;
        float reflection,ambientIntensity;
        AmbientMode ambientMode;
        Color ambientSky,ambientEquator,ambientGround,fogColour,cameraColour;
        CameraClearFlags clearFlags;
        SphericalHarmonicsL2 ambientProbe;
        Light[] surfaceLights;
        bool[] surfaceLightEnabled;
        GameSession owner;
        public void Restore(CryptSave state=null,bool keyTaken=false)
        {
            state=state??new CryptSave();Activated=state.activated;SlideTime=state.slide;BossAwake=state.bossAwake;KeyTaken=keyTaken;
            spawnTimer=state.spawnTimer;summonTimer=state.summonTimer;spawnSequence=state.sequence;keyClock=0;Summons=0;
            boss.Restore(state.boss);
            for(int i=0;i<skeletons.Length;i++)skeletons[i].Restore(state.enemies!=null&&i<state.enemies.Length?state.enemies[i]:null);
            if(BossDead)foreach(var enemy in skeletons)if(enemy.Alive&&enemy.Phase!=SkeletonPhase.Dormant)enemy.Break();
            if(stoneVoice)stoneVoice.Stop();ClearFireballs();StopMusic();Refresh();
        }
        public CryptSave Capture()
        {
            var data=new CryptSave{activated=Activated,slide=SlideTime,bossAwake=BossAwake,spawnTimer=spawnTimer,summonTimer=summonTimer,sequence=spawnSequence,boss=boss.Capture(),enemies=new SkeletonSave[skeletons.Length]};
            for(int i=0;i<skeletons.Length;i++)data.enemies[i]=skeletons[i].Capture();return data;
        }
        public bool OpenGrave(GameSession game)
        {
            if(!game.State.Running||Activated)return false;
            owner=game;Activated=true;game.Documents.Add("note_crypt");game.Notify(game.Text("grave_opening"),6);
            if(stoneVoice&&stoneClip)stoneVoice.PlayOneShot(stoneClip,.8f);game.SaveCheckpoint("checkpoint_crypt_open");return true;
        }
        public void WakeBoss()
        {
            if(BossDead||BossAwake)return;BossAwake=true;boss.Wake();summonTimer=2.5f;
            owner?.Notify(owner.Text("crypt_boss_awake"),7);
        }
        public void BossKilled()
        {
            StopMusic();ClearFireballs();
            foreach(var enemy in skeletons)if(enemy.Alive&&enemy.Phase!=SkeletonPhase.Dormant)enemy.Break();
            owner?.Notify(owner.Text("crypt_boss_down"),8);owner?.SaveCheckpoint("checkpoint_crypt_boss");Refresh();
        }
        public bool TakeKey(GameSession game)
        {
            if(!game.State.Running||!BossDead||!boss.Settled||KeyTaken)return false;
            KeyTaken=true;game.Inventory.HasCryptKey=true;Refresh();game.Notify(game.Text("crypt_key_acquired"),9);game.SaveCheckpoint("checkpoint_crypt_key");return true;
        }
        public void SetPaused(bool paused)
        {
            if(stoneVoice){if(paused)stoneVoice.Pause();else stoneVoice.UnPause();}boss.SetPaused(paused);foreach(var enemy in skeletons)enemy.SetPaused(paused);
            if(battleMusic){if(paused)battleMusic.Pause();else battleMusic.UnPause();}foreach(var torch in torches)torch.SetPaused(paused);
            foreach(var projectile in projectiles)projectile.SetPaused(paused);
        }
        void ClearFireballs(){foreach(var projectile in projectiles)projectile.ResetProjectile();}
        public bool LaunchFireball(Vector3 origin,Vector3 target)
        {
            if(BossDead)return false;
            foreach(var projectile in projectiles)if(!projectile.gameObject.activeSelf){projectile.Launch(origin,target);return true;}
            return false;
        }
        void StopMusic(){MusicEngaged=false;if(battleMusic){battleMusic.Stop();battleMusic.volume=0;}}
        void Music(float dt)
        {
            MusicEngaged=Underground&&BossAwake&&!BossDead;
            if(!battleMusic)return;
            if(!MusicEngaged){StopMusic();return;}
            if(!battleMusic.isPlaying)battleMusic.Play();
            battleMusic.volume=Mathf.MoveTowards(battleMusic.volume,.38f,dt*.6f);
        }
        public void Simulate(float dt,GameSession game)
        {
            owner=game;if(dt<=0||!game.State.Running)return;
            if(Activated)SlideTime=Mathf.Min(CemeteryLayout.SlideSeconds,SlideTime+dt);
            if(Underground&&Open&&!BossDead)
            {
                spawnTimer-=dt;
                if(spawnTimer<=0){SpawnNear(game.player.transform.position,false);spawnTimer=8+(spawnSequence%4)*1.7f;}
                if(!BossAwake&&CemeteryLayout.InBossChamber(game.player.transform.position))WakeBoss();
                if(BossAwake)
                {
                    summonTimer-=dt;
                    if(summonTimer<=0){SpawnNear(boss.transform.position,true);SpawnNear(boss.transform.position,true);Summons++;summonTimer=7.5f;}
                }
            }
            boss.Simulate(dt,game);foreach(var enemy in skeletons){if(!game.State.Running)break;enemy.Simulate(dt,game);}
            foreach(var projectile in projectiles){if(!game.State.Running)break;projectile.Simulate(dt,game);}
            if(BossDead)keyClock+=dt;foreach(var torch in torches)torch.Simulate(dt,Underground);Music(dt);Refresh();
        }
        public bool SpawnNear(Vector3 target,bool summoned)
        {
            if(BossDead)return false;int active=0;CryptSkeleton available=null;
            foreach(var enemy in skeletons){if(enemy.Alive&&enemy.Phase!=SkeletonPhase.Dormant)active++;else if(available==null&&(enemy.Phase==SkeletonPhase.Dormant||enemy.Settled))available=enemy;}
            if(available==null||active>=(summoned?7:4))return false;
            for(int k=0;k<emergencePoints.Length;k++)
            {
                var point=emergencePoints[(k+spawnSequence)%emergencePoints.Length].position;float d=Vector3.Distance(target,point);
                if(d<(summoned?2.5f:5)||d>(summoned?9:15))continue;
                if(!NavMesh.SamplePosition(point,out var surface,.5f,NavMesh.AllAreas)||surface.position.y> -5)continue;
                available.Emerge(surface.position);spawnSequence++;return true;
            }
            spawnSequence++;return false;
        }
        public void Refresh()
        {
            float progress=Mathf.SmoothStep(0,1,SlideTime/CemeteryLayout.SlideSeconds);
            slab.localPosition=Vector3.Lerp(slabClosed.localPosition,slabOpen.localPosition,progress);
            if(keyRenderers==null){keyRenderers=keyVisual.GetComponentsInChildren<Renderer>();glow=new MaterialPropertyBlock();}
            keyVisual.gameObject.SetActive(!KeyTaken);keyCollider.enabled=BossDead&&boss.Settled&&!KeyTaken;
            float pulse=BossDead&&!KeyTaken?Mathf.Pow(.5f+.5f*Mathf.Cos(keyClock*Mathf.PI*2*1.2f),3):0;
            foreach(var renderer in keyRenderers){renderer.GetPropertyBlock(glow);glow.SetColor("_EmissionColor",new Color(.16f,.48f,.8f)*pulse*2.8f);renderer.SetPropertyBlock(glow);}
        }
        public void RefreshEnvironment(GameSession game)
        {
            owner=game;bool underground=CemeteryLayout.Underground(game.player.view.transform.position);
            if(underground&&!lightingStored)
            {
                ambientMode=RenderSettings.ambientMode;ambientSky=RenderSettings.ambientSkyColor;ambientEquator=RenderSettings.ambientEquatorColor;ambientGround=RenderSettings.ambientGroundColor;
                ambientIntensity=RenderSettings.ambientIntensity;ambientProbe=RenderSettings.ambientProbe;reflection=RenderSettings.reflectionIntensity;fogColour=RenderSettings.fogColor;
                clearFlags=game.player.view.clearFlags;cameraColour=game.player.view.backgroundColor;moonEnabled=moon&&moon.enabled;lightingStored=true;if(game.State!=null)game.monster.Disappear();
                var lights=new System.Collections.Generic.List<Light>();
                foreach(var source in FindObjectsByType<Light>(FindObjectsSortMode.None))if(source!=moon&&!source.transform.IsChildOf(game.player.transform)&&!source.GetComponentInParent<CryptTorch>()&&!source.GetComponentInParent<SpatFireball>()&&!source.GetComponentInParent<CryptSkeleton>())lights.Add(source);
                surfaceLights=lights.ToArray();surfaceLightEnabled=new bool[surfaceLights.Length];for(int i=0;i<surfaceLights.Length;i++)surfaceLightEnabled[i]=surfaceLights[i].enabled;
            }
            Underground=underground;
            if(underground)
            {
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.ambientSkyColor=RenderSettings.ambientEquatorColor=RenderSettings.ambientGroundColor=Color.black;
                RenderSettings.ambientIntensity=0;RenderSettings.ambientProbe=new SphericalHarmonicsL2();RenderSettings.reflectionIntensity=0;RenderSettings.fogColor=Color.black;RenderSettings.fogDensity=.012f;
                if(moon)moon.enabled=false;game.player.view.clearFlags=CameraClearFlags.SolidColor;game.player.view.backgroundColor=Color.black;
                foreach(var source in surfaceLights)if(source)source.enabled=false;
                if(game.atmosphere)foreach(var wisp in game.atmosphere.wisps)wisp.enabled=false;
                if(game.ambience)foreach(var source in game.ambience.GetComponentsInChildren<AudioSource>())source.Stop();
            }
            else RestoreEnvironment(game);
        }
        public void RestoreEnvironment(GameSession game)
        {
            StopMusic();
            if(!lightingStored)return;
            RenderSettings.ambientMode=ambientMode;RenderSettings.ambientSkyColor=ambientSky;RenderSettings.ambientEquatorColor=ambientEquator;RenderSettings.ambientGroundColor=ambientGround;
            RenderSettings.ambientIntensity=ambientIntensity;RenderSettings.ambientProbe=ambientProbe;RenderSettings.reflectionIntensity=reflection;RenderSettings.fogColor=fogColour;RenderSettings.fogDensity=ForestAtmosphere.BaseDensity;
            if(moon)moon.enabled=moonEnabled;if(game&&game.player){game.player.view.clearFlags=clearFlags;game.player.view.backgroundColor=cameraColour;}
            if(surfaceLights!=null)for(int i=0;i<surfaceLights.Length;i++)if(surfaceLights[i])surfaceLights[i].enabled=surfaceLightEnabled[i];
            lightingStored=false;Underground=false;
        }
        void OnDisable(){if(owner)RestoreEnvironment(owner);}
    }
}
