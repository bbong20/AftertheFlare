using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Rigidbody), typeof(NetworkObject))]
public class ProjectileNet : NetworkBehaviour
{
    [SerializeField] float speed = 125.0f;   // 발사 속도
    [SerializeField] float life = 5.0f;     // 포탄 생존 시간

    Rigidbody rb;

    void Awake() { rb = GetComponent<Rigidbody>(); }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            rb.linearVelocity = transform.forward * speed;
            Invoke(nameof(Despawn), life);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;
        // 매우 단순: 어떤 것에 닿으면 바로 사라짐 (목표물은 자체에서 처리)
        Despawn();
    }

    void Despawn()
    {
        if (NetworkObject != null && NetworkObject.IsSpawned)
        {
            NetworkObject.Despawn();
        }

    }
}
