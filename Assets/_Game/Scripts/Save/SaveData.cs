using System;
namespace Game
{
    [Serializable] public sealed class SaveData
    {
        public int schemaVersion = 7;
        public WatchRecord watch;
        public string build = "M2-0.16.1", scene = "ForestGame", checkpoint, spawnId = "ranger_cabin";
        public float charge, activeSeconds;
        public bool flashlightOn, fuse, powerOn, wounded, completed;
        public int batteries, seed = 1407;
        public string[] documents;
        public ItemRecord[] pickups;
        public bool tutorialRepelled;
        public bool introCompleted;
        public bool mapAcquired;
        public bool axe;
        public bool forestEncounterSeen,flashlightFaulted;
        public bool shotgun,headUnlocked,headIntroduced;
        public int loadedShells,spareShells,weapon;
        public float fireRecovery;
        public float aquaticRecovery;
        public float swordRecovery;
        public bool gateKey,gateUnlocked;
        public ResearchSave research=new ResearchSave();
        public bool cryptKey,cryptUnlocked;
        public CryptSave crypt=new CryptSave();
        public string[] deadWolves=new string[0];
    }
    [Serializable] public sealed class ResearchSave
    {
        public int phase,health=4;
        public float elapsed,x,y,z,yaw;
    }
    [Serializable] public sealed class CryptSave
    {
        public bool activated,bossAwake;
        public float slide,spawnTimer=5,summonTimer=5;
        public int sequence;
        public SkeletonSave boss=new SkeletonSave{health=8};
        public SkeletonSave[] enemies=new SkeletonSave[0];
    }
    [Serializable] public sealed class SkeletonSave
    {
        public int phase,health=2;
        public float elapsed,x,y,z,yaw,fireCooldown;
    }
}
