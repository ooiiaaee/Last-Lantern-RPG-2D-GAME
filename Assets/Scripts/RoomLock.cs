using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[RequireComponent(typeof(Collider2D))]
public class RoomLock : MonoBehaviour
{
    public Tilemap walls;
    public TileBase sealTile;
    public Vector3Int[] sealCells;
    public Transform[] spawnPoints;
    public GameObject[] wave1, wave2, wave3;
    public string clearedFlag = "crypt_room_cleared";

    [Header("Reward")]
    public Sprite rewardSprite;
    public string rewardItem = "crypt_key";
    public string rewardMessage = "Crypt Key!   It must open the iron door to the east.";
    public string rewardUsedFlag = "crypt_door_open";

    bool started;

    void Start()
    {
        var s = GameState.Instance;
        if (!s.HasFlag(clearedFlag)) return;
        started = true;
        if (!s.HasItem(rewardItem) && !s.HasFlag(rewardUsedFlag)) DropReward();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (started || !other.CompareTag("Player")) return;
        started = true;
        StartCoroutine(Fight());
    }

    IEnumerator Fight()
    {
        var hud = PrologueHUD.Instance;
        foreach (var c in sealCells) walls.SetTile(c, sealTile);
        var cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.Shake(0.15f, 0.4f);
        if (hud != null) hud.ShowCaption("The doors slam shut!", 2f);
        AudioFx.Music("boss");
        AudioFx.Play("slam", 0.8f);
        yield return new WaitForSeconds(0.8f);

        foreach (var wave in new[] { wave1, wave2, wave3 })
        {
            if (wave == null || wave.Length == 0) continue;
            var alive = new List<GameObject>();
            for (int i = 0; i < wave.Length; i++)
            {
                if (wave[i] == null) continue;
                var p = spawnPoints[i % spawnPoints.Length].position;
                var e = Instantiate(wave[i], p, Quaternion.identity);
                e.AddComponent<RiseFromGround>();
                alive.Add(e);
                yield return new WaitForSeconds(0.15f);
            }
            while (alive.Exists(e => e != null)) yield return null;
            yield return new WaitForSeconds(0.7f);
        }

        foreach (var c in sealCells) walls.SetTile(c, null);
        GameState.Instance.SetFlag(clearedFlag);
        AudioFx.SceneMusic();
        AudioFx.Play("solve");
        if (hud != null) hud.ShowCaption("The room falls silent. The doors open.", 2.5f);
        if (cam != null) cam.Shake(0.1f, 0.3f);
        DropReward();
    }

    void DropReward()
    {
        if (string.IsNullOrEmpty(rewardItem)) return;
        var p = ItemPickup.Spawn(transform.position, ItemPickup.Kind.Item, 1, rewardSprite != null ? new[] { rewardSprite } : null);
        p.itemId = rewardItem;
        p.message = rewardMessage;
    }
}
