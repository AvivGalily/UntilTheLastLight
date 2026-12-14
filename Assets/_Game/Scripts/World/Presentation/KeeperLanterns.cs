using System.Collections.Generic;
using UnityEngine;
using static Game.FoundryMesh;
using static UnityEngine.Mathf;

namespace Game
{
    internal sealed class KeeperLanterns
    {
        internal readonly Mesh Cage,Pillar;
        internal readonly Material Metal,On,Off,Ready,Spent;
        public KeeperLanterns(List<Object> owned)
        {
            Metal=FinishMaterial("Blued steel",owned,0,0);
            On=FinishMaterial("Warm fluted glass",owned,0,4.8f);
            Off=FinishMaterial("Cold glass",owned,0,0);
            Ready=FinishMaterial("Pilot light",owned,0,.74f);
            Spent=FinishMaterial("Shuttered",owned,0,.035f);
            var b=new FoundryMesh();
            var steel=C(.062f,.083f,.09f);var copper=C(.38f,.18f,.064f);
            var dark=C(.02f,.031f,.036f);var glass=C(1,.41f,.085f,1);
            var o=Vector3.zero;
            b.Lathe(o,glass,48,-.203f,.03f,-.193f,.11f,-.165f,.135f,-.105f,.151f,-.043f,.154f,.076f,.14f,.153f,.118f,.192f,.106f);
            b.Lathe(o,steel,40,-.314f,0,-.31f,.091f,-.29f,.108f,-.279f,.156f,-.26f,.162f,-.208f,.146f,-.196f,.177f,-.181f,.177f,-.18f,0);
            b.Lathe(o,dark,40,.158f,0,.161f,.135f,.189f,.147f,.236f,.109f,.266f,.075f);
            b.Lathe(o,steel,48,.207f,0,.202f,.223f,.219f,.228f,.234f,.215f,.257f,.149f,.306f,.089f,.338f,.084f,.35f,.058f,.35f,0);
            foreach(float y in new[]{-.28f,-.199f,.167f,.221f,.322f})
            {
                float r=y>.31f?.087f:y>.2f?.23f:y>0?.144f:y>-.24f?.178f:.158f;
                b.Lathe(o,copper,40,y-.005f,r-.007f,y,r,y+.007f,r,y+.01f,r-.009f);
            }
            for(int j=0;j<12;j++)
            {
                var d=Rad(PI*j/6);
                b.Bend(d*.158f-Vector3.up*.187f,d*.184f,d*.144f+Vector3.up*.214f,.009f,.006f,.009f,steel,dark,7,6);
                b.Oval(d*.154f-Vector3.up*.237f,Vector3.one*.011f,copper,8);
                b.Oval(d*.126f+Vector3.up*.257f,Vector3.one*.011f,dark,8);
                b.Rod(d*.09f+Vector3.up*.299f,d*.205f+Vector3.up*.234f,.005f,steel,5);
            }
            for(int j=-1;j<2;j++)
            {
                float y=j*.094f,r=.169f-y*.058f;
                b.Lathe(o,steel,40,y-.007f,r-.004f,y-.005f,r,y+.005f,r,y+.007f,r-.004f);
            }
            b.Lathe(o,copper,20,.343f,.056f,.377f,.04f,.381f,0);
            Cage=b.Finish("Keeper lantern • spun shade and wire guard",owned);

            b.Lathe(o,steel,24,0,.19f,.07f,.19f,.09f,.148f,.21f,.122f,.29f,.089f,1.76f,.071f,1.82f,.126f,1.85f,.119f,1.88f,.069f,1.88f,0);
            for(int i=0;i<6;i++)
            {
                float y=i==0?.25f:i==5?1.8f:.41f+i*.25f;
                b.Lathe(o,i==0||i==5?copper:dark,24,y-.024f,.072f,y-.019f,.101f,y,.103f,y+.019f,.073f);
            }
            for(int i=0;i<8;i++)b.Oval(.16f*Rad(PI*i/4)+Vector3.up*.072f,V(.014f,.013f,.014f),copper,8);
            Pillar=b.Finish("Cast iron fluted column",owned);
        }
        public void Install(GameSession game,List<Object> owned)
        {
            var b=new FoundryMesh();
            var dark=C(.049f,.057f,.072f);var copper=C(.27f,.117f,.037f);
            for(int i=0;i<11;i++)
            {
                float y=.412f+.127f*i;
                b.Oval(V(0,y,0),i%2==0?V(.036f,.089f,.015f):V(.015f,.089f,.036f),dark,10);
            }
            b.Lathe(Vector3.zero,dark,28,1.65f,.017f,1.78f,.085f,1.81f,.16f,1.85f,.164f);
            var pendant=b.Finish("Pendant and ceiling rose",owned);
            for(int side=-1;side<=1;side+=2)
            {
                b.Rod(V(side*.082f,-.22f,-.425f),V(side*.082f,.46f,-.425f),.024f,dark);
                b.Bend(V(side*.082f,-.121f,-.425f),V(side*.079f,.34f,-.37f),V(0,.39f,0),.026f,.019f,.022f,copper,dark);
            }
            b.Rod(V(0,.38f,-.46f),V(0,.38f,.02f),.038f,dark);
            var bracket=b.Finish("Porch bracket",owned);
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(r.name=="Shelter lamp post")r.enabled=false;
            // Keep the interaction volumes. Fit a bolted housing and indicator
            // to each one in normalized box space.
            b.Panel(Vector3.zero,V(.92f,.93f,.82f),dark,Quaternion.identity);
            b.Panel(V(0,.46f,0),V(1.043f,.115f,.948f),C(.133f,.122f,.084f),Quaternion.identity);
            foreach(int s in new[]{1,-1})
            {
                b.Panel(V(0,.014f,s*.425f),V(.806f,.774f,.055f),C(.113f,.157f,.126f),Quaternion.identity);
                b.Panel(V(0,.193f,s*.47f),V(.573f,.201f,.061f),dark,Quaternion.identity);
                b.Panel(V(0,.195f,s*.51f),V(.471f,.092f,.013f),C(1,.48f,.09f,.95f),Quaternion.identity);
                for(int j=0;j<5;j++)b.Panel(V(-.226f+j*.113f,.193f,s*.52f),V(.014f,.125f,.012f),dark,Quaternion.identity);
                for(int j=0;j<4;j++)b.Oval(V(.352f*(j<2?1:-1),.323f*(j%2==0?1:-1),s*.468f),V(.029f,.029f,.021f),copper,8);
                b.Oval(V(-.061f,-.105f,s*.481f),V(.109f,.104f,.055f),dark,14);
                b.Rod(V(-.061f,-.105f,s*.524f),V(.175f,-.187f,s*.55f),.04f,copper);
                b.Rod(V(.175f,-.187f,s*.54f),V(.175f,-.187f,s*.671f),.051f,dark);
            }
            var housing=b.Finish("Weatherproof switch box",owned);
            foreach(var item in game.items)
            {
                if(item.kind!=ItemKind.EmergencyCharger&&item.kind!=ItemKind.ExitGate)continue;
                if(item.TryGetComponent<MeshRenderer>(out var r))r.enabled=false;
                Place(housing,On,item.transform,Vector3.zero,false);
                if(item.kind==ItemKind.ExitGate)
                {
                    var stand=Place(Pillar,Metal,game.transform,Vector3.zero,false);
                    stand.transform.position=item.transform.position-Vector3.up*1.30f;
                    stand.transform.localScale=V(.87f,.62f,.87f);
                }
            }
            foreach(var s in game.shelters)
            {
                if(!s||!s.lamp)continue;
                foreach(var f in s.fixtures)if(f)f.enabled=false;
                var center=s.transform;bool cabin=s.persistentId.EndsWith("_shelter");
                var fixture=Place(Cage,On,center,Vector3.zero,false);
                MeshRenderer porch=null;Light amber=null;
                if(cabin)
                {
                    Place(pendant,Metal,center,Vector3.zero,false);
                    var mount=V(-2.17f,-.22f,4.57f);
                    porch=Place(Cage,On,center,mount,false);
                    Place(bracket,Metal,center,mount,false);
                    amber=Node("Porch wash",center,mount+V(0,-.17f,.05f)).gameObject.AddComponent<Light>();
                    amber.range=6.9f;amber.intensity=5.1f;amber.color=new Color(1,.54f,.24f);
                    amber.shadows=LightShadows.None;
                }
                else
                {
                    var post=Place(Pillar,Metal,center,Vector3.down*center.position.y,false);
                    post.transform.localScale=V(1,(center.position.y-.297f)/1.88f,1);
                }
                void Apply(bool lit)
                {
                    fixture.sharedMaterial=lit?On:Off;
                    if(porch)porch.sharedMaterial=fixture.sharedMaterial;
                    if(amber)amber.enabled=lit;
                }
                s.FixtureChanged=Apply;Apply(s.powered);
            }
        }
    }
}
