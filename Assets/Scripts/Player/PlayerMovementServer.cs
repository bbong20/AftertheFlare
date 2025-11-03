using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[DisallowMultipleComponent]
public class PlayerMovementServer : NetworkBehaviour
{
    [Header("Move")]
    [SerializeField] private float moveSpeed = 4f;

    [Header("Rotation (Mouse when aiming)")]
    [SerializeField] private float mouseRotateSensitivity = 0.15f; // 마우스 감도(서버측 스케일)
    [SerializeField] private float maxYawPerTick = 8f;             // 틱당 최대 회전

    private PlayerOnShipBinder binder;

    // 입력(클라→서버)
    private Vector2 moveInput;   // x: 좌/우(스트레이프), y: 전/후
    private Vector2 lookInput;   // 마우스 델타 (우클릭 시)
    private bool isAiming;

    // 온보드 모드용 Y 앵커 (부모 로컬 좌표계에서 고정)
    private bool hasLocalYAnchor = false;
    private float localYAnchor = 0f;

    private void Awake()
    {
        binder = GetComponent<PlayerOnShipBinder>();
    }

    public override void OnNetworkSpawn()
    {
        hasLocalYAnchor = false; // 스폰 시 초기화
    }

    [ServerRpc(RequireOwnership = true)]
    public void SetInputServerRpc(Vector2 move, Vector2 look, bool aiming, ServerRpcParams p = default)
    {
        if (!IsServer) return;
        if (p.Receive.SenderClientId != OwnerClientId) return;

        moveInput = move;
        lookInput = look;
        isAiming = aiming;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        bool onShip = binder != null && binder.IsOnShip.Value;
        bool hasParent = transform.parent != null;

        // 배에 안 있고 부모도 없으면 대기(스폰 직후 Attach 전 상태)
        if (!onShip && !hasParent)
        {
            hasLocalYAnchor = false;
            return;
        }

        // 부모가 있으면 Y 앵커 확보
        if (!hasLocalYAnchor && transform.parent != null)
        {
            Vector3 local = transform.parent.InverseTransformPoint(transform.position);
            localYAnchor = local.y;
            hasLocalYAnchor = true;
        }

        // 1) 우클릭(조준) 중이면 마우스로만 방향 전환
        if (isAiming)
        {
            float yaw = Mathf.Clamp(lookInput.x * mouseRotateSensitivity, -maxYawPerTick, maxYawPerTick);
            if (Mathf.Abs(yaw) > 0.0001f)
                transform.Rotate(0f, yaw, 0f, Space.Self);
        }

        // 2) XZ 평면 이동(충돌/중력 없음) — 부모가 배라서 따라감
        Vector3 fwd = transform.forward; fwd.y = 0f;
        Vector3 right = transform.right; right.y = 0f;
        Vector3 move = (fwd * moveInput.y + right * moveInput.x) * moveSpeed * Time.fixedDeltaTime;

        // 3) 월드 → 부모 로컬 변환 후 Y 고정 → 월드 복귀
        if (transform.parent != null)
        {
            Vector3 curLocal = transform.parent.InverseTransformPoint(transform.position + move);
            if (hasLocalYAnchor) curLocal.y = localYAnchor;
            Vector3 newWorld = transform.parent.TransformPoint(curLocal);
            transform.position = newWorld; // 서버에서만 갱신 → NetworkTransform 보간 전파
        }
        else
        {
            // 부모가 잠시 없다면(이례적) 평면 이동만 적용
            Vector3 pos = transform.position + move;
            transform.position = pos;
        }
    }
}




/* (클라이언트 추락 버그 발생 코드(원인 간소화를 위해 CharacterController를 사용해서 문제가 됨)
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovementServer : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.0f;
    [SerializeField] private float gravity = -9.8f;

    [Header("Rotation")]
    [SerializeField] private float mouseRotateSensitivity = 0.15f; // 마우스 감도(서버측 스케일)
    [SerializeField] private float maxYawPerTick = 8.0f;             // 틱당 최대 회전(안정성 위해 클램프)

    private CharacterController ch;
    private Vector2 moveInput;   // WASD
    private Vector2 lookInput;   // Mouse delta
    private bool isAiming;       // 우클릭(확장용)
    private float verticalVel;

    private void Awake()
    {
        ch = GetComponent<CharacterController>();
    }

    [ServerRpc(RequireOwnership = true)]
    public void SetInputServerRpc(Vector2 move, Vector2 look, bool aiming, ServerRpcParams rpcParams = default)
    {
        if (!IsServer) return;
        if (rpcParams.Receive.SenderClientId != OwnerClientId) return;

        moveInput = move;
        lookInput = look;
        isAiming = aiming;
    }

    private void FixedUpdate()
    {
        if (!IsServer) return;

        if(isAiming)
        {
            float yawDelta = lookInput.x * mouseRotateSensitivity;
            yawDelta = Mathf.Clamp(yawDelta, -maxYawPerTick, maxYawPerTick);
            if (Mathf.Abs(yawDelta) > 0.0001f)
            {
                transform.Rotate(0.0f, yawDelta, 0.0f, Space.Self);
            }
        }

        Vector3 forward = transform.forward; forward.y = 0.0f;
        Vector3 right = transform.right; right.y = 0.0f;

        Vector3 moveDir = (forward * moveInput.y + right * moveInput.x);
        if (moveDir.sqrMagnitude > 1.0f) moveDir.Normalize();

        // 3) 중력
        if (ch.isGrounded) verticalVel = -0.1f;
        else verticalVel += gravity * Time.fixedDeltaTime;

        Vector3 velocity = moveDir * moveSpeed;
        velocity.y = verticalVel;

        ch.Move(velocity * Time.fixedDeltaTime);
    }
}
*/
