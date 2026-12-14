using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;

namespace JaegerUndSammler
{
    /// <summary>
    /// Iso diorama camera: narrow field of view (or orthographic), rotates in 45 degree
    /// steps, zooms smoothly. Mouse: right/middle drag = pan, wheel = zoom.
    /// Keyboard: WASD/arrows, Q/E rotate. Touch: 1 finger pan, 2 fingers zoom + rotate.
    /// </summary>
    public sealed class IsoCameraRig : MonoBehaviour
    {
        [Header("View")]
        public bool orthographic = false;
        [Range(10, 60)] public float fieldOfView = 24f;
        [Range(20, 70)] public float pitch = 40f;
        public float yaw = 45f;
        [Tooltip("Visible height of the image in metres (zoom level).")]
        public float zoom = 18f;
        public float minZoom = 6f, maxZoom = 70f;

        [Header("Control")]
        public float panSpeed = 1.1f;
        public float smooth = 10f;

        public Camera Cam { get; private set; }
        public Vector3 Focus => focus;
        public float CurrentZoom => curZoom;
        public float ViewRadius => curZoom * 1.25f + 6f;
        public System.Func<float, float, float> GroundHeight;

        Vector3 focus, curFocus;
        float curYaw, curZoom;
        Vector2 lastMouse;
        bool dragging;
        float lastPinch, lastTwist;
        Vector2 lastTouchCenter;
        int lastTouchCount;

        void Awake()
        {
            Cam = GetComponentInChildren<Camera>();
            if (Cam == null)
            {
                var go = new GameObject("Kamera");
                go.transform.SetParent(transform, false);
                Cam = go.AddComponent<Camera>();
                go.tag = "MainCamera";
            }
            var urp = Cam.GetUniversalAdditionalCameraData();
            if (urp != null)
            {
                urp.renderPostProcessing = true;
                urp.renderShadows = true;
            }
            curYaw = yaw;
            curZoom = zoom;
            focus = curFocus = transform.position;
        }

        public void SetFocus(Vector3 p, bool instant = false)
        {
            focus = p;
            if (instant) { curFocus = p; ApplyTransform(); }
        }

        public void Rotate(int steps) => yaw += 45f * steps;

        public void SetZoom(float z, bool instant = false)
        {
            zoom = Mathf.Clamp(z, minZoom, maxZoom);
            if (instant) curZoom = zoom;
        }

        bool PointerOverUi()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            HandleKeyboard(dt);
            HandleMouse();
            HandleTouch();

            float k = 1f - Mathf.Exp(-smooth * dt);
            curFocus = Vector3.Lerp(curFocus, focus, k);
            curYaw = Mathf.LerpAngle(curYaw, yaw, k);
            curZoom = Mathf.Lerp(curZoom, zoom, k);
            if (GroundHeight != null)
            {
                float gy = GroundHeight(focus.x, focus.z);
                focus.y = Mathf.Lerp(focus.y, gy, 1f - Mathf.Exp(-4f * dt));
            }
            ApplyTransform();
        }

        void HandleKeyboard(float dt)
        {
            Vector2 move = Vector2.zero;
            if (InputShim.Key(KeyId.W) || InputShim.Key(KeyId.Up)) move.y += 1;
            if (InputShim.Key(KeyId.S) || InputShim.Key(KeyId.Down)) move.y -= 1;
            if (InputShim.Key(KeyId.D) || InputShim.Key(KeyId.Right)) move.x += 1;
            if (InputShim.Key(KeyId.A) || InputShim.Key(KeyId.Left)) move.x -= 1;
            if (move != Vector2.zero)
            {
                float speed = curZoom * panSpeed * (InputShim.Key(KeyId.Shift) ? 2.5f : 1f);
                Pan(move.normalized * speed * dt);
            }
            if (InputShim.KeyDown(KeyId.Q)) Rotate(-1);
            if (InputShim.KeyDown(KeyId.E)) Rotate(1);
            if (InputShim.Key(KeyId.Plus)) SetZoom(zoom * (1f - dt * 1.5f));
            if (InputShim.Key(KeyId.Minus)) SetZoom(zoom * (1f + dt * 1.5f));
        }

        void HandleMouse()
        {
            if (!InputShim.HasMouse) return;
            var mp = InputShim.MousePosition;
            float s = InputShim.Scroll;
            if (Mathf.Abs(s) > 0.001f && !PointerOverUi()) SetZoom(zoom * Mathf.Pow(0.87f, s));

            if ((InputShim.Down(Btn.Right) || InputShim.Down(Btn.Middle)) && !PointerOverUi()) { dragging = true; lastMouse = mp; }
            if (dragging && !InputShim.Held(Btn.Right) && !InputShim.Held(Btn.Middle)) dragging = false;
            if (dragging)
            {
                var d = mp - lastMouse;
                lastMouse = mp;
                float worldPerPixel = curZoom / Mathf.Max(1, Screen.height);
                Pan(new Vector2(-d.x, -d.y / Mathf.Sin(pitch * Mathf.Deg2Rad)) * worldPerPixel);
            }
        }

        void HandleTouch()
        {
            int n = InputShim.TouchCount;
            if (n == 1)
            {
                var p = InputShim.TouchPosition(0);
                if (lastTouchCount == 1)
                {
                    var d = p - lastTouchCenter;
                    float worldPerPixel = curZoom / Mathf.Max(1, Screen.height);
                    Pan(new Vector2(-d.x, -d.y / Mathf.Sin(pitch * Mathf.Deg2Rad)) * worldPerPixel);
                }
                lastTouchCenter = p;
            }
            else if (n >= 2)
            {
                var a = InputShim.TouchPosition(0);
                var b = InputShim.TouchPosition(1);
                float dist = Vector2.Distance(a, b);
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                var center = (a + b) * 0.5f;
                if (lastTouchCount >= 2)
                {
                    if (lastPinch > 1) SetZoom(zoom * lastPinch / Mathf.Max(1, dist));
                    float da = Mathf.DeltaAngle(lastTwist, ang);
                    yaw -= da;
                    var d = center - lastTouchCenter;
                    float worldPerPixel = curZoom / Mathf.Max(1, Screen.height);
                    Pan(new Vector2(-d.x, -d.y / Mathf.Sin(pitch * Mathf.Deg2Rad)) * worldPerPixel);
                }
                else
                {
                    // On release, snap rotation back to 45 degree steps.
                }
                lastPinch = dist; lastTwist = ang; lastTouchCenter = center;
            }
            if (n == 0 && lastTouchCount >= 2) yaw = Mathf.Round(yaw / 45f) * 45f;
            lastTouchCount = n;
        }

        /// <summary>Pan in screen axes (x = right, y = "into the image") in metres.</summary>
        public void Pan(Vector2 d)
        {
            var rot = Quaternion.Euler(0, curYaw, 0);
            var right = rot * Vector3.right;
            var fwd = rot * Vector3.forward;
            focus += right * d.x + fwd * d.y;
        }

        void ApplyTransform()
        {
            var rot = Quaternion.Euler(pitch, curYaw, 0);
            Cam.orthographic = orthographic;
            float dist;
            if (orthographic)
            {
                Cam.orthographicSize = curZoom * 0.5f;
                dist = 120f;
            }
            else
            {
                Cam.fieldOfView = fieldOfView;
                dist = curZoom * 0.5f / Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            }
            Cam.nearClipPlane = Mathf.Max(0.3f, dist * 0.2f);
            Cam.farClipPlane = dist + ViewRadius * 2.5f + 40f;
            transform.position = curFocus - rot * Vector3.forward * dist;
            transform.rotation = rot;
            Cam.transform.localPosition = Vector3.zero;
            Cam.transform.localRotation = Quaternion.identity;
            CameraDistance = dist;
            // Linear fog that starts behind the focus point: the play area stays crisp,
            // the streamed edge of the world fades into the sky colour.
            RenderSettings.fogStartDistance = dist + ViewRadius * 0.35f;
            RenderSettings.fogEndDistance = dist + ViewRadius * 1.15f;
        }

        public float CameraDistance { get; private set; }

        /// <summary>Ray from screen point (for picking).</summary>
        public Ray ScreenRay(Vector2 screen) => Cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0));
    }
}
