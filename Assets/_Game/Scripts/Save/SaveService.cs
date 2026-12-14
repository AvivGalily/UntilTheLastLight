using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace Game
{


    public sealed class SaveService
    {
        public readonly string Path;
        public bool Exists => File.Exists(Path) || File.Exists(Path + ".bak");
        public SaveService(string path) { Path = path; }
        public static void Validate(SaveData s)
        {
            if (s == null || s.schemaVersion<1||s.schemaVersion>7) throw new InvalidDataException("Unsupported or missing save version.");
            var w=s.watch;
            if(w!=null&&(w.victory&&(!w.reached||!s.completed)||w.reached&&(!s.cryptUnlocked||!s.gateUnlocked)
                ||!float.IsFinite(w.seconds)||w.seconds<0||w.shots<0||w.hits<0||w.hits>w.shots||w.kills<0||w.skeletonKills<0||w.skeletonKills>w.hits
                ||w.recovered<0||w.wounds<w.recovered||w.wounds-w.recovered>NightCircle.MaxHearts||w.lights<0))
                throw new InvalidDataException("Invalid north gate encounter.");
            if(!float.IsFinite(s.swordRecovery)||s.swordRecovery<0||s.swordRecovery>5)throw new InvalidDataException("Invalid sword wound window.");
            if(s.schemaVersion>=7)
            {
                var c=s.crypt;
                if(c==null||c.boss==null||c.enemies==null||c.enemies.Length>8||!float.IsFinite(c.slide)||c.slide<0||c.slide>CemeteryLayout.SlideSeconds
                    ||!c.activated&&c.slide!=0||!float.IsFinite(c.spawnTimer)||c.spawnTimer<0||c.spawnTimer>60||!float.IsFinite(c.summonTimer)||c.summonTimer<0||c.summonTimer>60
                    ||c.sequence<0||c.sequence>1000000||s.cryptKey&&c.boss.health!=0||s.cryptUnlocked&&(!s.cryptKey||!s.powerOn)||s.completed&&!s.cryptUnlocked)
                    throw new InvalidDataException("Invalid cemetery progress or second gate lock.");
                ValidateSkeleton(c.boss,8);foreach(var enemy in c.enemies)ValidateSkeleton(enemy,2);
                if(c.bossAwake&&c.boss.phase<2||!c.bossAwake&&c.boss.phase!=0)throw new InvalidDataException("Invalid crypt guardian phase.");
            }
            if(s.schemaVersion>=6)
            {
                var r=s.research;
                if(r==null||r.phase<0||r.phase>5||r.health<0||r.health>4||!float.IsFinite(r.elapsed)||r.elapsed<0||r.elapsed>600
                    ||!float.IsFinite(r.x)||!float.IsFinite(r.y)||!float.IsFinite(r.z)||!float.IsFinite(r.yaw)
                    ||Math.Abs(r.x)>1000||Math.Abs(r.y)>100||Math.Abs(r.z)>1000
                    ||(r.phase==5)!=(r.health==0)||(r.phase<4&&r.health!=4)
                    ||s.gateKey&&r.phase!=5||s.gateUnlocked&&(!s.gateKey||!s.powerOn)||s.completed&&!s.gateUnlocked
                    ||!float.IsFinite(s.aquaticRecovery)||s.aquaticRecovery<0||s.aquaticRecovery>5)
                    throw new InvalidDataException("Invalid research encounter or gate lock state.");
            }
            if(s.schemaVersion>=5&&(s.loadedShells<0||s.loadedShells>2||s.spareShells<0||s.spareShells>30||s.weapon<0||s.weapon>1||!float.IsFinite(s.fireRecovery)||s.fireRecovery<0||s.fireRecovery>10||(!s.shotgun&&(s.loadedShells!=0||s.weapon==1))||(s.headIntroduced&&!s.headUnlocked)))throw new InvalidDataException("Invalid Norton encounter state.");
            if(s.schemaVersion>=4&&s.flashlightFaulted&&(!s.forestEncounterSeen||s.flashlightOn||s.charge!=0))throw new InvalidDataException("Invalid flashlight circuit state.");
            if (s.scene != "ForestGame" || s.spawnId != "ranger_cabin" || string.IsNullOrWhiteSpace(s.checkpoint)) throw new InvalidDataException("Unknown checkpoint.");
            if (!float.IsFinite(s.charge) || s.charge < 0 || s.charge > 100 || !float.IsFinite(s.activeSeconds) || s.activeSeconds < 0 || s.batteries < 0 || s.batteries > 6) throw new InvalidDataException("Invalid resources.");
            if (s.documents == null || s.pickups == null || (s.completed && !s.powerOn) || (s.powerOn && s.fuse)) throw new InvalidDataException("Invalid quest state.");
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var item in s.pickups)
                if (item == null || string.IsNullOrEmpty(item.id) || !ids.Add(item.id) || item.remaining < 0 || item.remaining > 6) throw new InvalidDataException("Invalid pickup state.");
            if(s.schemaVersion>=3)
            {
                if(s.deadWolves==null||s.deadWolves.Length>12)throw new InvalidDataException("Invalid wolf state.");
                ids.Clear();foreach(var id in s.deadWolves)if(string.IsNullOrEmpty(id)||!ids.Add(id))throw new InvalidDataException("Invalid wolf identity.");
            }
        }
        static void ValidateSkeleton(SkeletonSave s,int max)
        {
            if(s==null||s.phase<0||s.phase>3||s.health<0||s.health>max||(s.health==0)!=(s.phase==3)
                ||s.phase==0&&s.health!=max||!float.IsFinite(s.elapsed)||s.elapsed<0||s.elapsed>1000000
                ||!float.IsFinite(s.x)||!float.IsFinite(s.y)||!float.IsFinite(s.z)||!float.IsFinite(s.yaw)
                ||Math.Abs(s.x)>1000||Math.Abs(s.y)>100||Math.Abs(s.z)>1000
                ||!float.IsFinite(s.fireCooldown)||s.fireCooldown<0||s.fireCooldown>4)
                throw new InvalidDataException("Invalid crypt skeleton state.");
        }
        SaveData Read(string path)
        {
            string json = File.ReadAllText(path);
            if (!json.Contains("\"schemaVersion\"") || !json.Contains("\"charge\"") || !json.Contains("\"pickups\"")) throw new InvalidDataException("Save is missing required fields.");
            var s = JsonUtility.FromJson<SaveData>(json); Validate(s);
            // Version 1 did not have a discoverable map; keep existing progress and add discovery.
            if(s.schemaVersion==1){s.mapAcquired=false;s.schemaVersion=2;}
            if(s.schemaVersion==2){s.axe=false;s.deadWolves=new string[0];s.schemaVersion=3;}
            if(s.schemaVersion==3){s.forestEncounterSeen=s.flashlightFaulted=false;s.schemaVersion=4;}
            if(s.schemaVersion==4){s.shotgun=s.headUnlocked=s.headIntroduced=false;s.loadedShells=s.spareShells=s.weapon=0;s.fireRecovery=0;s.schemaVersion=5;}
            if(s.schemaVersion==5)
            {
                s.research=new ResearchSave();s.gateKey=s.gateUnlocked=s.completed;s.aquaticRecovery=0;
                if(s.completed){s.research.phase=5;s.research.health=0;}
                s.schemaVersion=6;
            }
            if(s.schemaVersion==6)
            {
                s.crypt=new CryptSave();s.cryptKey=s.cryptUnlocked=s.completed;
                if(s.completed)
                {
                    s.crypt.activated=s.crypt.bossAwake=true;s.crypt.slide=CemeteryLayout.SlideSeconds;
                    var point=CemeteryLayout.BossPoint;s.crypt.boss=new SkeletonSave{phase=3,health=0,elapsed=2,x=point.x,y=point.y,z=point.z};
                }
                s.schemaVersion=7;
            }
            return s;
        }
        public SaveData Load(out string message)
        {
            try { var s = Read(Path); message = "Checkpoint loaded."; return s; }
            catch (Exception primary) when (primary is IOException || primary is ArgumentException || primary is InvalidDataException)
            {
                try { var s = Read(Path + ".bak"); message = "Primary save was unreadable. Recovered the last valid backup."; return s; }
                catch (Exception backup) when (backup is IOException || backup is ArgumentException || backup is InvalidDataException)
                { throw new InvalidDataException("No valid checkpoint could be loaded. Your files were kept intact.", primary); }
            }
        }
        public void Write(SaveData data)
        {
            Validate(data);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(data, true));
            string temp = Path + ".tmp";
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            { file.Write(bytes, 0, bytes.Length); file.Flush(true); }
            if (File.Exists(Path))
            {
                bool valid = false;
                try { Read(Path); valid = true; } catch (Exception e) when (e is IOException || e is ArgumentException || e is InvalidDataException) { }
                // Never replace a healthy backup with a corrupt primary.
                // A Windows file watcher may briefly hold the old checkpoint.
                // Retry only the atomic replacement. Never delete the old save.
                for(int attempt=0;;attempt++)
                {
                    try { File.Replace(temp,Path,valid?Path+".bak":null);break; }
                    catch(IOException) when(attempt<4&&File.Exists(temp)&&File.Exists(Path))
                    { System.Threading.Thread.Sleep(8<<attempt); }
                }
            }
            else File.Move(temp, Path);
        }
    }
}
