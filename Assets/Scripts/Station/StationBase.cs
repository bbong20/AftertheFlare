/*
 * 이 스크립트는 선박내 각종 조작 스테이션의 기본 동작을 정의합니다.
 */

using UnityEngine;
using Unity.Netcode;

public abstract class StationBase : NetworkBehaviour
{
    // 무점유 상태를 명시적으로 표현
    public const ulong OperatorNone = ulong.MaxValue;

    public NetworkVariable<ulong> ActiveOperator =
        new(writePerm: NetworkVariableWritePermission.Server);

    protected ShipState ship;

    protected virtual void Awake() { ship = GetComponentInParent<ShipState>(); }

    public override void OnNetworkSpawn()
    {
        if (IsServer) ActiveOperator.Value = OperatorNone; // 무점유로 초기화
    }

    // 점유/해제: 발신자 검증형
    [ServerRpc(RequireOwnership = false)]
    public void f_RequestOccupyServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong sender = rpcParams.Receive.SenderClientId;
        if (ActiveOperator.Value == OperatorNone)
        {
            ActiveOperator.Value = sender;
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void f_RequestReleaseServerRpc(ServerRpcParams rpcParams = default)
    {
        ulong sender = rpcParams.Receive.SenderClientId;
        if (ActiveOperator.Value == sender)
        {
            ActiveOperator.Value = OperatorNone;
        }
    }

    // 현재 조작권이 요청자에게 있는가?
    protected bool IsAuthorized(ServerRpcParams rpcParams) =>
        ActiveOperator.Value == rpcParams.Receive.SenderClientId; 
}