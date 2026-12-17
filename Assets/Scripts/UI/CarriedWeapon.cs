using ThreeDragons.Core;
using UnityEngine;

namespace ThreeDragons.UI
{
    // The display follows the inventory across gifts, sales and the rotating inn guests.
    public sealed class CarriedWeapon:MonoBehaviour
    {
        GameState state;
        string officer,current;
        Transform weapon,pair;
        float next;
        public void Watch(GameState game,string id)
        {
            state=game;officer=id;
            Refresh();
        }
        void OnEnable(){if(state!=null)Refresh();}
        void Update(){if(Time.unscaledTime>=next)Refresh();}
        void Refresh()
        {
            next=Time.unscaledTime+.6f;
            string id=OfficerLife.WeaponOf(state,officer)?.Id;
            if(id==current)return;
            if(weapon)Destroy(weapon.gameObject);
            if(pair)Destroy(pair.gameObject);
            current=id;
            if(id==null)return;
            bool longArm=id=="qinglong" || id=="zhangba" || id=="fangtian" ||
                id=="longdan" || id=="hudou" || id=="sanjian";
            weapon=RelicArt.Weapon(transform,id);
            if(longArm || id=="tietai"){
                weapon.localPosition=new Vector3(-.12f,1.15f,.25f);
                weapon.localRotation=Quaternion.Euler(0,0,-37);
            }else{
                void Belt(Transform t,int side){
                    t.localPosition=new Vector3(.242f*side,1.09f,-.12f);
                    t.localRotation=Quaternion.Euler(129,0,side*-12);
                }
                Belt(weapon,1);
                if(id=="shuanggu"){
                    pair=RelicArt.Weapon(transform,id);
                    Belt(pair,-1);
                }
            }
        }
    }
}
