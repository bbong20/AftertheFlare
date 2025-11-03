using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class CrosshairUI : MonoBehaviour
{
    [SerializeField] private Image crosshairImage;
    [SerializeField] private bool lockCursor = false;      // 마우스 따라가려면 false
    [SerializeField] private bool followMouse = true;      // 마우스 추적 ON/OFF
    [SerializeField] private Canvas rootCanvas;            // 없으면 자동 획득

    private RectTransform rect;
    private Camera uiCam; // Overlay면 null OK

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCam = rootCanvas.worldCamera;
    }

    private void Reset()
    {
        if (crosshairImage == null) crosshairImage = GetComponentInChildren<Image>(true);
    }

    public void Show(bool on)
    {
        if (crosshairImage != null) crosshairImage.enabled = on;

        if (lockCursor)
        {
            Cursor.visible = !on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        }
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }
    }

    private void LateUpdate()
    {
        if (!followMouse || rect == null || rootCanvas == null) return;

        Vector2 screenPos = Mouse.current != null ? Mouse.current.position.ReadValue() : (Vector2)Input.mousePosition;
        RectTransform canvasRect = rootCanvas.transform as RectTransform;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, uiCam, out var local))
        {
            rect.anchoredPosition = local; // 마우스 위치로 이동
        }
    }
}



/* 클라이언트 플레이어 추락 버그 이전본
using UnityEngine;
using UnityEngine.UI;

public class CrosshairUI : MonoBehaviour
{
    [SerializeField] private Image crosshairImage;
    [SerializeField] private bool lockCursor = false;
    [SerializeField] private bool followMouse = true;
    [SerializeField] private Canvas rootCanvas;

    RectTransform rect = null;
    Camera uiCam = null; // Overlay가 아닐 때 사용할 카메라(현재는 오버레이 방식이라 null 상태)

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        if (rootCanvas == null) rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            uiCam = rootCanvas.worldCamera;
    }

    private void Reset()
    {
        crosshairImage = GetComponentInChildren<Image>(true);
    }

    public void Show(bool on)
    {
        if (crosshairImage != null) crosshairImage.enabled = on;

        if (lockCursor)
        {
            Cursor.visible = !on;
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
        }
        else
        {
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None; // ← 마우스 자유 이동
        }
    }

    private void LateUpdate()
    {
        if (!followMouse || rect == null || rootCanvas == null) return;

        // 화면 좌표 → 앵커 로컬 좌표
        Vector2 screenPos = UnityEngine.InputSystem.Mouse.current?.position.ReadValue() ?? Input.mousePosition;
        Vector2 local;
        RectTransform canvasRect = rootCanvas.transform as RectTransform;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPos, uiCam, out local))
        {
            rect.anchoredPosition = local; // 마우스 위치로 이동
        }
    }
}
*/