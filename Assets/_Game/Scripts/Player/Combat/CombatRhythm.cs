using UnityEngine;

namespace Game
{
    public sealed class CombatRhythm
    {
        Component opening;
        float window,hitTime;
        public float Pressure {get;private set;}
        public bool Incoming {get;private set;}
        public bool Ranged {get;private set;}
        public string Direction {get;private set;}
        public bool Finisher {get;private set;}
        public bool CounterReady=>window>0&&opening;
        public float Mark=>Mathf.Clamp01(hitTime/.14f);
        public void Reset()
        {
            Pressure=window=hitTime=0;opening=null;Incoming=Ranged=Finisher=false;
        }
        public void Tick(float dt)
        {
            hitTime=Mathf.Max(0,hitTime-dt);
            window=Mathf.Max(0,window-dt);
            if(window==0)opening=null;
        }
        // Only a close, committed melee contact can open a counter window.
        public bool Avoid(GameSession game,Component attacker,float distance,float reach)
        {
            if(!game.player.Evading||game.player.ActualSpeed<1||distance>reach+1.85f)return false;
            opening=attacker;window=1.65f;game.Sound?.Dodge();return true;
        }
        public bool Consume(Component target)
        {
            if(!CounterReady||target!=opening)return false;
            window=0;opening=null;return true;
        }
        public void Contact(GameSession g,Vector3 point,bool fatal,bool bone)
        {
            hitTime=fatal?.34f:.19f;Finisher=fatal;
            g.Sound?.Impact(point,bone,fatal);
            g.Look?.Impact(point,bone,fatal);
        }
        public void Scan(GameSession g)
        {
            Pressure=0;Incoming=Ranged=false;
            var eye=g.player.view.transform;
            float warningDistance=100;
            void Track(Vector3 p,bool preparing,bool fire=false)
            {
                Vector3 offset=p-eye.position;
                float distance=offset.magnitude;
                if(distance>21||!g.Protection.Clear(eye.position,p))return;
                Pressure=Mathf.Max(Pressure,Mathf.InverseLerp(21,2,distance));
                if((!preparing&&!fire)||distance>warningDistance)return;
                warningDistance=distance;Incoming=true;Ranged=fire;
                Vector3 local=g.player.transform.InverseTransformDirection(offset.normalized);
                Direction=local.z<-.5f?"behind":local.x<-.55f?"left":local.x>.55f?"right":"ahead";
            }
            if(g.cemetery&&g.cemetery.Underground)
            {
                var boss=g.cemetery.boss;
                if(boss.CanBeHit)Track(boss.AimPoint,boss.Preparing,boss.FireWarning>.05f);
                foreach(var s in g.cemetery.skeletons)if(s.CanBeHit)Track(s.AimPoint,s.Preparing);
                return;
            }
            if(g.norton)foreach(var h in g.norton.enemies)
                if(h.Alive&&h.gameObject.activeSelf)Track(h.AimPoint,h.Preparing,h.ChargingFire);
            if(g.IsSafe)return;
            if(g.researchSpecimen&&g.researchSpecimen.monster.CanBeHit)
            {
                var beast=g.researchSpecimen.monster;
                Track(beast.AimPoint,beast.Preparing);
            }
            foreach(var wolf in g.wolves)if(wolf.Alive)Track(wolf.transform.position+Vector3.up*.7f,wolf.Preparing);
        }
    }
}
