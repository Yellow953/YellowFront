using UnityEngine;
using UnityEngine.InputSystem;

namespace YellowFront.Core
{
    /// <summary>Top-down RTS camera: WASD / arrow keys / screen-edge pan, scroll zoom, Q/E rotate, middle-mouse drag rotate.</summary>
    public class RTSCamera : MonoBehaviour
    {
        [Header("Pan")]
        [SerializeField] float panSpeed = 40f;
        [SerializeField] float edgeSize = 12f;
        [SerializeField] bool edgePan = true;
        [Header("Zoom")]
        [SerializeField] float minHeight = 12f;
        [SerializeField] float maxHeight = 80f;
        [SerializeField] float zoomSpeed = 4f;
        [SerializeField] float zoomSmoothing = 10f;
        [Header("Rotation")]
        [SerializeField] float rotateSpeed = 90f;
        [SerializeField] float dragRotateSpeed = 0.2f;
        [Header("Bounds (world XZ)")]
        [SerializeField] Vector2 minBounds = new(-200, -200);
        [SerializeField] Vector2 maxBounds = new(200, 200);
        [SerializeField, Range(30f, 80f)] float pitch = 55f;

        float targetHeight;
        Transform cam;

        void Awake()
        {
            cam = GetComponentInChildren<Camera>().transform;
            targetHeight = Mathf.Clamp(cam.localPosition.y > 0 ? cam.localPosition.y : 40f, minHeight, maxHeight);
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            float dt = Time.unscaledDeltaTime;

            // Pan
            Vector2 move = Vector2.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
            if (edgePan && Application.isFocused)
            {
                Vector2 p = mouse.position.ReadValue();
                bool inside = p.x >= 0 && p.y >= 0 && p.x <= Screen.width && p.y <= Screen.height;
                if (!inside) { }
                else if (p.x <= edgeSize) move.x -= 1;
                else if (p.x >= Screen.width - edgeSize) move.x += 1;
                if (inside)
                {
                    if (p.y <= edgeSize) move.y -= 1;
                    else if (p.y >= Screen.height - edgeSize) move.y += 1;
                }
            }
            if (move.sqrMagnitude > 1f) move.Normalize();
            float heightScale = Mathf.Lerp(0.6f, 1.6f, Mathf.InverseLerp(minHeight, maxHeight, targetHeight));
            Vector3 delta = (transform.right * move.x + Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * move.y)
                            * (panSpeed * heightScale * dt);
            Vector3 pos = transform.position + delta;
            pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
            pos.z = Mathf.Clamp(pos.z, minBounds.y, maxBounds.y);
            transform.position = pos;

            // Rotate
            float rot = 0f;
            if (kb.qKey.isPressed) rot -= 1;
            if (kb.eKey.isPressed) rot += 1;
            float yaw = rot * rotateSpeed * dt;
            if (mouse.middleButton.isPressed) yaw += mouse.delta.ReadValue().x * dragRotateSpeed;
            transform.Rotate(Vector3.up, yaw, Space.World);

            // Zoom
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                targetHeight = Mathf.Clamp(targetHeight - Mathf.Sign(scroll) * zoomSpeed, minHeight, maxHeight);

            float h = Mathf.Lerp(cam.localPosition.y, targetHeight, 1f - Mathf.Exp(-zoomSmoothing * dt));
            float back = h / Mathf.Tan(pitch * Mathf.Deg2Rad);
            cam.localPosition = new Vector3(0f, h, -back);
            cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
