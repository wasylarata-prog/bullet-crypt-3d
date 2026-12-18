using UnityEngine; using UnityEngine.SceneManagement;
namespace BulletCrypt.Presentation{ public sealed class SceneMarker3D:MonoBehaviour{ public string title="Bullet Crypt 3D"; public bool showPlayButton;
 private void OnGUI(){ GUI.color=new Color(.96f,.9f,.78f); GUI.Label(new Rect(36,32,700,40),title);
  if(showPlayButton && GUI.Button(new Rect(36,84,240,48),"BAJAR — PILOTO 3D")) SceneManager.LoadScene("Bajada"); } } }
