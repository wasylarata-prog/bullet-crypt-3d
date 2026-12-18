using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
namespace BulletCrypt.Editor{ [InitializeOnLoad] public static class OpenPilotOnLoad{ static OpenPilotOnLoad(){
 if(UnityEngine.Application.isBatchMode) return;
 EditorApplication.delayCall+=()=>{ if(string.IsNullOrEmpty(SceneManager.GetActiveScene().path)) EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bajada.unity"); };
}}}
