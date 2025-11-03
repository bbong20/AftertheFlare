/*
 * 서버 내 단일 스폰/재배치 관리 스크립트
 * ※ 이 스크립트는 항상 첫 씬에 배치되어 있어야 함(예시 : Lobby)
 * - 서버에서만 동작
 * - 클라이언트 접속 시점, 씬 전환 완료 시점에 플레이어 오브젝트를 스폰 포인트에 배치
 * - 클라이언트가 접속한 씬에 스폰 포인트 그룹(PlayerSpawns)에 있는 자식 오브젝트들을 스폰 포인트로 사용함
 * - 스폰포인트는 라운드-로빈 방식으로 자동으로 다음 스폰 배정
 */
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ServerSpawnManager : MonoBehaviour
{
    [SerializeField] private Transform[] spawnPoints;

    [Header("Options")]
    [SerializeField] private bool dontDestroyOnLoad = true;

    [Tooltip("스폰 포인트가 없으면 배치를 건너뜀 (시작 씬에서 체크할 것)")]
    [SerializeField] private bool skipIfNoSpawnPoints = true;

    [Tooltip("스폰 포인트 그룹 이름 (Harbor 씬에 있는 빈 오브젝트 이름)")]
    [SerializeField] private string spawnGroupName = "PlayerSpawns";

    private int _nextIndex = 0;
    private bool _subscribed = false;

    private void Awake()
    {
        if (dontDestroyOnLoad) DontDestroyOnLoad(gameObject); // bool 옵션에 따라 DDOL 처리
    }

    private void OnEnable()
    {
        TrySubscribe(); // 초기 시도 (IsServer가 아니면 스킵될 수도 있음)
        SceneManager.sceneLoaded += OnUnitySceneLoaded;   // Unity 씬 로드도 듣는다(세이프가드)
    }

    private void OnDisable()
    {
        Unsubscribe();
        SceneManager.sceneLoaded -= OnUnitySceneLoaded;
    }

    // Lazy-Subscribe: Host가 뒤늦게 시작되더라도, 늦게라도 구독을 건다
    private void Update()
    {
        if (!_subscribed && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
        {
            TrySubscribe();
        }
    }

    private void TrySubscribe()
    {
        if (_subscribed || NetworkManager.Singleton == null) return;
        if (!NetworkManager.Singleton.IsServer) return;

        NetworkManager.Singleton.OnServerStarted += OnServerStarted;
        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;

        if (NetworkManager.Singleton.SceneManager != null)
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnSceneLoadCompletedForAll;

        _subscribed = true;
        Debug.Log("[ServerSpawnManager] Subscribed Netcode callbacks.");
    }

    private void Unsubscribe()
    {
        if (!_subscribed || NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnServerStarted -= OnServerStarted;
        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;

        if (NetworkManager.Singleton.SceneManager != null)
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnSceneLoadCompletedForAll;

        _subscribed = false;
        Debug.Log("[ServerSpawnManager] Unsubscribed Netcode callbacks.");
    }

    private void OnServerStarted()
    {
        ResolveSpawnPointsAtRuntime();
        // Host(서버) 본인도 배치 시도 (PlayerObject가 아직 없으면 SafePlace가 자체 스킵)
        SafePlacePlayer(NetworkManager.Singleton.LocalClientId);
    }

    private void OnClientConnected(ulong clientId)
    {
        ResolveSpawnPointsAtRuntime();
        SafePlacePlayer(clientId);
    }

    // Netcode 씬 전환 경로
    private void OnSceneLoadCompletedForAll(string sceneName, LoadSceneMode mode,
        List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        ResolveSpawnPointsAtRuntime();
        foreach (var cid in clientsCompleted)
            SafePlacePlayer(cid);
    }

    // Unity 씬 전환 경로(세이프가드): 혹시라도 SceneManager.LoadScene이 쓰여도 커버
    private void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;
        ResolveSpawnPointsAtRuntime();

        // 현재 접속자 전원 재배치
        foreach (var kv in NetworkManager.Singleton.ConnectedClients)
            SafePlacePlayer(kv.Key);
    }

    private void ResolveSpawnPointsAtRuntime()
    {
        spawnPoints = null;

        var group = GameObject.Find(spawnGroupName);
        if (group == null)
        {
            Debug.Log($"[ServerSpawnManager] No '{spawnGroupName}' group in this scene. Skipping placement.");
            return;
        }

        var list = new List<Transform>();
        foreach (Transform child in group.transform)
            list.Add(child);

        if (list.Count == 0)
        {
            Debug.LogWarning($"[ServerSpawnManager] '{spawnGroupName}' has no children. Skipping placement.");
            return;
        }

        spawnPoints = list.ToArray();
        Debug.Log($"[ServerSpawnManager] Resolved {spawnPoints.Length} spawn points in '{spawnGroupName}'.");
    }

    private void SafePlacePlayer(ulong clientId)
    {
        if ((spawnPoints == null || spawnPoints.Length == 0) && skipIfNoSpawnPoints)
            return;

        if (!NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
            return;

        var playerObj = client.PlayerObject;

        Transform sp = null;
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            var idx = _nextIndex % spawnPoints.Length;
            _nextIndex++;
            sp = spawnPoints[idx];
        }
        else
        {
            Debug.LogWarning("[ServerSpawnManager] No spawn points available. Skipping placement.");
            return;
        }

        var cc = playerObj.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        playerObj.transform.SetPositionAndRotation(sp.position, sp.rotation);

        if (cc != null) cc.enabled = true;

        Debug.Log($"[ServerSpawnManager] Placed client {clientId} at '{sp.name}' ({sp.position}).");
    }
}
