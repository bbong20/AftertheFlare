/*
 * 이 스크립트는 선박의 조타 스테이션을 제어하는 기능을 제공합니다.
 */

using UnityEngine;
using Unity.Netcode;

public class Station_Helm : StationBase
{
    [ServerRpc(RequireOwnership = false)]
    public void f_SteerServerRpc(float fAxisMinus1To1, ServerRpcParams rpcParams = default)
    {
        if (!IsAuthorized(rpcParams)) return;
        ship.rudderAngle.Value = Mathf.Clamp(fAxisMinus1To1, -1.0f, 1.0f);
    }
}
