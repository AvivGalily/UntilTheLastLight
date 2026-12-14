using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game
{
    public sealed partial class GameHud
    {
        GameObject fightFrame,scope,letterbox,health;
        Image lifeFill,timeFill,curtain,recoveryFill;
        RectTransform bearing;
        TMP_Text watchName,tally,meter,caption,mark,guide,skip;
        readonly Image[] hearts=new Image[NightCircle.MaxHearts];
        void MakeWatch()
        {
            fightFrame=Node("Last watch",hudRoot.transform);Stretch(fightFrame);
            scope=Node("Clearing",fightFrame.transform);Stretch(scope);
            health=Node("Brood mother",fightFrame.transform);Stretch(health);
            letterbox=Node("Arrival",fightFrame.transform);Stretch(letterbox);
            var ink=new Color(.011f,.015f,.018f,.79f);
            TMP_Text Label(GameObject parent,string label,int x,int y,int w,int h,int size,Color shade)
            {
                var t=Text(label,parent.transform,new Vector2(x,-y),new Vector2(w,h),size,shade);
                t.alignment=TextAlignmentOptions.Center;
                var shadow=t.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(1,-2);
                shadow.effectColor=new Color(0,0,0,.89f);
                return t;
            }
            Stripe("Backing",health.transform,593,43,734,74,ink);
            watchName=Label(health,"Title",633,48,654,38,24,cream);
            Stripe("Bone",health.transform,611,89,698,11,new Color(.19f,.104f,.074f));
            lifeFill=Stripe("Health",health.transform,611,89,698,11,gold);
            for(int i=1;i<NightCircle.MaxHealth;i++)Stripe("Notch",health.transform,611+i*698f/NightCircle.MaxHealth,89,i%5==0?3:1,11,ink);
            Stripe("Lamp",scope.transform,721,133,478,56,ink);
            meter=Label(scope,"Lamp timer",725,134,470,45,21,cream);
            timeFill=Stripe("Time",scope.transform,721,184,478,4,gold);
            Stripe("Status",scope.transform,63,915,318,96,ink);
            tally=Label(scope,"Status line",67,917,310,44,20,cream);
            for(int i=0;i<hearts.Length;i++)hearts[i]=Stripe("Vitality",scope.transform,81+i*72,969,66,10,gold);
            recoveryFill=Stripe("Heart recovery",scope.transform,81,969,0,10,new Color(.32f,.91f,.68f));
            Stripe("Heading",scope.transform,619,902,682,65,ink);
            guide=Label(scope,"Instructions",632,902,656,65,23,cream);
            bearing=Stripe("Route bearing",scope.transform,550,902,65,65,ink).rectTransform;
            bearing.pivot=new Vector2(.5f,.5f);
            bearing.anchoredPosition=new Vector2(582,-934);
            var turquoise=new Color(.24f,.88f,1);
            Stripe("Needle",bearing,30,14,5,36,turquoise);
            for(int side=-1;side<=1;side+=2)
            {
                var fin=Stripe("Arrow",bearing,30,13,5,20,turquoise).rectTransform;
                fin.localRotation=Quaternion.Euler(0,0,side*43);
            }
            mark=Label(scope,"Aim",938,517,44,46,24,cream);
            Stripe("Upper mask",letterbox.transform,0,0,1920,102,Color.black);
            Stripe("Lower mask",letterbox.transform,0,978,1920,102,Color.black);
            skip=Label(letterbox,"Skip",1507,1002,372,43,19,gold);
            caption=Label(letterbox,"Subtitle",278,987,1364,79,27,cream);
            curtain=Stripe("Cut",letterbox.transform,0,0,1920,1080,Color.clear);
        }
        void ShowWatch(NightCircle w)
        {
            if(!fightFrame)MakeWatch();
            fightFrame.SetActive(true);
            Put(objective,"");Put(resources,"");Put(prompt,"");
            Put(warning,"");Put(message,"");vignette.color=Color.clear;
            bool film=w.State==NightCircle.Phase.Crossing;
            scope.SetActive(w.Fighting);health.SetActive(w.Fighting);
            letterbox.SetActive(!w.Fighting);
            if(!w.Fighting)
            {
                string id=film?w.Age<1.5f?"watch_north":w.Age<4.5f?"watch_found":"watch_wake":
                    w.State==NightCircle.Phase.Split?"watch_split":"watch_fall";
                Put(caption,T(id));Put(skip,film?T("watch_skip"):"");
                curtain.color=new Color(0,0,0,w.Fade);
            }
            if(film)return;
            bool one=w.State==NightCircle.Phase.Hunt;
            Put(watchName,T(one?"watch_first":w.State==NightCircle.Phase.Split?"watch_molt":"watch_second",w.HP,NightCircle.MaxHealth));
            lifeFill.color=one?new Color(.87f,.46f,.23f):new Color(.97f,.23f,.084f);
            lifeFill.rectTransform.sizeDelta=new Vector2(698f*w.HP/NightCircle.MaxHealth,11);
            if(!w.Fighting)return;
            Put(mark,game.Combat.Mark>0?"×":"+");mark.color=game.Combat.Mark>0?gold:cream;
            Put(tally,T(w.Cooling>0?"watch_cool":"watch_gear"));
            for(int i=0;i<hearts.Length;i++)hearts[i].color=i<w.Hearts?cream:new Color(.231f,.137f,.113f);
            recoveryFill.rectTransform.anchoredPosition=new Vector2(81+w.Hearts*72,-969);
            recoveryFill.rectTransform.sizeDelta=new Vector2(66*w.Recovery,10);
            timeFill.rectTransform.sizeDelta=new Vector2(478*w.Remaining/5f,4);
            bool lit=w.Remaining>0;
            Put(meter,lit?T(w.Safe?"watch_safe":"watch_exposed",w.Remaining):T("watch_dark"));
            bool navigating=w.Guiding&&!w.CanLight;
            bearing.gameObject.SetActive(navigating);
            if(w.CanLight)Put(guide,T("watch_light",w.Suggested+1));
            else if(!navigating)Put(guide,T("watch_shoot"));
            else
            {
                var delta=game.player.transform.InverseTransformPoint(w.Waypoint);delta.y=0;
                bearing.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
                string direction=delta.z<-.65f*delta.magnitude?"behind":Mathf.Abs(delta.x)<.36f*delta.magnitude?"ahead":delta.x<0?"left":"right";
                string key=w.NeedsCenter?"watch_center":!lit&&w.Nearby>=0&&w.Nearby!=w.Last?"watch_used":"watch_next";
                Put(guide,T(key,T(direction),Mathf.RoundToInt(delta.magnitude),w.Suggested+1));
            }
            if(game.visualWarnings)
                Put(warning,w.RockWarning?T(w.Safe?"watch_shelter":"watch_stones"):w.Warning?T("watch_charge"):w.Casting?T("watch_flame"):"");
            if(!lit&&game.Message==T("watch_hide"))Put(message,"\n"+game.Message);
        }
        void ShowRecord()
        {
            var s=game.Finale?.Record;
            Put(heading,T("complete_title"));Put(eyebrow,T("complete_eyebrow"));Put(footer,"");
            if(s!=null&&s.victory)
            {
                string Clock(float seconds)=>TimeSpan.FromSeconds(seconds).ToString(@"hh\:mm\:ss");
                body.fontSize=29;
                Put(body,T("watch_results",Clock(game.ActiveSeconds),Clock(s.seconds),s.lights,s.kills,
                    s.hits,s.shots,Mathf.RoundToInt(100f*s.hits/Mathf.Max(1,s.shots)),s.wounds,game.Documents.Count,s.skeletonKills,s.recovered));
            }
            else Put(body,T("complete_body",TimeSpan.FromSeconds(game.ActiveSeconds).ToString(@"mm\:ss"),game.Documents.Count));
            Choice(0,T("main"),game.ReturnToTitle);Choice(1,T("again"),game.StartNew);
        }
    }
}
