using UnityEngine;

public class StrangeTwitch : MonoBehaviour
{
    public float interval = 1.6f;
    Vector3 home;
    float next;
    SpriteRenderer sr;

    void Start()
    {
        home = transform.position;
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + interval * Random.Range(0.5f, 1.5f);
        transform.position = home + (Vector3)(Random.insideUnitCircle * 0.06f);
        if (sr != null) sr.flipX = Random.value > 0.5f;
        if (sr != null && Random.value < 0.3f) StartCoroutine(Flicker());
    }

    System.Collections.IEnumerator Flicker()
    {
        for (int i = 0; i < 3; i++)
        {
            sr.color = new Color(0.8f, 0.7f, 1f, 0.6f);
            yield return new WaitForSeconds(0.05f);
            sr.color = Color.white;
            yield return new WaitForSeconds(0.05f);
        }
    }
}
