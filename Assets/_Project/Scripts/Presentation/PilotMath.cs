using System;
using UnityEngine;
namespace BulletCrypt.Presentation {
 public static class PilotMath {
  public static bool InRingBand(Vector2 p, Vector2 c, float inner, float outer){ float d=Vector2.Distance(p,c); return d>=inner && d<=outer; }
  public static bool InFanWithGap(Vector2 p, Vector2 c, float dirDeg, float halfDeg, float gapHalfDeg, float radius){
   Vector2 v=p-c; if(v.magnitude>radius||v.magnitude<0.001f) return false;
   float a=Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg; float d=Mathf.Abs(Mathf.DeltaAngle(dirDeg,a));
   return d<=halfDeg && d>=gapHalfDeg;
  }
  public static Vector3 ClampRoom(Vector3 p,float hx,float hz){ return new Vector3(Mathf.Clamp(p.x,-hx,hx),p.y,Mathf.Clamp(p.z,-hz,hz)); }
  public static Vector2[] CoronaNodes(){ return new[]{new Vector2(0,-1),new Vector2(-1,-1),new Vector2(-1,0),new Vector2(-1,1),new Vector2(1,1),new Vector2(1,0),new Vector2(1,-1),new Vector2(0,1),new Vector2(0,0)}; }
 }
}
