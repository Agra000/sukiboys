using UnityEngine;

namespace Sukiboys.CameraSystem
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.14f;

        [Header("Arena Bounds Clamp")]
        [SerializeField] private bool clampToBounds = true;
        [SerializeField] private Vector2 arenaSize = new Vector2(60f, 60f);
        [SerializeField] private float borderMargin = 2.5f;

        private Camera _cam;
        private Vector3 _velocity;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        public void ConfigureBounds(Vector2 size, float margin)
        {
            arenaSize = size;
            borderMargin = margin;
        }

        public Vector3 ComputeClampedPosition(Vector3 desired, float halfViewWidth, float halfViewHeight)
        {
            if (!clampToBounds)
            {
                return desired;
            }

            float maxExtentX = arenaSize.x * 0.5f + borderMargin;
            float maxExtentY = arenaSize.y * 0.5f + borderMargin;

            float minX = -maxExtentX + halfViewWidth;
            float maxX = maxExtentX - halfViewWidth;
            float minY = -maxExtentY + halfViewHeight;
            float maxY = maxExtentY - halfViewHeight;

            float clampedX = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : 0f;
            float clampedY = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : 0f;

            return new Vector3(clampedX, clampedY, desired.z);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (_cam == null)
            {
                _cam = GetComponent<Camera>();
            }

            float halfHeight = _cam != null && _cam.orthographic ? _cam.orthographicSize : 0f;
            float halfWidth = _cam != null && _cam.orthographic ? halfHeight * _cam.aspect : 0f;

            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            Vector3 clamped = ComputeClampedPosition(desired, halfWidth, halfHeight);
            transform.position = Vector3.SmoothDamp(transform.position, clamped, ref _velocity, smoothTime);
        }
    }
}
