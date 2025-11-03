using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class LobbyUI : MonoBehaviour
{
    /*
     * [중요사항]
     * 호스트만 NetworkManager.SceneManager.LoadScene을 호출함
     * 클라이언트는 자동으로 같은 씬으로 동기화
     */
    [SerializeField] string gameplayScene = "HarborPrototypeScene";

    public void OnClickStartHost()
    {
        NetworkManager.Singleton.StartHost();
        NetworkManager.Singleton.SceneManager.LoadScene(gameplayScene, LoadSceneMode.Single);
    }

    public void OnClickStartClient()
    {
        NetworkManager.Singleton.StartClient();
    }

    private void Awake()
    {
        Application.targetFrameRate = 60;
    }
}
