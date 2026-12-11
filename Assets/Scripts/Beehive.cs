using System.Collections.Generic;
using UnityEngine;

public class Beehive : Breakable
{
    public float noticeRange = 3.5f;
    public float spawnInterval = 5f;
    public int maxBees = 3;

    readonly List<GameObject> bees = new List<GameObject>();
    Transform player;
    float next;

    protected override void Awake()
    {
        base.Awake();
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (broken || spawnOnBreak == null || player == null || Time.time < next) return;
        if (Vector2.Distance(player.position, transform.position) > noticeRange) return;
        next = Time.time + spawnInterval;
        Release();
    }

    protected override void OnHit(Vector2 direction)
    {
        Release();
    }

    void Release()
    {
        bees.RemoveAll(b => b == null);
        if (spawnOnBreak == null || bees.Count >= maxBees) return;
        var bee = Instantiate(spawnOnBreak, transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.6f, 0f), Quaternion.identity);
        bees.Add(bee);
    }
}
