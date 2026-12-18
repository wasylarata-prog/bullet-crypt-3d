using System.IO;
using BulletCrypt.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
namespace BulletCrypt.Editor {
 public static class Project3DBootstrap {
  [MenuItem("Bullet Crypt 3D/Bootstrap Project")]
  public static void Bootstrap(){
   Directory.CreateDirectory("Assets/_Project/Scenes"); Directory.CreateDirectory("Assets/_Project/Settings");
   var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
   AssetDatabase.CreateAsset(renderer,"Assets/_Project/Settings/URP_Renderer.asset");
   var urp=UniversalRenderPipelineAsset.Create(renderer);
   urp.supportsHDR=false; urp.msaaSampleCount=2; urp.shadowDistance=35f;
   AssetDatabase.CreateAsset(urp,"Assets/_Project/Settings/URP_Mobile.asset");
   GraphicsSettings.defaultRenderPipeline=urp;
   for(int i=0;i<QualitySettings.names.Length;i++){ QualitySettings.SetQualityLevel(i,false); QualitySettings.renderPipeline=urp; }
   PlayerSettings.companyName="WasyLaRata"; PlayerSettings.productName="Bullet Crypt 3D";
   PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.wasylarata.bulletcrypt3d");
   PlayerSettings.bundleVersion="0.1.0-3d-pilot"; PlayerSettings.Android.bundleVersionCode=1;
   PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
   CreateScene("Bootstrap",s=>{ var g=new GameObject("Bootstrap"); g.AddComponent<BootstrapLoader>(); g.AddComponent<AudioSynth>(); AddCam(s); });
   CreateScene("TituloCampamento",s=>{ AddCam(s); var g=new GameObject("Titulo"); var m=g.AddComponent<SceneMarker3D>(); m.title="BULLET CRYPT 3D — CAMPAMENTO ARCHIVO (placeholder)"; m.showPlayButton=true; });
   CreateScene("Bajada",s=>{ var g=new GameObject("Piloto3D"); g.AddComponent<Pilot3DBootstrap>(); });
   CreateScene("CamaraCampana",s=>{ AddCam(s); var g=new GameObject("Camara"); var m=g.AddComponent<SceneMarker3D>(); m.title="CÁMARA DE LA CAMPANA — placeholder 3D"; });
   CreateScene("UI",s=>{ var g=new GameObject("UIAditiva"); var m=g.AddComponent<SceneMarker3D>(); m.title="UI bronce/ceniza — capa aditiva"; });
   EditorBuildSettings.scenes=new[]{
     new EditorBuildSettingsScene("Assets/_Project/Scenes/Bootstrap.unity",true),
     new EditorBuildSettingsScene("Assets/_Project/Scenes/TituloCampamento.unity",true),
     new EditorBuildSettingsScene("Assets/_Project/Scenes/Bajada.unity",true),
     new EditorBuildSettingsScene("Assets/_Project/Scenes/CamaraCampana.unity",true),
     new EditorBuildSettingsScene("Assets/_Project/Scenes/UI.unity",true)};
   AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
   EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bajada.unity");
   Debug.Log("[Bullet3D] Bootstrap completo: URP móvil, 5 escenas, piloto Bajada.");
  }
  private static void AddCam(Scene s){ var g=new GameObject("Main Camera"); SceneManager.MoveGameObjectToScene(g,s); g.tag="MainCamera"; var c=g.AddComponent<Camera>(); c.transform.position=new Vector3(0,8,-10); c.transform.LookAt(Vector3.zero); c.backgroundColor=new Color(.05f,.04f,.035f);
   var l=new GameObject("Luz"); SceneManager.MoveGameObjectToScene(l,s); var li=l.AddComponent<Light>(); li.type=LightType.Directional; li.intensity=1.6f; l.transform.rotation=Quaternion.Euler(50,-30,0); }
  private static void CreateScene(string name,System.Action<Scene> fill){
   var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single); fill(scene);
   EditorSceneManager.SaveScene(scene,$"Assets/_Project/Scenes/{name}.unity"); }
  public static void CapturePilotPng(){
   EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bajada.unity");
   var pilot=Object.FindAnyObjectByType<Pilot3DBootstrap>(); pilot.Build();
   var cam=Object.FindAnyObjectByType<Camera>();
   var rt=new RenderTexture(1920,840,24); cam.targetTexture=rt; cam.Render();
   RenderTexture.active=rt; var tex=new Texture2D(1920,840,TextureFormat.RGB24,false);
   tex.ReadPixels(new Rect(0,0,1920,840),0,0); tex.Apply();
   Directory.CreateDirectory("Screenshots"); File.WriteAllBytes("Screenshots/piloto-3d.png",tex.EncodeToPNG());
   Debug.Log("[Bullet3D] Captura piloto guardada Screenshots/piloto-3d.png");
  }
 }
}
