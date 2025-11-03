using UnityEngine;
using Unity.Netcode;
using System.Collections;

[RequireComponent(typeof(NetworkObject))]
public class PlayerOnShipBinder : NetworkBehaviour
{
    // 모든 클라가 읽을 수 있고, 서버만 쓸 수 있는 탑승 상태
    public NetworkVariable<bool> IsOnShip =
        new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [SerializeField] private float autoAttachRadius = 1.0f;   // 스폰 직후 주변 체크 반경
    private Transform currentShipRoot;

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
            StartCoroutine(Co_AutoAttachNextFrame());
    }

    private IEnumerator Co_AutoAttachNextFrame()
    {
        // 물리/스폰 초기화 한 프레임 대기
        yield return null;
        TryAutoAttach();
    }

    private void TryAutoAttach()
    {
        if (!IsOwner) return;

        var pos = transform.position;
        var hits = Physics.OverlapSphere(pos, autoAttachRadius, ~0, QueryTriggerInteraction.Collide);
        for (int i = 0; i < hits.Length; i++)
        {
            var deck = hits[i].GetComponent<ShipDeckZone>();
            if (deck != null && deck.shipRoot != null)
            {
                var nob = deck.shipRoot.GetComponent<NetworkObject>();
                if (nob != null)
                {
                    RequestAttachServerRpc(nob.NetworkObjectId);
                    break;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsOwner) return;

        var deck = other.GetComponent<ShipDeckZone>();
        if (deck != null && deck.shipRoot != null)
        {
            var nob = deck.shipRoot.GetComponent<NetworkObject>();
            if (nob != null) RequestAttachServerRpc(nob.NetworkObjectId);
        }
    }

    // 스폰 시 이미 겹쳐 있으면 Enter가 안 올 수 있으므로 Stay에서도 보강
    private void OnTriggerStay(Collider other)
    {
        if (!IsOwner || IsOnShip.Value) return;

        var deck = other.GetComponent<ShipDeckZone>();
        if (deck != null && deck.shipRoot != null)
        {
            var nob = deck.shipRoot.GetComponent<NetworkObject>();
            if (nob != null) RequestAttachServerRpc(nob.NetworkObjectId);
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestAttachServerRpc(ulong shipNetworkId, ServerRpcParams p = default)
    {
        if (shipNetworkId == 0) return;

        var nm = NetworkManager.Singleton;
        if (!nm || !nm.SpawnManager.SpawnedObjects.TryGetValue(shipNetworkId, out var shipObj)) return;

        if (NetworkObject.TrySetParent(shipObj.transform, true))
        {
            currentShipRoot = shipObj.transform;
            IsOnShip.Value = true;
        }
        else
        {
            Debug.LogWarning($"[Binder] TrySetParent failed for {name}");
        }
    }

    [ServerRpc(RequireOwnership = false)]
    private void RequestDetachServerRpc(ServerRpcParams p = default)
    {
        NetworkObject.TryRemoveParent(true);
        currentShipRoot = null;
        IsOnShip.Value = false;
    }
}
