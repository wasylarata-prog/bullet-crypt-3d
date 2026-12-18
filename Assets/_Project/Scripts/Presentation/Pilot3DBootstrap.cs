using System.Collections.Generic;
using UnityEngine;
namespace BulletCrypt.Presentation {
 public sealed class Pilot3DBootstrap : MonoBehaviour {
  private Transform _mara; private Camera _cam; private float _telegraphT;
  private readonly List<Transform> _enemies=new List<Transform>();
  private Material Mat(Color c,float e=0f){ var s=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Standard"); var m=new Material(s); m.color=c; if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c); if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*Mathf.Max(.38f,e));} if(m.HasProperty("_Cull"))m.SetInt("_Cull",0); return m; }
  private GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent=null,float e=0f){ var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.SetParent(parent,false); g.transform.localPosition=p; g.transform.localScale=s; g.GetComponent<Renderer>().sharedMaterial=Mat(c,e); return g; }
  private GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,Transform parent=null,float e=0f){ var g=GameObject.CreatePrimitive(t); g.name=n; g.transform.SetParent(parent,false); g.transform.localPosition=p; g.transform.localScale=s; g.GetComponent<Renderer>().sharedMaterial=Mat(c,e); return g; }
  private void Awake(){ Build(); }
  public void Build(){
   if(transform.Find("SalaModular")) return;
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight=new Color(.75f,.68f,.58f); RenderSettings.ambientIntensity=1.2f;
   var root=new GameObject("SalaModular").transform; root.SetParent(transform,false);
   Color floorA=new Color(.38f,.30f,.24f),floorB=new Color(.50f,.39f,.29f),wall=new Color(.55f,.43f,.33f),bronze=new Color(.60f,.44f,.22f),bone=new Color(.95f,.89f,.78f),ember=new Color(1f,.45f,.12f);
   for(int x=-3;x<=3;x++)for(int z=-2;z<=2;z++) Box($"Piso_{x}_{z}",new Vector3(x*2,-.1f,z*2),new Vector3(1.96f,.2f,1.96f),((x+z)&1)==0?floorA:floorB,root);
   // Pared norte alta con hueco de puerta central y jambas alineadas
   Box("ParedNorteIzq",new Vector3(-4.5f,1.6f,5.2f),new Vector3(5,3.2f,.5f),wall,root);
   Box("ParedNorteDer",new Vector3(4.5f,1.6f,5.2f),new Vector3(5,3.2f,.5f),wall,root);
   Box("DintelNorte",new Vector3(0,2.85f,5.2f),new Vector3(2.2f,.7f,.55f),bronze,root);
   Box("JambaNorteIzq",new Vector3(-1.1f,1.25f,5.2f),new Vector3(.35f,2.5f,.65f),bronze,root);
   Box("JambaNorteDer",new Vector3(1.1f,1.25f,5.2f),new Vector3(.35f,2.5f,.65f),bronze,root);
   // Sur baja para no tapar cámara, laterales con huecos
   Box("ParedSurIzq",new Vector3(-4.5f,.45f,-5.2f),new Vector3(5,.9f,.5f),wall,root);
   Box("ParedSurDer",new Vector3(4.5f,.45f,-5.2f),new Vector3(5,.9f,.5f),wall,root);
   Box("ParedOesteNorte",new Vector3(-7.2f,1.2f,3.2f),new Vector3(.5f,2.4f,4),wall,root);
   Box("ParedOesteSur",new Vector3(-7.2f,1.2f,-3.2f),new Vector3(.5f,2.4f,4),wall,root);
   Box("ParedEsteNorte",new Vector3(7.2f,1.2f,3.2f),new Vector3(.5f,2.4f,4),wall,root);
   Box("ParedEsteSur",new Vector3(7.2f,1.2f,-3.2f),new Vector3(.5f,2.4f,4),wall,root);
   foreach(var p in new[]{new Vector3(-7.2f,1.8f,5.2f),new Vector3(7.2f,1.8f,5.2f),new Vector3(-7.2f,1f,-5.2f),new Vector3(7.2f,1f,-5.2f)})
     Box("EsquinaPilar",p,new Vector3(.8f,p.y*2,.8f),bronze,root);
   // Props con collider (primitivas ya traen collider)
   Box("CajaFragua",new Vector3(-5,.55f,3.4f),new Vector3(1.1f,1.1f,1.1f),new Color(.35f,.22f,.12f),root);
   Prim("Barril",PrimitiveType.Cylinder,new Vector3(5.4f,.6f,3.2f),new Vector3(.9f,1.2f,.9f),new Color(.25f,.18f,.14f),root);
   Box("YunquePlaceholder",new Vector3(4.8f,.45f,-3.4f),new Vector3(1.5f,.9f,.8f),new Color(.18f,.18f,.2f),root);
   foreach(float x in new[]{-6.2f,6.2f}){
     Prim("Brasero",PrimitiveType.Cylinder,new Vector3(x,.55f,4.2f),new Vector3(.7f,1.1f,.7f),bronze,root);
     Prim("FuegoBrasero",PrimitiveType.Sphere,new Vector3(x,1.25f,4.2f),new Vector3(.55f,.7f,.55f),ember,root,2.2f);
     var lg=new GameObject("LuzBrasero"); lg.transform.SetParent(root,false); lg.transform.localPosition=new Vector3(x,1.7f,4.2f);
     var li=lg.AddComponent<Light>(); li.type=LightType.Point; li.color=new Color(1f,.55f,.25f); li.intensity=32f; li.range=8f; li.shadows=LightShadows.None;
   }
   var sunGo=new GameObject("LuzPrincipal"); sunGo.transform.SetParent(root,false); sunGo.transform.rotation=Quaternion.Euler(52f,-35f,0);
   var sun=sunGo.AddComponent<Light>(); sun.type=LightType.Directional; sun.intensity=4.2f; sun.color=new Color(1f,.88f,.72f); sun.shadows=LightShadows.None;
   _mara=BuildMara(root,bone,bronze,ember);
   _enemies.Add(BuildEnemy(root,new Vector3(-3.6f,0,1.8f),bone,"EsqueletoA"));
   _enemies.Add(BuildEnemy(root,new Vector3(3.8f,0,1.2f),bone,"EsqueletoB"));
   _enemies.Add(BuildEnemy(root,new Vector3(-2.8f,0,-2.6f),bone,"EsqueletoC"));
   BuildBellBoss(root,new Vector3(0,0,3.4f),bronze,ember);
   BuildTelegraph(root,new Vector3(0,.06f,3.4f));
   var camGo=new GameObject("CamaraIsometrica"); camGo.transform.SetParent(transform,false);
   _cam=camGo.AddComponent<Camera>(); _cam.orthographic=true; _cam.orthographicSize=7.0f; _cam.clearFlags=CameraClearFlags.SolidColor; _cam.nearClipPlane=.1f; _cam.farClipPlane=80f;
   _cam.backgroundColor=new Color(.05f,.04f,.035f); camGo.tag="MainCamera";
   PositionCamera(true);
   Debug.Log("[Bullet3D] Piloto sala modular listo: Mara, 3 enemigos, mini-boss campana, telegraph y minimapa.");
  }
  private Transform BuildMara(Transform root,Color bone,Color bronze,Color ember){
   var m=new GameObject("MaraPlaceholder").transform; m.SetParent(root,false); m.localPosition=new Vector3(0,0,-2.8f);
   Prim("Cuerpo",PrimitiveType.Capsule,new Vector3(0,.85f,0),new Vector3(.75f,.9f,.65f),new Color(.35f,.55f,.75f),m);
   Prim("CabezaRata",PrimitiveType.Sphere,new Vector3(0,1.75f,.08f),new Vector3(.72f,.62f,.78f),new Color(.55f,.52f,.5f),m);
   Prim("Hocico",PrimitiveType.Sphere,new Vector3(0,1.62f,.48f),new Vector3(.34f,.28f,.45f),new Color(.75f,.62f,.58f),m);
   Prim("OrejaIzq",PrimitiveType.Sphere,new Vector3(-.34f,2.08f,0),new Vector3(.34f,.42f,.12f),new Color(.8f,.55f,.55f),m);
   Prim("OrejaDer",PrimitiveType.Sphere,new Vector3(.34f,2.08f,0),new Vector3(.34f,.42f,.12f),new Color(.8f,.55f,.55f),m);
   Box("Bufanda",new Vector3(0,1.38f,.05f),new Vector3(.85f,.28f,.75f),ember,m,0.35f);
   Prim("BrazoIzq",PrimitiveType.Capsule,new Vector3(-.55f,1.0f,.15f),new Vector3(.28f,.55f,.28f),new Color(.35f,.55f,.75f),m);
   Prim("BrazoDer",PrimitiveType.Capsule,new Vector3(.55f,1.0f,.25f),new Vector3(.28f,.55f,.28f),new Color(.35f,.55f,.75f),m);
   var socket=new GameObject("SocketArma"); socket.transform.SetParent(m,false); socket.transform.localPosition=new Vector3(.62f,1.05f,.55f);
   Box("PistolaPlaceholder",Vector3.zero,new Vector3(.16f,.22f,.75f),bronze,socket.transform);
   Prim("Cola1",PrimitiveType.Cylinder,new Vector3(0,.35f,-.65f),new Vector3(.12f,.65f,.12f),new Color(.8f,.55f,.55f),m).transform.rotation=Quaternion.Euler(65f,0,0);
   Box("Botas",new Vector3(0,.12f,.08f),new Vector3(.7f,.24f,.55f),new Color(.12f,.09f,.07f),m);
   return m;
  }
  private Transform BuildEnemy(Transform root,Vector3 pos,Color bone,string name){
   var e=new GameObject(name).transform; e.SetParent(root,false); e.localPosition=pos;
   Prim("Cuerpo",PrimitiveType.Capsule,new Vector3(0,.8f,0),new Vector3(.62f,.85f,.55f),new Color(.42f,.36f,.34f),e);
   Prim("Craneo",PrimitiveType.Sphere,new Vector3(0,1.65f,0),new Vector3(.58f,.62f,.58f),bone,e);
   Prim("OjoIzq",PrimitiveType.Sphere,new Vector3(-.16f,1.68f,.27f),new Vector3(.12f,.12f,.06f),new Color(1,.2f,.1f),e,2f);
   Prim("OjoDer",PrimitiveType.Sphere,new Vector3(.16f,1.68f,.27f),new Vector3(.12f,.12f,.06f),new Color(1,.2f,.1f),e,2f);
   Box("Costillas",new Vector3(0,1.05f,.3f),new Vector3(.55f,.5f,.08f),bone,e);
   return e;
  }
  private void BuildBellBoss(Transform root,Vector3 pos,Color bronze,Color ember){
   var b=new GameObject("MiniBossCampanaPlaceholder").transform; b.SetParent(root,false); b.localPosition=pos;
   Prim("Campana",PrimitiveType.Cylinder,new Vector3(0,1.55f,0),new Vector3(1.7f,1.5f,1.7f),bronze,b);
   Prim("CoronaCampana",PrimitiveType.Sphere,new Vector3(0,2.45f,0),new Vector3(.8f,.55f,.8f),bronze,b);
   Prim("OjoCampana",PrimitiveType.Sphere,new Vector3(0,1.7f,.82f),new Vector3(.34f,.34f,.12f),ember,b,2.5f);
   Box("BaseBoss",new Vector3(0,.3f,0),new Vector3(2.1f,.6f,2.1f),new Color(.2f,.16f,.13f),b);
  }
  private void BuildTelegraph(Transform root,Vector3 center){
   var go=new GameObject("TelegraphAnilloBanda"); go.transform.SetParent(root,false); go.transform.localPosition=center;
   var mf=go.AddComponent<MeshFilter>(); var mr=go.AddComponent<MeshRenderer>();
   int seg=64; var verts=new List<Vector3>(); var tris=new List<int>();
   for(int i=0;i<=seg;i++){ float a=i/(float)seg*Mathf.PI*2f; verts.Add(new Vector3(Mathf.Cos(a)*1.25f,0,Mathf.Sin(a)*1.25f)); verts.Add(new Vector3(Mathf.Cos(a)*2.7f,0,Mathf.Sin(a)*2.7f)); }
   for(int i=0;i<seg;i++){ int a=i*2; tris.Add(a);tris.Add(a+2);tris.Add(a+1); tris.Add(a+1);tris.Add(a+2);tris.Add(a+3); }
   var mesh=new Mesh(); mesh.SetVertices(verts); mesh.SetTriangles(tris,0); mesh.RecalculateNormals(); mf.sharedMesh=mesh;
   var mat=Mat(new Color(1f,.12f,.08f,1f),1.8f); mr.sharedMaterial=mat;
  }
  private void PositionCamera(bool snap=false){
   if(!_cam||!_mara)return; Vector3 target=_mara.position+new Vector3(0,0,0.6f); Vector3 desired=target+new Vector3(0,10.5f,-16f);
   _cam.transform.position=snap?desired:Vector3.Lerp(_cam.transform.position,desired,1f-Mathf.Exp(-6f*Time.deltaTime));
   _cam.transform.LookAt(target);
  }
  private void Update(){
   if(!_mara)return;
   Vector3 input=new Vector3(UnityEngine.Input.GetAxisRaw("Horizontal"),0,UnityEngine.Input.GetAxisRaw("Vertical"));
   if(input.sqrMagnitude>1f)input.Normalize();
   _mara.position=PilotMath.ClampRoom(_mara.position+input*(5.2f*Time.deltaTime),6.4f,4.4f);
   if(_cam){ Ray ray=_cam.ScreenPointToRay(UnityEngine.Input.mousePosition); Plane plane=new Plane(Vector3.up,new Vector3(0,1f,0));
     if(plane.Raycast(ray,out float d)){ Vector3 hit=ray.GetPoint(d); Vector3 dir=hit-_mara.position; dir.y=0; if(dir.sqrMagnitude>.04f)_mara.rotation=Quaternion.Slerp(_mara.rotation,Quaternion.LookRotation(dir),1f-Mathf.Exp(-14f*Time.deltaTime)); } }
   _telegraphT+=Time.deltaTime;
   PositionCamera();
  }
  private void OnGUI(){
   var bronze=new Color(.85f,.63f,.3f); var bone=new Color(.96f,.9f,.78f);
   GUI.color=new Color(.08f,.06f,.045f,.88f); GUI.Box(new Rect(18,18,330,92),"");
   GUI.color=bone; GUI.Label(new Rect(34,28,300,28),"BULLET CRYPT 3D — PILOTO TÉCNICO");
   GUI.color=bronze; GUI.Label(new Rect(34,56,300,28),"WASD mover · ratón apuntar · sala Fragua placeholder");
   // Minimapa Corona 3x3
   Rect map=new Rect(Screen.width-196,18,178,150); GUI.color=new Color(.08f,.06f,.045f,.88f); GUI.Box(map,"");
   GUI.color=bone; GUI.Label(new Rect(map.x+14,map.y+8,150,22),"MINIMAPA CORONA");
   Vector2[] nodes=PilotMath.CoronaNodes();
   foreach(var n in nodes){ float x=map.center.x+n.x*48f-11f; float y=map.y+82f-n.y*34f-11f;
     GUI.color=(n==Vector2.zero)?new Color(1f,.78f,.25f):bronze; GUI.Box(new Rect(x,y,22,22),""); }
   GUI.color=bone; GUI.Label(new Rect(map.x+48,map.y+122,100,20),"◆ centro-salida");
  }
 }
}
