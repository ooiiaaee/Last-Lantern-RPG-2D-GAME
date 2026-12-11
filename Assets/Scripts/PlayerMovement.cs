using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;
    public float runSpeed = 8.5f;
    public float diagonalRunFactor = 0.8f;

    private Rigidbody2D rb;
    private Vector2 input;
    private bool running;
    private Stamina stamina;
    private float slowFactor = 1f, slowUntil;

    public void Slow(float factor, float seconds) { slowFactor = factor; slowUntil = Time.time + seconds; }

    public bool IsRunning => running && input.sqrMagnitude > 0.01f;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "House") { speed *= 0.75f; runSpeed *= 0.75f; }
    }

    void Update()
    {
        input.x = Input.GetAxisRaw("Horizontal");
        input.y = Input.GetAxisRaw("Vertical");
        if (TouchControls.Active && TouchControls.Move != Vector2.zero) input = TouchControls.Move;
        input = input.normalized;
        if (stamina == null) stamina = GetComponent<Stamina>();
        running = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) || Pad.RunHeld || TouchControls.RunHeld) && (stamina == null || stamina.CanRun);
    }

    void FixedUpdate()
    {
        float k = Time.time < slowUntil ? slowFactor : 1f;
        float v = running ? runSpeed : speed;
        if (running && Mathf.Abs(input.x) > 0.1f && Mathf.Abs(input.y) > 0.1f) v *= diagonalRunFactor;
        rb.linearVelocity = input * v * k;
    }
}
