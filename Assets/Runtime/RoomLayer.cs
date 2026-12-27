using UnityEngine;
public class RoomLayer : MonoBehaviour
{
    public enum Zone { Home, Causeway, Archive, Hospital, Transit }
    public Zone zone;
    public House home;
    public Vault vault;
    public Transit transit;
    public Ward ward;
    public void Furnish(int chapter,bool night) {
        if(zone==Zone.Transit){transit=Transit.Make(transform);return;}
        if(zone==Zone.Hospital) {
            ward=Ward.Make(transform,chapter);
            Ring.Make(transform,false,chapter==8,chapter!=8).transform.localPosition=Vector3.forward*10.85f;
            return;
        }
        if(zone==Zone.Archive) {vault=Vault.Make(transform); return;}
        if(zone==Zone.Home) home=House.Make(transform,chapter,night);
        Ring.Make(transform,zone==Zone.Causeway,chapter==8,night);
    }
}
