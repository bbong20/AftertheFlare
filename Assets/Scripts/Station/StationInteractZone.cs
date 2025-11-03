using UnityEngine;

[RequireComponent(typeof(Collider))]
public class StationInteractZone : MonoBehaviour
{
    [Tooltip("비워두면 부모에서 StationBase를 자동으로 찾습니다.")]
    public StationBase station;

    void Reset()
    {
        // 트리거 콜라이더 권장값
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }

    void Awake()
    {
        // StationBase 자동 연결
        if (station == null)
            station = GetComponentInParent<StationBase>();

        // CharacterController는 Rigidbody를 갖지 않으므로
        // 트리거 이벤트를 확실히 발생시키려면 '한쪽'에 Rigidbody가 있어야 함.
        // 존에 Kinematic Rigidbody를 자동 보장한다.
        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        // 안전 장치: 콜라이더는 반드시 트리거여야 한다.
        var col = GetComponent<Collider>();
        col.isTrigger = true;
    }
}