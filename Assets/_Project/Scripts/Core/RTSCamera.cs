using UnityEngine;
using UnityEngine.InputSystem;

namespace YellowFront.Core
{
    /// <summary>Top-down RTS camera: arrow keys / screen-edge / middle-drag pan, scroll zoom, , and . (or Alt + middle-drag) rotate, Space jumps to the last event.</summary>
    public class RTSCamera : MonoBehaviour
    {
        [Header("Pan")]
        [SerializeField] float panSpeed = 40f;
        [SerializeField] float edgeSize = 12f;
        [SerializeField] bool edgePan = true;
        [Header("Zoom")]
        [SerializeField] float minHeight = 17f;
        [SerializeField] float maxHeight = 112f;
        [SerializeField] float zoomSpeed = 5.5f;
        [SerializeField] float zoomSmoothing = 10f;
        [Header("Rotation")]
        [SerializeField] float rotateSpeed = 90f;
        [SerializeField] float dragRotateSpeed = 0.2f;
        [Header("Bounds (world XZ)")]
        [SerializeField] Vector2 minBounds = new(-200, -200);
        [SerializeField] Vector2 maxBounds = new(200, 200);
        [Header("Pitch (varies with zoom)")]
        [SerializeField, Range(30f, 80f)] float pitchNear = 40f;
        [SerializeField, Range(30f, 80f)] float pitchFar = 52f;
        [SerializeField, Range(30f, 80f)] float pitch = 48f;   // current, derived each frame

        [Header("HUD")]
        [Tooltip("Fraction of the screen height covered by the bottom console. The look-at point sits in the middle of the area above it.")]
        [SerializeField, Range(0f, 0.4f)] float consoleFraction = UI.ConsoleFrame.Base / 1080f;

        float targetHeight;
        static RTSCamera instance;
        float shake;

        /// <summary>A heavy blast near the middle of the view jolts the camera a little.</summary>
        public static void Shake(Vector3 at, float strength)
        {
            if (instance == null) return;
            var d = at - instance.transform.position;
            d.y = 0f;
            float near = 1f - d.magnitude / 70f;
            if (near > 0f) instance.shake = Mathf.Min(1f, instance.shake + strength * near * 0.6f);
        }
        Transform cam;
        Camera camera_;

        void Awake()
        {
            instance = this;
            camera_ = GetComponentInChildren<Camera>(); cam = camera_.transform;
            targetHeight = Mathf.Clamp(cam.localPosition.y > 0 ? cam.localPosition.y : 74f, minHeight, maxHeight);
        }

        public void Focus(Vector3 p) => transform.position = new Vector3(Mathf.Clamp(p.x, minBounds.x, maxBounds.x), transform.position.y, Mathf.Clamp(p.z, minBounds.y, maxBounds.y));

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null || mouse == null) return;
            float dt = Time.unscaledDeltaTime;

            // Pan
            Vector2 move = Vector2.zero;
            if (Keybindings.Held(Cmd.PanUp)) move.y += 1;
            if (Keybindings.Held(Cmd.PanDown)) move.y -= 1;
            if (Keybindings.Held(Cmd.PanRight)) move.x += 1;
            if (Keybindings.Held(Cmd.PanLeft)) move.x -= 1;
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
            if (mouse.middleButton.isPressed && !Keybindings.Alt)
            {
                var d = mouse.delta.ReadValue() * (-0.0025f * targetHeight);
                delta += transform.right * d.x + Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized * d.y;
            }
            if (Keybindings.Pressed(Cmd.JumpToEvent) && UI.EventFeed.JumpTarget(out var spot))
                delta += new Vector3(spot.x - transform.position.x, 0f, spot.z - transform.position.z);
            Vector3 pos = transform.position + delta;
            pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
            pos.z = Mathf.Clamp(pos.z, minBounds.y, maxBounds.y);
            transform.position = pos;

            // Rotate
            float rot = 0f;
            if (Keybindings.Held(Cmd.RotateLeft)) rot -= 1;
            if (Keybindings.Held(Cmd.RotateRight)) rot += 1;
            float yaw = rot * rotateSpeed * dt;
            if (mouse.middleButton.isPressed && Keybindings.Alt) yaw += mouse.delta.ReadValue().x * dragRotateSpeed;
            transform.Rotate(Vector3.up, yaw, Space.World);

            // Zoom
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
                targetHeight = Mathf.Clamp(targetHeight - Mathf.Sign(scroll) * zoomSpeed, minHeight, maxHeight);

            float h = Mathf.Lerp(cam.localPosition.y, targetHeight, 1f - Mathf.Exp(-zoomSmoothing * dt));
            pitch = Mathf.Lerp(pitchNear, pitchFar, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(minHeight, maxHeight, h)));
            float back = h / Mathf.Tan(pitch * Mathf.Deg2Rad);
            shake = Mathf.MoveTowards(shake, 0f, dt * 2.2f);
            float jolt = shake * shake * 0.9f, t = Time.unscaledTime * 34f;
            cam.localPosition = new Vector3((Mathf.PerlinNoise(t, 0f) - 0.5f) * jolt, h, -back + (Mathf.PerlinNoise(0f, t) - 0.5f) * jolt);
            cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Slides the image up by half the console's height, so the rig's look-at point is centred in the visible area above the HUD
        /// (Focus / jump-to / minimap clicks all land there). Done in the projection, so rotation and zoom stay symmetric.</summary>
        void LateUpdate()
        {
            if (camera_ == null) return;
            camera_.ResetProjectionMatrix();
            var p = camera_.projectionMatrix;
            p.m12 = -consoleFraction;
            camera_.projectionMatrix = p;
        }
    }
}
