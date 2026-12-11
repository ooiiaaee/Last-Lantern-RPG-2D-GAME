using UnityEngine;

public static class Pad
{
    public static bool Confirm => Input.GetKeyDown(KeyCode.JoystickButton0);
    public static bool Back => Input.GetKeyDown(KeyCode.JoystickButton1);
    public static bool Roll => Input.GetKeyDown(KeyCode.JoystickButton1);
    public static bool Attack => Input.GetKeyDown(KeyCode.JoystickButton2);
    public static bool AttackHeld => Input.GetKey(KeyCode.JoystickButton2);
    public static bool UseItem => Input.GetKeyDown(KeyCode.JoystickButton3);
    public static bool RunHeld => Input.GetKey(KeyCode.JoystickButton4) || Input.GetKey(KeyCode.JoystickButton8);
    public static bool FastForwardHeld => Input.GetKey(KeyCode.JoystickButton5);
    public static bool Pause => Input.GetKeyDown(KeyCode.JoystickButton7);
    public static bool Bag => Input.GetKeyDown(KeyCode.JoystickButton6);

    static int navFrame = -1, navY;
    static bool stickHeld;

    public static int NavY
    {
        get
        {
            if (navFrame == Time.frameCount) return navY;
            navFrame = Time.frameCount;
            float v = 0f;
            try { v = Input.GetAxisRaw("Vertical"); } catch { }
            bool held = Mathf.Abs(v) > 0.6f;
            bool keys = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow);
            navY = held && !stickHeld && !keys ? (v > 0f ? -1 : 1) : 0;
            stickHeld = held;
            return navY;
        }
    }
}
