using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
namespace Game.Tests
{
    public sealed class CemeteryTests
    {
        static SaveData Snapshot()=>new SaveData{checkpoint="Cemetery",charge=50,documents=Array.Empty<string>(),pickups=Array.Empty<ItemRecord>()};
        [TestCase(4.99f,true)][TestCase(5f,false)][TestCase(5.01f,false)]
        public void SwordBlowsUseStrictFiveSecondWindowEvenDuringOrdinaryHitImmunity(float gap,bool fatal)
        {
            var player=new PlayerCondition();player.Restore(false);Assert.True(player.HitSword());Assert.False(player.Dead);
            player.Tick(gap,false,new PlayerTuning());Assert.True(player.HitSword());Assert.That(player.Dead,Is.EqualTo(fatal));
        }
        [Test]public void PausingAndSavingPreserveSwordWoundWithoutCorruptingOlderSaves()
        {
            var player=new PlayerCondition();player.HitSword();player.Tick(0,false,new PlayerTuning());Assert.That(player.SwordRecoveryRemaining,Is.EqualTo(5));
            var data=Snapshot();data.swordRecovery=3.2f;var restored=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));SaveService.Validate(restored);
            player.Restore(false,0,0,restored.swordRecovery);Assert.True(player.HitSword());Assert.True(player.Dead);
            data.swordRecovery=float.NaN;Assert.Throws<InvalidDataException>(()=>SaveService.Validate(data));
        }
        [Test]public void BranchingLayoutIsConnectedAndHasMultipleJunctionsAndALoop()
        {
            var all=new HashSet<Vector2Int>(CemeteryLayout.Cells);var seen=new HashSet<Vector2Int>();var queue=new Queue<Vector2Int>();queue.Enqueue(Vector2Int.zero);int edges=0,forks=0;
            while(queue.Count>0)
            {
                var p=queue.Dequeue();if(!seen.Add(p))continue;int exits=0;
                foreach(var d in new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down})if(all.Contains(p+d)){exits++;queue.Enqueue(p+d);}
                edges+=exits;if(exits>=3)forks++;
            }
            Assert.That(seen.Count,Is.EqualTo(all.Count));Assert.True(seen.Contains(new Vector2Int(3,7)));Assert.That(forks,Is.GreaterThanOrEqualTo(3));Assert.That(edges/2,Is.GreaterThanOrEqualTo(all.Count));
        }
        [Test]public void CemeterySaveRejectsUnbeatenBossKeysAndImpossibleLocks()
        {
            var data=Snapshot();SaveService.Validate(data);data.cryptKey=true;Assert.Throws<InvalidDataException>(()=>SaveService.Validate(data));
            data.crypt.bossAwake=true;data.crypt.boss=new SkeletonSave{phase=3,health=0,elapsed=2};SaveService.Validate(data);
            data.cryptUnlocked=true;Assert.Throws<InvalidDataException>(()=>SaveService.Validate(data));data.powerOn=true;SaveService.Validate(data);
            data.crypt.boss.health=9;Assert.Throws<InvalidDataException>(()=>SaveService.Validate(data));
        }
        [TestCase(false)][TestCase(true)]public void VersionSixMigrationKeepsProgressAndOnlyCompletedGamesGetLegacyKeys(bool completed)
        {
            string folder=Path.Combine(Path.GetTempPath(),"CryptMigration-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
            try
            {
                var data=Snapshot();data.schemaVersion=6;data.completed=completed;data.powerOn=true;data.gateKey=data.gateUnlocked=true;data.research.phase=5;data.research.health=0;
                string path=Path.Combine(folder,"save.json");File.WriteAllText(path,JsonUtility.ToJson(data));var loaded=new SaveService(path).Load(out _);
                Assert.That(loaded.schemaVersion,Is.EqualTo(7));Assert.True(loaded.gateKey&&loaded.powerOn);Assert.That(loaded.cryptKey,Is.EqualTo(completed));Assert.That(loaded.cryptUnlocked,Is.EqualTo(completed));Assert.That(loaded.crypt.boss.health,Is.EqualTo(completed?0:8));SaveService.Validate(loaded);
            }
            finally{Directory.Delete(folder,true);}
        }
        [Test]public void SkeletonAnatomyHasMappedBoneSurfacesAndThreeReducingDistanceTiers()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Generated/Cemetery/Buried skeleton.prefab");Assert.NotNull(prefab);
            var rig=prefab.GetComponent<SkeletonPresentation>();Assert.That(rig.fragments.Length,Is.GreaterThan(14));Assert.That(rig.thighs.Length,Is.EqualTo(2));Assert.NotNull(rig.jaw);
            var lods=prefab.GetComponent<LODGroup>().GetLODs();Assert.That(lods.Length,Is.EqualTo(3));
            long Count(LOD lod)=>lod.renderers.Sum(r=>(long)r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3);
            Assert.That(Count(lods[0]),Is.GreaterThan(6000));Assert.That(Count(lods[1]),Is.LessThan(Count(lods[0])));Assert.That(Count(lods[2]),Is.LessThan(Count(lods[1])));
            foreach(var renderer in lods[0].renderers){var mesh=renderer.GetComponent<MeshFilter>().sharedMesh;Assert.That(mesh.uv.Length,Is.EqualTo(mesh.vertexCount));Assert.NotNull(renderer.sharedMaterial.GetTexture("_BaseMap"));}
        }
        [Test]public void PartialLedgerAndWoundedGuardianRoundTripWithoutRespawning()
        {
            var data=Snapshot();data.crypt.activated=true;data.crypt.slide=1.17f;data.crypt.bossAwake=true;data.crypt.boss=new SkeletonSave{phase=2,health=3,x=1,y=-6.6f,z=3,fireCooldown=2.73f};data.crypt.enemies=new[]{new SkeletonSave{phase=3,health=0,elapsed=1.4f}};
            var copy=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(data));SaveService.Validate(copy);Assert.That(copy.crypt.slide,Is.EqualTo(1.17f));Assert.That(copy.crypt.boss.health,Is.EqualTo(3));Assert.That(copy.crypt.boss.fireCooldown,Is.EqualTo(2.73f));Assert.Zero(copy.crypt.enemies[0].health);
        }
        [TestCase(-.1f)][TestCase(4.01f)][TestCase(float.NaN)]public void InvalidGuardianFireCountdownIsRejected(float remaining)
        {var data=Snapshot();data.crypt.boss.fireCooldown=remaining;Assert.Throws<InvalidDataException>(()=>SaveService.Validate(data));}
    }
}
