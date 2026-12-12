using System;
using Alta.Networking;
using TownFishing;
using UnityEngine;
class CatchChecks {
 static int n;
 static void Check(bool result,string label){n++;if(!result)throw new Exception(label);}
 static NetworkEntity Item(uint id){var e=new NetworkEntity{Identifier=id};e.CommonPickup=new Pickup();return e;}
 static int Main(){try{
  foreach(bool server in new[]{false,true}) {
   NetworkSceneManager.IsServer=server;
   var e=Item(17);var held=new FishingCatchHold();
   held.Attach(e);Check(held.Active&&held.Identifier==17,"catch bound");
   Check(e.Body.isKinematic&&!e.Body.useGravity&&!e.CommonPickup.NetworkRigidbody.IsActive,"physics suspended");
   held.Follow(new Transform(),new Vector3(0,1,1));Check(e.Body.position.y<1&&e.Body.position.y>.7f,"hangs beneath tip");
   e.CommonPickup.Take();Check(!held.Active&&held.LastTaken==17,"grabbing releases and records catch");
   Check(!e.Body.isKinematic&&e.Body.useGravity&&e.CommonPickup.NetworkRigidbody.IsActive,"normal physics restored");
   held.Release();Check(!held.Active,"release idempotent");
   var next=Item(18);held.Attach(next);held.Release();Check(next.Body.useGravity&&!next.Body.isKinematic,"drop rod restores pickup");
   var docked=Item(19);docked.CommonPickup.IsDocked=true;held.Attach(docked);Check(!held.Active,"stored catch never seized");
   var taken=Item(20);taken.CommonPickup.Interactors.Count=1;held.Attach(taken);Check(!held.Active,"held catch never seized");
   var gone=Item(21);gone.IsBeingDestroyed=true;held.Attach(gone);Check(!held.Active,"destroyed catch ignored");
   var destroyed=Item(22);held.Attach(destroyed);destroyed.IsBeingDestroyed=true;held.Follow(new Transform(),Vector3.zero);Check(!held.Active&&destroyed.Body.useGravity,"replacement releases reference");
  }
  Console.WriteLine("FISHING_CATCH_HOLD_PASS checks="+n);return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
class Interactor{}
class Interactable{}
class CountList{public int Count;}
class Pickup:Interactable {public bool IsDocked; public CountList Interactors=new CountList();public NetworkRigidbody NetworkRigidbody=new NetworkRigidbody();public event Action<Interactable,Interactor> InteractionStarted;public void Take(){Interactors.Count=1;InteractionStarted?.Invoke(this,new Interactor());}}
namespace Alta.Networking {
 class NetworkEntity{public uint Identifier;public bool IsBeingDestroyed;public Pickup CommonPickup;public Rigidbody Body=new Rigidbody();public T GetComponent<T>() where T:class=>Body as T;}
 class NetworkRigidbody{public bool IsActive=true; public void SetActive(bool x){IsActive=x;}}
 static class NetworkSceneManager{public static bool IsServer;}
}
namespace UnityEngine{
 class Rigidbody{public Vector3 position,velocity,angularVelocity; public Quaternion rotation;public bool useGravity=true,isKinematic;}
 class Transform{public Vector3 right=>new Vector3(1,0,0);public Quaternion rotation=>new Quaternion();}
 struct Quaternion{public static Quaternion Euler(float a,float b,float c)=>new Quaternion();public static Quaternion operator*(Quaternion a,Quaternion b)=>a;}
 struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;} public static Vector3 zero=>new Vector3();public static Vector3 down=>new Vector3(0,-1,0);public static Vector3 operator+(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);public static Vector3 operator*(Vector3 a,float n)=>new Vector3(a.x*n,a.y*n,a.z*n);}
 static class Time{public static float unscaledTime=1;}
 static class Mathf{public static float Sin(float v)=>(float)Math.Sin(v);}
}
