using System.Collections;
using UnityEngine;

public class RunTutorial : MonoBehaviour
{
    IEnumerator Start()
    {
        var s = GameState.Instance;
        if (s.HasFlag("tut_run") || s.HasFlag("prologue_done")) yield break;
        yield return new WaitForSeconds(1.5f);
        var hud = PrologueHUD.Instance;
        var player = GameObject.FindWithTag("Player");
        if (hud == null || player == null) yield break;
        var move = player.GetComponent<PlayerMovement>();
        Vector3 start = player.transform.position;
        while (Vector3.Distance(player.transform.position, start) < 1.5f) yield return null;
        while (hud.StepVisible || hud.DialogueOpen) yield return null;

        const string text = "It's a long way up the path. Hold <color=#F2C462>SHIFT</color> to run.";
        hud.ShowStep(text);
        s.SetFlag("tut_run");
        while (hud.StepText != text) yield return null;
        float ran = 0f, shown = 0f;
        while (ran < 1f || shown < 3.2f)
        {
            if (hud.DialogueOpen || hud.StepText != text) { s.SetFlag("tut_run"); hud.HideStep(); yield break; }
            shown += Time.deltaTime;
            if (move != null && move.IsRunning) ran += Time.deltaTime;
            yield return null;
        }
        s.SetFlag("tut_run");
        hud.CompleteStep();
    }
}
