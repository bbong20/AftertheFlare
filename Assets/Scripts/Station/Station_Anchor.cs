/*
 */
using Unity.Netcode;
using UnityEngine;

public class Station_Anchor : StationBase
{
    [ServerRpc(RequireOwnership = false)]
    public void f_SetAnchorServerRpc(bool bDown, ServerRpcParams rpcParams = default) // 닻 상태 설정 요청
    {
        if (!IsAuthorized(rpcParams)) return;
        ship.anchorDown.Value = bDown;
    }

    [ServerRpc(RequireOwnership = false)]
    public void f_ToggleAnchorServerRpc(ServerRpcParams rpcParams = default) // 닻 상태 토글 요청
    {
        if (!IsAuthorized(rpcParams)) return;
        ship.anchorDown.Value = !ship.anchorDown.Value;
    }
}