using System.Collections.Generic;
using UnityEngine;

namespace Game
{
    public static class CemeteryLayout
    {
        public static readonly Vector3 Centre=new Vector3(-12,0,-48);
        public const float Floor=-6.6f,Cell=4.2f,SlideSeconds=2.4f;
        public static Vector3 TunnelOrigin=>Centre+new Vector3(0,Floor,12.3f);
        public static Vector3 Point(int x,int z)=>TunnelOrigin+new Vector3(x*Cell,0,z*Cell);
        public static Vector3 BossPoint=>Point(3,7);
        public static bool InBossChamber(Vector3 p)=>Mathf.Abs(p.y-Floor)<2.5f&&Mathf.Abs(p.x-BossPoint.x)<Cell*1.5f&&Mathf.Abs(p.z-BossPoint.z)<Cell*1.5f;
        public static readonly Vector2Int[] Cells=MakeCells();
        static Vector2Int[] MakeCells()
        {
            var cells=new HashSet<Vector2Int>();
            for(int z=0;z<=4;z++)cells.Add(new Vector2Int(0,z));
            foreach(var p in new[]{new Vector2Int(-1,1),new Vector2Int(-2,1),new Vector2Int(-3,1),new Vector2Int(-3,2),new Vector2Int(1,1),new Vector2Int(2,1),new Vector2Int(2,2),new Vector2Int(2,3),new Vector2Int(1,3),new Vector2Int(-1,3),new Vector2Int(-2,3),new Vector2Int(-2,4),new Vector2Int(-2,5),new Vector2Int(-3,5),new Vector2Int(1,4),new Vector2Int(2,4),new Vector2Int(3,4),new Vector2Int(3,5)})cells.Add(p);
            for(int x=2;x<=4;x++)for(int z=6;z<=8;z++)cells.Add(new Vector2Int(x,z));
            var result=new List<Vector2Int>(cells);result.Sort((a,b)=>a.y==b.y?a.x.CompareTo(b.x):a.y.CompareTo(b.y));return result.ToArray();
        }
        public static bool Underground(Vector3 p)=>p.y< -1.5f&&p.x>Centre.x-20&&p.x<Centre.x+25&&p.z>Centre.z-5&&p.z<Centre.z+53;
        public static bool InCemetery(Vector3 p,float padding=0)=>Mathf.Abs(p.x-Centre.x)<13+padding&&Mathf.Abs(p.z-Centre.z)<13+padding;
    }
}
