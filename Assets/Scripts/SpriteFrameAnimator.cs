using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFrameAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 8f;

    SpriteRenderer sr;
    float timer;
    int index;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0)
        {
            var loop = NpcIdle.For(frames[0], out float loopFps);
            if (loop != null) { frames = loop; fps = loopFps; index = Random.Range(0, loop.Length); }
        }
        if (frames != null && frames.Length > 0) sr.sprite = frames[index];
    }

    void Update()
    {
        if (frames == null || frames.Length == 0 || fps <= 0f) return;
        timer += Time.deltaTime * fps;
        if (timer < 1f) return;
        int steps = (int)timer;
        timer -= steps;
        index = (index + steps) % frames.Length;
        sr.sprite = frames[index];
    }

    public void Play(Sprite[] newFrames, float newFps)
    {
        fps = newFps;
        if (newFrames == frames) return;
        frames = newFrames;
        index = 0;
        timer = 0f;
        if (frames != null && frames.Length > 0) sr.sprite = frames[0];
    }
}
