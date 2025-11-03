/*
 * 이 스크립트는 플레이어가 다양한 스테이션(조타, 돛, 닻, 대포 등)을 조작할 수 있도록 합니다.
 */

using System.Collections.Generic;
using System.Runtime.ConstrainedExecution;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : NetworkBehaviour
{
    StationBase currentStation = null;  // 현재 조작 중인 스테이션
    ulong operatorClientId = 0;         // 내 클라이언트 ID
    float holdTimer = 0.0f;

    // 지금 겹치고 있는 인터랙션 존 목록
    readonly List<StationInteractZone> zonesInRange = new();
    StationInteractZone lastEnteredZone = null;

    [Header("Optional: 거리 비교시 기준점 보정")]
    [SerializeField] Transform distancePivot; // 비우면 플레이어 transform 사용

    public bool IsInteracting => currentStation != null; // 조작 중인지 여부

    void Start()
    {
        operatorClientId = NetworkManager.Singleton.LocalClientId;
        if (distancePivot == null) distancePivot = transform;
    }

    void Update()
    {
        if (!IsOwner) return;

        Keyboard inputKey = Keyboard.current;
        if (inputKey == null) return;

        // === 점유/해제 (F) ===
        if (inputKey.fKey.wasPressedThisFrame)
        {
            if (currentStation == null)
            {
                var zone = SelectZone();
                if (zone != null && zone.station != null)
                {
                    currentStation = zone.station;
                    currentStation.f_RequestOccupyServerRpc();
                    Debug.Log($"[Interact] 점유 요청: {currentStation.name}");
                }
                else
                {
                    Debug.Log("[Interact] 범위 내 스테이션 없음");
                }
            }
            else
            {
                currentStation.f_RequestReleaseServerRpc();
                Debug.Log($"[Interact] 점유 해제: {currentStation.name}");
                currentStation = null;
            }
        }

        // === 조타 (A / D)
        if (currentStation is Station_Helm helm)
        {
            float steer = 0f;
            if (inputKey.aKey.isPressed) steer -= 1f;
            if (inputKey.dKey.isPressed) steer += 1f;

            if (Mathf.Abs(steer) > 0.01f)
                helm.f_SteerServerRpc(steer);
        }

        // === 돛 각도 (J / L)
        if (currentStation is Station_Sail sail)
        {
            float trim = 0f;
            if (inputKey.jKey.isPressed) trim -= 40.0f * Time.deltaTime;
            if (inputKey.lKey.isPressed) trim += 40.0f * Time.deltaTime;

            if (Mathf.Abs(trim) > 0.01f)
                sail.f_TrimServerRpc(trim);
        }

        // === 닻 (R 3초 홀드)
        if (currentStation is Station_Anchor anchor)
        {
            if (inputKey.rKey.isPressed)
            {
                holdTimer += Time.deltaTime;
                if (holdTimer >= 3.0f)
                {
                    anchor.f_ToggleAnchorServerRpc();
                    Debug.Log("[PlayerInteract] 닻 상태 토글 요청");
                    holdTimer = 0.0f;
                }
            }
            else holdTimer = 0.0f;
        }

        // === 대포 (Space)
        if (currentStation is Station_Cannon cannon && inputKey.spaceKey.wasPressedThisFrame)
        {
            cannon.f_FireServerRpc();
        }
    }

    // 최근 진입 존 우선, 없으면 가장 가까운 존 선택
    StationInteractZone SelectZone()
    {
        if (lastEnteredZone != null && zonesInRange.Contains(lastEnteredZone))
            return lastEnteredZone;

        StationInteractZone best = null;
        float bestDist = float.MaxValue;
        Vector3 pivot = distancePivot != null ? distancePivot.position : transform.position;

        foreach (var z in zonesInRange)
        {
            if (z == null || z.station == null) continue;
            float d = (z.station.transform.position - pivot).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = z; }
        }
        return best;
    }

    // 플레이어가 존에 들어오면 후보 등록
    void OnTriggerEnter(Collider other)
    {
        var zone = other.GetComponent<StationInteractZone>();
        if (zone != null && !zonesInRange.Contains(zone))
        {
            zonesInRange.Add(zone);
            lastEnteredZone = zone;
            // Debug.Log($"[Interact] Enter zone: {zone.station?.name}");
        }
    }

    // 존에서 나가면 후보 해제
    void OnTriggerExit(Collider other)
    {
        var zone = other.GetComponent<StationInteractZone>();
        if (zone != null)
        {
            zonesInRange.Remove(zone);
            if (lastEnteredZone == zone) lastEnteredZone = null;
            // Debug.Log($"[Interact] Exit zone: {zone.station?.name}");
        }
    }
}
