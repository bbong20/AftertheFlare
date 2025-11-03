/*
 * 이 스크립트는 선박의 속도, 방향, 돛과 키의 각도, 닻 상태, 화물 수량 등의 상태를 네트워크 변수로 관리합니다.
 */

using UnityEngine;
using Unity.Netcode;

public class ShipState : NetworkBehaviour
{
    public NetworkVariable<float> speed = new(writePerm: NetworkVariableWritePermission.Server);        // 0..maxSpeed
    public NetworkVariable<float> heading = new(writePerm: NetworkVariableWritePermission.Server);      // 0..360
    public NetworkVariable<float> rudderAngle = new(writePerm: NetworkVariableWritePermission.Server);  // -1..1
    public NetworkVariable<float> sailAngle = new(writePerm: NetworkVariableWritePermission.Server);    // -90..+90
    public NetworkVariable<bool> anchorDown = new(writePerm: NetworkVariableWritePermission.Server);    // 닻이 내려져 있는지 여부
    public NetworkVariable<int> cargoCount = new(writePerm: NetworkVariableWritePermission.Server);     // 화물 수량

    // 네트워크 스폰 시 초기값 설정(시작시, 풍향이 절묘하게 맞아 추진력이 발생하는 것 방지)
    // 추진 모델링 변경으로 돛의 펼침 정도를 추가할 경우 여기서도 초기값 설정 필요
    public override void OnNetworkSpawn()
    {
        if(IsServer)
        {
            anchorDown.Value = true; // 게임 시작시, 닻은 내려져 있는 상태로 시작
            speed.Value = 0.0f; // 초기 속도는 0
        }
    }

}

