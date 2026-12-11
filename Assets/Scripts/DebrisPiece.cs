using UnityEngine;

public class DebrisPiece : MonoBehaviour
{
    public Vector2 velocity;
    float life = 0.55f, t;
    SpriteRenderer sr;

    void Start() => sr = GetComponent<SpriteRenderer>();

    void Update()
    {
        t += Time.deltaTime;
        velocity.y -= 12f * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (sr != null) sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, 1f - t / life);
        if (t >= life) Destroy(gameObject);
    }
}
