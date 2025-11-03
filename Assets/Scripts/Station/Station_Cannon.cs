/*
 * 이 스크립트는 선박의 대포 스테이션 조작을 담당합니다.
 */

using UnityEngine;
using Unity.Netcode;

public class Station_Cannon : StationBase
{
    // 발사할 포탄 프리팹 레퍼런스(Resources에서 참조하고 있으나, 세이프 로직이므로 인스펙터에서 연결할 것)
    [SerializeField] GameObject projectilePrefab;
    float fCooldown = 0.0f;

    void Update()
    {
        if (IsServer && fCooldown > 0.0f) fCooldown -= Time.deltaTime;
    }

    [ServerRpc(RequireOwnership = false)]
    public void f_FireServerRpc(ServerRpcParams rpcParams = default)
    {
        if (!IsAuthorized(rpcParams) || fCooldown > 0.0f) return;
        fCooldown = 1.5f;

        GameObject prefab = projectilePrefab != null
            ? projectilePrefab
            : Resources.Load<GameObject>("Projectile");

        GameObject prjtilePrefab = Object.Instantiate(prefab, transform.position + transform.right * 2.0f, transform.rotation);
        prjtilePrefab.GetComponent<NetworkObject>().Spawn();
    }
}