using UnityEngine; using UnityEngine.SceneManagement;
namespace BulletCrypt.Presentation{ public sealed class BootstrapLoader:MonoBehaviour{
 private void Start(){ DontDestroyOnLoad(gameObject); if(SceneManager.GetActiveScene().name=="Bootstrap"){ SceneManager.LoadScene("TituloCampamento"); SceneManager.LoadScene("UI",LoadSceneMode.Additive);} }
}}
