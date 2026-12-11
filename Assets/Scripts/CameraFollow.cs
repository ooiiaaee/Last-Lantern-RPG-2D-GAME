using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothTime = 0.15f;
    public Vector2 offset = new Vector2(0f, 0.5f);

    [Header("Confiner")]
    public bool useBounds = false;
    public Vector2 boundsMin = new Vector2(-10f, -10f);
    public Vector2 boundsMax = new Vector2(10f, 10f);

    [Header("Zoom")]
    public float zoomSpeed = 3f;

    Vector3 velocity;
    Vector3 basePos;
    Camera cam;
    float targetSize = -1f;
    float shakeAmount, shakeUntil;

    void Awake()
    {
        cam = GetComponent<Camera>();
        basePos = transform.position;
    }

    public void ZoomTo(float orthoSize) => targetSize = orthoSize;

    float logicalSize = -1f, appliedSize = -1f;

    float FitToScreen(float size)
    {
        if (!useBounds || cam == null || cam.aspect <= 16f / 9f + 0.01f) return size;
        float roomW = boundsMax.x - boundsMin.x;
        if (roomW <= 0f) return size;
        float allowedW = Mathf.Max(roomW, size * 2f * 16f / 9f);
        return Mathf.Max(2.5f, Mathf.Min(size, allowedW / (2f * cam.aspect)));
    }

    public void SnapToTarget()
    {
        if (target == null) return;
        Vector3 goal = new Vector3(target.position.x + offset.x, target.position.y + offset.y, basePos.z);
        if (useBounds && cam != null)
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            goal.x = Clamp(goal.x, boundsMin.x + w, boundsMax.x - w);
            goal.y = Clamp(goal.y, boundsMin.y + h, boundsMax.y - h);
        }
        basePos = goal;
        velocity = Vector3.zero;
        transform.position = goal;
    }

    public void Shake(float amount, float seconds)
    {
        amount *= GameOptions.Shake;
        if (amount <= 0f) return;
        shakeAmount = Mathf.Max(amount, Time.unscaledTime < shakeUntil ? shakeAmount : 0f);
        shakeUntil = Mathf.Max(shakeUntil, Time.unscaledTime + seconds);
    }

    void LateUpdate()
    {
        if (cam != null)
        {
            if (logicalSize < 0f || !Mathf.Approximately(cam.orthographicSize, appliedSize)) logicalSize = cam.orthographicSize;
            if (targetSize > 0f) logicalSize = Mathf.MoveTowards(logicalSize, targetSize, zoomSpeed * Time.unscaledDeltaTime);
            cam.orthographicSize = appliedSize = FitToScreen(logicalSize);
        }

        if (target != null)
        {
            Vector3 goal = new Vector3(target.position.x + offset.x, target.position.y + offset.y, basePos.z);
            if (useBounds && cam != null)
            {
                float h = cam.orthographicSize, w = h * cam.aspect;
                goal.x = Clamp(goal.x, boundsMin.x + w, boundsMax.x - w);
                goal.y = Clamp(goal.y, boundsMin.y + h, boundsMax.y - h);
            }
            basePos = Vector3.SmoothDamp(basePos, goal, ref velocity, smoothTime);
        }

        Vector3 shake = Vector3.zero;
        if (Time.unscaledTime < shakeUntil) shake = (Vector3)(Random.insideUnitCircle * shakeAmount);
        transform.position = basePos + shake;
    }

    static float Clamp(float v, float min, float max) => min > max ? (min + max) * 0.5f : Mathf.Clamp(v, min, max);
}
