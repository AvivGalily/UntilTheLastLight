using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.Editor
{
    public static partial class VisualVerification
    {
        public static void CaptureCemetery()
        {
            ShaderUtil.allowAsyncCompilation=false;Directory.CreateDirectory(Output);EditorSceneManager.OpenScene(ProjectSetup.Root+"/Scenes/ForestGame.unity");
            var game=UnityEngine.Object.FindFirstObjectByType<GameSession>();var crypt=game.cemetery;var c=CemeteryLayout.Centre;
            foreach(var torch in crypt.torches)torch.fire.Simulate(1,true,true);
            game.hud.gameObject.SetActive(false);game.player.hand.gameObject.SetActive(false);game.monster.gameObject.SetActive(false);crypt.Restore();
            Shot(game.player.view,"127-cemetery-among-cabins",c+new Vector3(17,10,-20),c+Vector3.up*.6f,true);
            Shot(game.player.view,"128-cemetery-dated-inscriptions",c+new Vector3(-6.1f,1.65f,-4.9f),c+new Vector3(-6.5f,1,-8),true);
            Shot(game.player.view,"129-central-grave-ledger",c+new Vector3(.9f,2.5f,-5.5f),c+new Vector3(0,.2f,0),true);
            crypt.Restore(new CryptSave{activated=true,slide=CemeteryLayout.SlideSeconds});
            Shot(game.player.view,"130-grave-open-staircase",c+new Vector3(0,1.6f,-4.8f),c+new Vector3(0,-3.5f,4),true);
            Vector3 corridor=CemeteryLayout.Point(0,1);
            void DarkShot(string name,Vector3 position,Vector3 target,bool beam=true)
            {
                game.player.view.transform.position=position;crypt.RefreshEnvironment(game);game.RefreshFlashlightVisual();Shot(game.player.view,name,position,target,beam);
            }
            DarkShot("131-crypt-fork-flashlight",corridor+new Vector3(0,1.7f,-3.3f),CemeteryLayout.Point(0,3)+Vector3.up*1.3f);
            DarkShot("132-crypt-no-light",corridor+new Vector3(0,1.7f,-3.3f),CemeteryLayout.Point(0,3)+Vector3.up*1.3f,false);
            Vector3 enemyPoint=CemeteryLayout.Point(0,2);var enemy=crypt.skeletons[0];
            enemy.Restore(new SkeletonSave{phase=1,health=2,elapsed=.85f,x=enemyPoint.x,y=enemyPoint.y,z=enemyPoint.z,yaw=180});
            DarkShot("133-skeleton-rising-from-stone",enemyPoint+new Vector3(1.1f,1.5f,-3.8f),enemyPoint+Vector3.up*.8f);
            enemy.Restore(new SkeletonSave{phase=2,health=2,x=enemyPoint.x,y=enemyPoint.y,z=enemyPoint.z,yaw=180});enemy.rig.Pose(1,.25f,2,0,0,0,0);
            DarkShot("134-articulated-burial-skeleton",enemyPoint+new Vector3(.9f,1.55f,-3),enemyPoint+Vector3.up*1.05f);
            var boss=crypt.boss;boss.transform.rotation=Quaternion.Euler(0,180,0);
            DarkShot("135-armoured-ossuary-warden",CemeteryLayout.BossPoint+new Vector3(2,2.05f,-4.3f),boss.AimPoint);
            boss.rig.Pose(2,.1f,0,0,1,0,0);
            DarkShot("136-warden-summoning",CemeteryLayout.BossPoint+new Vector3(1,2,-4.7f),boss.AimPoint);
            DarkShot("139-guardian-torchlit-chamber",CemeteryLayout.BossPoint+new Vector3(0,1.7f,-5.5f),boss.AimPoint,false);
            boss.rig.Pose(0,0,0,0,0,0,0,.30f);
            DarkShot("140-guardian-sword-windup",CemeteryLayout.BossPoint+new Vector3(2.5f,2.0f,-4.2f),boss.AimPoint);
            boss.rig.Pose(0,0,0,0,0,0,0,.56f);
            DarkShot("141-guardian-sword-cut",CemeteryLayout.BossPoint+new Vector3(2.5f,2.0f,-4.2f),boss.AimPoint);
            DarkShot("142-catacomb-bone-wall",CemeteryLayout.Point(0,2)+new Vector3(.8f,1.6f,.6f),CemeteryLayout.Point(0,2)+new Vector3(-1.77f,1.55f,0));
            var ammunition=Array.Find(game.items,item=>item.persistentId=="crypt_guardian_shells").transform;
            DarkShot("143-crypt-shotgun-ammunition",ammunition.position+new Vector3(.7f,1.2f,-1),ammunition.position);
            boss.rig.Pose(0,0,0,0,0,0,0,-1,1);
            DarkShot("144-guardian-shotgun-recoil",CemeteryLayout.BossPoint+new Vector3(2.5f,2,-4.2f),boss.AimPoint);
            boss.rig.Pose(0,0,0,0,0,0,0,-1,0,1);boss.fireCharge.enabled=true;boss.fireCharge.intensity=2.8f;
            var fireball=crypt.projectiles[0];fireball.Launch(boss.FireOrigin,boss.FireOrigin+boss.transform.forward*5);fireball.transform.position+=boss.transform.forward*1.3f;
            fireball.flame.Simulate(.22f,true,false,false);fireball.flame.Pause();
            DarkShot("145-guardian-fireball-phase",CemeteryLayout.BossPoint+new Vector3(2.5f,2,-4.2f),boss.AimPoint);
            var point=CemeteryLayout.BossPoint;
            crypt.Restore(new CryptSave{activated=true,slide=CemeteryLayout.SlideSeconds,bossAwake=true,boss=new SkeletonSave{phase=3,health=0,elapsed=1.6f,x=point.x,y=point.y,z=point.z,yaw=180}});
            Vector3 key=crypt.keyVisual.position;
            DarkShot("137-warden-corpse-neck-key",key+new Vector3(.8f,1.1f,-1.25f),key);
            crypt.RestoreEnvironment(game);
            game.RefreshFlashlightVisual();
            Shot(game.player.view,"138-cabin-two-key-locks",ForestLayout.Cabin+new Vector3(2.45f,1.6f,-2.05f),ForestLayout.Cabin+new Vector3(2.45f,1.47f,-3.65f),true);
            Debug.Log("CEMETERY CAPTURE PASS: nineteen URP views: cemetery, inscriptions, stairs, flashlight darkness pair, clear bone silhouettes, fitted armour, sword poses, torchlit guardian chamber, bone walls, ammunition case, shotgun recoil, mouth fire warning and flying fireball, neck key and twin locks.");
            if(Application.isBatchMode)EditorApplication.Exit(0);
        }
    }
}
