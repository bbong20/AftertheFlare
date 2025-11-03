/*
 * 이 스크립트는 선박의 돛을 조정하는 기능을 담당합니다.
 */
using Unity.Netcode;
using UnityEngine;

public class Station_Sail : StationBase
{
    [ServerRpc(RequireOwnership = false)]
    public void f_TrimServerRpc(float fDeltaDeg, ServerRpcParams rpcParams = default)
    {
        if (!IsAuthorized(rpcParams)) return;
        ship.sailAngle.Value = Mathf.Clamp(ship.sailAngle.Value + fDeltaDeg, -90.0f, 90.0f);
    }
}
