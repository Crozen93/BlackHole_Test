using UnityEngine;
using UnityEngine.InputSystem;

namespace BlackHoleGame
{
    // Moves the hole after the finger or the mouse. The drag is relative: the hole repeats the movement
    // and does not jump under the finger. What happens to the obstacles is up to AbsorptionSystem.
    // Runs after the camera (-30) and before the absorption (-10).
    [DefaultExecutionOrder(-20)]
    public sealed class BlackHole : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private HoleConfig config;

        // Both are relative to the camera, so the hole travels up together with it.
        private Vector2 offset;
        private Vector2 targetOffset;
        private Vector2 lastPointer;
        private bool dragging;

        public HoleConfig Config => config;
        public Vector2 Position { get; private set; }
        // Together with Position it gives the path of the hole during this frame.
        public Vector2 PreviousPosition { get; private set; }
        public bool InputEnabled { get; set; } = true;

        private Vector2 CameraPosition => viewCamera.transform.position;

        private void Start()
        {
            Position = PreviousPosition = transform.position;
            offset = targetOffset = Position - CameraPosition;
        }

        private void Update()
        {
            PreviousPosition = Position;
            ReadInput();

            // Exp keeps the smoothing the same at 30 and 60 fps.
            float t = 1f - Mathf.Exp(-config.FollowSharpness * Time.deltaTime);
            offset = Vector2.Lerp(offset, targetOffset, t);
            Position = CameraPosition + offset;
            transform.position = new Vector3(Position.x, Position.y, transform.position.z);
        }

        private void ReadInput()
        {
            Pointer pointer = Pointer.current;
            if (!InputEnabled || pointer == null || !pointer.press.isPressed)
            {
                dragging = false;
                return;
            }

            Vector2 screenPoint = pointer.position.ReadValue();
            if (!dragging)
            {
                // The first touch only remembers the point, so the hole stays where it is.
                dragging = true;
                lastPointer = screenPoint;
                return;
            }

            Vector2 delta = PlaneMath.ScreenToPlane(viewCamera, screenPoint) - PlaneMath.ScreenToPlane(viewCamera, lastPointer);
            lastPointer = screenPoint;
            targetOffset = ClampToScreen(targetOffset + delta * config.DragSensitivity);
        }

        private Vector2 ClampToScreen(Vector2 value)
        {
            Vector2 limit = PlaneMath.VisibleHalfSize(viewCamera) - Vector2.one * config.ScreenMargin;
            value.x = Mathf.Clamp(value.x, -limit.x, limit.x);
            value.y = Mathf.Clamp(value.y, -limit.y, limit.y);
            return value;
        }

        // Shows the zones in the scene view, it helps to tune the config.
        private void OnDrawGizmosSelected()
        {
            if (config == null) return;

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, config.OuterRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, config.DiscRadius);
        }
    }
}
