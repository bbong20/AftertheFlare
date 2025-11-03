using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ShipDeckZone : MonoBehaviour
{
    [Tooltip("배 루트 Transform (NetworkObject가 붙은 최상위)")]
    public Transform shipRoot;

    private void Reset()
    {
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    private void Awake()
    {
        // 트리거 강제
        var col = GetComponent<Collider>();
        col.isTrigger = true;

        // 모든 클라에서 트리거 이벤트가 안정적으로 발생하도록 Kinematic Rigidbody 부착
        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // shipRoot가 비어있다면 상위의 최상단을 기본값으로 사용(권장: 에디터에서 명시 지정)
        if (shipRoot == null)
        {
            Transform t = transform;
            while (t.parent != null) t = t.parent;
            shipRoot = t;
        }
    }
}
