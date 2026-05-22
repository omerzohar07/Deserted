// Deserted/Core/CameraFollow.cs
// Smooth top-down camera that tracks the player.
// Supports zoom: mouse scroll wheel (PC) and pinch gesture (mobile).

using UnityEngine;

namespace Deserted.Core
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float     smoothSpeed = 8f;
        [SerializeField] private Vector3   offset      = new Vector3(0f, 0f, -10f);

        [Header("Zoom")]
        [SerializeField] private float minZoom       = 3f;
        [SerializeField] private float maxZoom       = 12f;
        [SerializeField] private float zoomSpeed     = 3f;   // scroll sensitivity
        [SerializeField] private float pinchSpeed    = 0.04f; // pinch sensitivity
        [SerializeField] private float zoomSmoothing = 8f;

        public Vector3 ShakeOffset { get; set; }

        private Camera _cam;
        private float  _targetSize;

        // Pinch tracking
        private float _lastPinchDist;

        private void Awake()
        {
            _cam        = GetComponent<Camera>();
            _targetSize = _cam != null ? _cam.orthographicSize : 6f;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired    = target.position + offset + ShakeOffset;
            transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);

            HandleZoomInput();

            if (_cam != null)
                _cam.orthographicSize = Mathf.Lerp(
                    _cam.orthographicSize, _targetSize, zoomSmoothing * Time.deltaTime);
        }

        private void HandleZoomInput()
        {
            // Mouse scroll wheel (PC + phone-on-PC mode)
            float scroll = Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _targetSize = Mathf.Clamp(_targetSize - scroll * zoomSpeed, minZoom, maxZoom);
                return;
            }

            // Pinch gesture (two fingers)
            if (Input.touchCount == 2)
            {
                float dist = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);

                if (Input.GetTouch(1).phase == TouchPhase.Began)
                {
                    _lastPinchDist = dist;
                    return;
                }

                float delta = _lastPinchDist - dist;
                _targetSize     = Mathf.Clamp(_targetSize + delta * pinchSpeed, minZoom, maxZoom);
                _lastPinchDist  = dist;
            }
        }
    }
}
