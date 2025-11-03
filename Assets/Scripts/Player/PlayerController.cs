using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovementServer))]
[DisallowMultipleComponent]
public class PlayerController : NetworkBehaviour
{
    private PlayerMovementServer movementServer;
    private PlayerInteract interact;

    [SerializeField] private CrosshairUI crosshair; // 전역 Canvas의 CrosshairUI를 인스펙터로 연결 or 태그로 탐색

    private void Awake()
    {
        movementServer = GetComponent<PlayerMovementServer>();
        interact = GetComponent<PlayerInteract>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        // 인스펙터 미할당 시 전역에서 찾아 연결(선택)
        if (crosshair == null)
        {
            var go = GameObject.FindWithTag("Crosshair");
            if (go != null) crosshair = go.GetComponent<CrosshairUI>();
        }

        if (crosshair != null) crosshair.Show(true);
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && crosshair != null) crosshair.Show(false);
    }

    private void Update()
    {
        if (!IsOwner) return;

        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // 상호작용(스테이션 점유) 중에는 이동 완전 잠금
        if (interact != null && interact.IsInteracting)
        {
            movementServer.SetInputServerRpc(Vector2.zero, Vector2.zero, false);
            return;
        }

        // WASD: 전/후 + 좌/우(스트레이프)
        Vector2 move = Vector2.zero;
        if (kb.wKey.isPressed) move.y += 1f;
        if (kb.sKey.isPressed) move.y -= 1f;
        if (kb.aKey.isPressed) move.x -= 1f;
        if (kb.dKey.isPressed) move.x += 1f;
        if (move.sqrMagnitude > 1f) move.Normalize();

        // 우클릭(조준) 중일 때만 마우스 회전 입력 전송
        bool isAiming = mouse.rightButton.isPressed;
        Vector2 look = isAiming ? mouse.delta.ReadValue() : Vector2.zero;

        movementServer.SetInputServerRpc(move, look, isAiming);
    }
}



/* 클라이언트 플레이어 이동중 추락 버그 이전본
using UnityEngine;
using Unity.Netcode;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerMovementServer))]
public class PlayerController : NetworkBehaviour
{
    private PlayerMovementServer movementServer;
    private PlayerInteract interact;
    [SerializeField] private CrosshairUI crosshair;

    private void Awake()
    {
        movementServer = GetComponent<PlayerMovementServer>();
        interact = GetComponent<PlayerInteract>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;

        if (crosshair == null)
        {
            // 전역 Canvas 하위에서 찾기 (태그 사용)
            var go = GameObject.FindWithTag("Crosshair");
            if (go != null) crosshair = go.GetComponent<CrosshairUI>();
        }

        if (crosshair != null) crosshair.Show(true);
        else Debug.LogWarning("CrosshairUI not found. Assign in Inspector or set Tag=Crosshair on the Crosshair object.");
    }

    public override void OnNetworkDespawn()
    {
        if (IsOwner && crosshair != null) crosshair.Show(false);
    }

    private void Update()
    {
        if (!IsOwner) return;

        var kb = Keyboard.current;
        var mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        // --- 상호작용(스테이션 점유) 중에는 이동 완전 잠금 ---
        if (interact != null && interact.IsInteracting)
        {
            movementServer.SetInputServerRpc(Vector2.zero, Vector2.zero, false);
            return;
        }

        // --- WASD 이동 입력: y=전/후, x=좌/우(스트레이프) ---
        Vector2 move = Vector2.zero;
        if (kb.wKey.isPressed) move.y += 1f;
        if (kb.sKey.isPressed) move.y -= 1f;
        if (kb.aKey.isPressed) move.x -= 1f; // 좌로 이동(스트레이프)
        if (kb.dKey.isPressed) move.x += 1f; // 우로 이동(스트레이프)
        if (move.sqrMagnitude > 1f) move.Normalize();

        bool isAiming = mouse.rightButton.isPressed;
        Vector2 look = isAiming ? mouse.delta.ReadValue() : Vector2.zero; // 조준 모드에서만 마우스 회전

        // 서버에 전송
        movementServer.SetInputServerRpc(move, look, isAiming);
    }
}
*/