using System;
using System.Collections;
using UnityEngine;

public static class BossCinematics
{
    static CameraFollow Cam()
    {
        var c = Camera.main;
        return c != null ? c.GetComponent<CameraFollow>() : null;
    }

    static PlayerCombat Player()
    {
        var p = GameObject.FindWithTag("Player");
        return p != null ? p.GetComponent<PlayerCombat>() : null;
    }

    struct Shot { public Transform target; public float size, smooth; }

    static Shot Save(CameraFollow cam)
    {
        var c = cam.GetComponent<Camera>();
        return new Shot { target = cam.target, size = c != null ? c.orthographicSize : 6f, smooth = cam.smoothTime };
    }

    static void Restore(CameraFollow cam, Shot s, float smooth)
    {
        cam.target = s.target;
        cam.smoothTime = smooth;
        cam.ZoomTo(s.size);
    }

    static IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }

    static IEnumerator Swell(Transform t, float amount, float time)
    {
        if (t == null) yield break;
        Vector3 home = t.localScale;
        for (float k = 0f; k < time; k += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            float e = Mathf.Sin(Mathf.Clamp01(k / time) * Mathf.PI);
            t.localScale = home * (1f + amount * e);
            yield return null;
        }
        if (t != null) t.localScale = home;
    }

    public static IEnumerator Intro(MonoBehaviour host, Transform boss, string bossName, string epithet, Func<IEnumerator> talk)
    {
        var hud = PrologueHUD.Instance;
        var cam = Cam();
        var pc = Player();
        PlayerLock.Set(true);
        if (pc != null) pc.Invulnerable = true;
        if (cam == null || boss == null)
        {
            if (talk != null) yield return talk();
            if (hud != null) yield return hud.BossNameCard(bossName, epithet);
            if (pc != null) pc.Invulnerable = false;
            PlayerLock.Set(false);
            yield break;
        }
        var shot = Save(cam);

        if (hud != null) hud.Letterbox(true, 0.7f);
        AudioFx.Eerie();
        cam.smoothTime = 0.9f;
        cam.target = boss;
        cam.ZoomTo(shot.size * 0.72f);
        yield return Wait(1.8f);
        AudioFx.Play("enemy", 0.6f, 0.8f);
        cam.Shake(0.05f, 0.35f);
        yield return Swell(boss, 0.06f, 0.35f);
        yield return Wait(0.5f);

        if (talk != null)
        {
            if (hud != null) hud.Letterbox(false, 0.35f);
            yield return Wait(0.35f);
            yield return talk();
            if (hud != null) hud.Letterbox(true, 0.35f);
            yield return Wait(0.35f);
        }

        cam.smoothTime = 0.25f;
        cam.ZoomTo(shot.size * 0.58f);
        AudioFx.Play("roar");
        cam.Shake(0.3f, 1.1f);
        if (hud != null) hud.Flash(new Color(1f, 1f, 1f, 0.35f), 0.4f);
        host.StartCoroutine(Swell(boss, 0.14f, 0.9f));
        yield return Wait(0.5f);
        if (hud != null) yield return hud.BossNameCard(bossName, epithet);

        Restore(cam, shot, 0.55f);
        if (hud != null) hud.Letterbox(false, 0.6f);
        yield return Wait(0.8f);
        cam.smoothTime = shot.smooth;
        if (pc != null) pc.Invulnerable = false;
        PlayerLock.Set(false);
    }

    public static IEnumerator Phase(Transform boss, string caption)
    {
        var hud = PrologueHUD.Instance;
        var cam = Cam();
        var pc = Player();
        if (cam == null || boss == null) yield break;
        var shot = Save(cam);
        PlayerLock.Set(true);
        if (pc != null) pc.Invulnerable = true;
        if (hud != null) hud.Letterbox(true, 0.25f);
        cam.smoothTime = 0.2f;
        cam.target = boss;
        cam.ZoomTo(shot.size * 0.65f);
        Time.timeScale = 0.6f;
        if (!string.IsNullOrEmpty(caption) && hud != null) hud.ShowCaption(caption, 2.6f);
        yield return Wait(1.4f);
        Time.timeScale = 1f;
        Restore(cam, shot, 0.35f);
        if (hud != null) hud.Letterbox(false, 0.35f);
        yield return Wait(0.4f);
        cam.smoothTime = shot.smooth;
        if (pc != null) pc.Invulnerable = false;
        PlayerLock.Set(false);
    }

    public static IEnumerator Finale(Transform boss)
    {
        var hud = PrologueHUD.Instance;
        var cam = Cam();
        var pc = Player();
        if (pc != null) pc.Invulnerable = true;
        if (cam == null || boss == null) yield break;
        var shot = Save(cam);
        PlayerLock.Set(true);
        Vector3 spot = boss.position;
        var anchor = new GameObject("FinaleShot").transform;
        anchor.position = spot;
        cam.smoothTime = 0.12f;
        cam.target = anchor;
        cam.ZoomTo(shot.size * 0.55f);
        cam.zoomSpeed *= 3f;
        if (hud != null) hud.Letterbox(true, 0.3f);
        Time.timeScale = 0.2f;
        AudioFx.Play("slam", 0.6f, 1f);
        cam.Shake(0.18f, 1.2f);
        yield return Wait(1.3f);
        Time.timeScale = 1f;
        cam.zoomSpeed /= 3f;
        if (hud != null) hud.Flash(new Color(1f, 0.97f, 0.88f, 0.9f), 1.2f);
        AudioFx.Play("enemydie", 0.5f, 1f);
        yield return Wait(1.4f);
        Restore(cam, shot, 0.6f);
        if (hud != null) hud.Letterbox(false, 0.6f);
        yield return Wait(0.7f);
        cam.smoothTime = shot.smooth;
        UnityEngine.Object.Destroy(anchor.gameObject);
        PlayerLock.Set(false);
    }
}
