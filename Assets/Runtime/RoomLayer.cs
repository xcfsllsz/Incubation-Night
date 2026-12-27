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
            // Ring's local X runs along the skyline. In the hospital this is
            // the length of the gallery, with the towers on the right (+X).
            var outside=Ring.Make(transform,false,chapter==8,chapter!=8).transform;
            outside.SetLocalPositionAndRotation(new Vector3(5,0,Ward.EndZ*.5f),Quaternion.Euler(0,90,0));
            return;
        }
        if(zone==Zone.Archive) {vault=Vault.Make(transform); return;}
        if(zone==Zone.Home) home=House.Make(transform,chapter,night);
        Ring.Make(transform,zone==Zone.Causeway,chapter==8,night);
    }
}
