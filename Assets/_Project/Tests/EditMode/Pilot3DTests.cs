using BulletCrypt.Presentation; using NUnit.Framework; using UnityEngine;
namespace BulletCrypt.Tests.EditMode{ public class Pilot3DTests{
 [Test] public void RingBandHasSafeCenter(){ Assert.IsFalse(PilotMath.InRingBand(Vector2.zero,Vector2.zero,1.25f,2.7f)); Assert.IsTrue(PilotMath.InRingBand(new Vector2(2,0),Vector2.zero,1.25f,2.7f)); }
 [Test] public void FanHasGap(){ Assert.IsFalse(PilotMath.InFanWithGap(new Vector2(3,0),Vector2.zero,0,45,9,5)); Assert.IsTrue(PilotMath.InFanWithGap(new Vector2(3,2),Vector2.zero,0,45,9,5)); }
 [Test] public void CoronaHasNineNodesWithCenter(){ var n=PilotMath.CoronaNodes(); Assert.AreEqual(9,n.Length); Assert.AreEqual(Vector2.zero,n[8]); }
 [Test] public void MaraClampsInsideRoom(){ var p=PilotMath.ClampRoom(new Vector3(99,0,-99),6.4f,4.4f); Assert.AreEqual(6.4f,p.x); Assert.AreEqual(-4.4f,p.z); }
}}
