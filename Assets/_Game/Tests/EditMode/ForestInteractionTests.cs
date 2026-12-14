using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public sealed class ForestInteractionTests
    {
        [Test] public void InteractionsNeverEnterAPuzzleScreen()
        {
            Assert.IsFalse(System.Enum.IsDefined(typeof(ScreenMode),"Puzzle"));
        }
        [Test] public void WatchStationsFormEightSeparatedPools()
        {
            var center=Vector3.zero;
            for(int i=0;i<8;i++)center+=NightCircle.Station(i)/8;
            for(int i=0;i<8;i++)
            {
                var station=NightCircle.Station(i);
                Assert.Greater(station.z,ForestLayout.Gate.z);
                Assert.AreEqual(15.5f,Vector3.Distance(center,station),.001f);
                var next=NightCircle.Station((i+1)%8);
                Assert.Greater(Vector3.Distance(station,next),2*4.13f);
                Assert.Less(Vector3.Distance(station,next),12f);
                Assert.Greater(NightCircle.Boundary,Vector3.Distance(center,station)+3f);
            }
        }
        [TestCase(1)]
        [TestCase(-1)]
        public void EachCircuitCombinesShortRunsAndOppositeLanterns(int sign)
        {
            var visited=new System.Collections.Generic.HashSet<int>();
            int adjacent=0,across=0;
            for(int i=0;i<8;i++)
            {
                int current=NightCircle.NextStation(i,sign);
                int next=NightCircle.NextStation(i+1,sign);
                Assert.IsTrue(visited.Add(current));
                Assert.AreNotEqual(current,next);
                float distance=Vector3.Distance(NightCircle.Station(current),NightCircle.Station(next));
                if(distance<12)adjacent++;
                if(Mathf.Abs(next-current)==4)
                {
                    Assert.AreEqual(31,distance,.001f);
                    across++;
                }
            }
            Assert.GreaterOrEqual(adjacent,2);
            Assert.GreaterOrEqual(across,2);
            Assert.AreEqual(0,NightCircle.NextStation(8,sign));
        }
        [Test] public void WatchRecordCannotClaimVictoryOrHitsBeforeTheGate()
        {
            var state=new SaveData{checkpoint="Ranger cabin",charge=80,documents=new string[0],pickups=new ItemRecord[0]};
            Assert.DoesNotThrow(()=>SaveService.Validate(state));
            state.watch=new WatchRecord{victory=true};
            Assert.Throws<System.IO.InvalidDataException>(()=>SaveService.Validate(state));
            state.watch=new WatchRecord{reached=true};
            Assert.Throws<System.IO.InvalidDataException>(()=>SaveService.Validate(state));
            state.watch=new WatchRecord{shots=2,hits=3};
            Assert.Throws<System.IO.InvalidDataException>(()=>SaveService.Validate(state));
        }
        [Test] public void RecoveredHeartsAllowMoreThanFourHitsInTheFinale()
        {
            var state=new SaveData{checkpoint="Ranger cabin",documents=new string[0],pickups=new ItemRecord[0]};
            state.watch=new WatchRecord{wounds=7,recovered=5};
            Assert.DoesNotThrow(()=>SaveService.Validate(state));
            state.watch.recovered=8;
            Assert.Throws<System.IO.InvalidDataException>(()=>SaveService.Validate(state));
            state.watch.recovered=2;
            Assert.Throws<System.IO.InvalidDataException>(()=>SaveService.Validate(state));
            state.watch.recovered=-1;
            Assert.Throws<System.IO.InvalidDataException>(()=>SaveService.Validate(state));
        }
        [Test] public void AmbientAndActionCuesAreImportedAsMono()
        {
            foreach(string id in new[]{"hollow","homeward","gate","sidestep","opening","marrow","rupture",
                "valve","carve","latch","snarl","whisper0","whisper1","whisper2"})
            {
                var clip=Resources.Load<AudioClip>("Blackpine/"+id);
                Assert.IsNotNull(clip,id);Assert.AreEqual(1,clip.channels,id);
                Assert.Greater(clip.length,.8f,id);Assert.AreEqual(32000,clip.frequency,id);
            }
        }
    }
}
