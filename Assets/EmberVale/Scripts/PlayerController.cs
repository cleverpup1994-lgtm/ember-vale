using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Camera-relative third-person movement. Story systems lock input during dialogue and cutscenes.</summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float turnSpeed = 720f;
    public float gravity = -20f;

    public static bool InputLocked;

    CharacterController cc;
    Transform cam;
    CharacterAnim anim;
    float vy;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        anim = GetComponent<CharacterAnim>();
        InputLocked = false;
    }

    void Start()
    {
        if (Camera.main) cam = Camera.main.transform;
    }

    void Update()
    {
        Vector2 input = Vector2.zero;
        var k = Keyboard.current;
        if (!InputLocked && k != null)
        {
            if (k.wKey.isPressed || k.upArrowKey.isPressed) input.y += 1f;
            if (k.sKey.isPressed || k.downArrowKey.isPressed) input.y -= 1f;
            if (k.dKey.isPressed || k.rightArrowKey.isPressed) input.x += 1f;
            if (k.aKey.isPressed || k.leftArrowKey.isPressed) input.x -= 1f;
        }

        Vector3 fwd = cam ? Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized : Vector3.forward;
        Vector3 right = cam ? Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized : Vector3.right;
        Vector3 move = fwd * input.y + right * input.x;
        if (move.sqrMagnitude > 1f) move.Normalize();

        if (move.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }

        if (cc.isGrounded && vy < 0f) vy = -2f;
        vy += gravity * Time.deltaTime;
        cc.Move((move * moveSpeed + Vector3.up * vy) * Time.deltaTime);

        if (anim)
        {
            bool armed = GameState.Choice == HeroChoice.Sword;
            bool moving = move.sqrMagnitude > 0.01f;
            if (moving) anim.Loop(armed ? "RunWeapon" : "Run");
            else anim.Loop(armed ? "IdleWeapon" : "Idle");
        }
    }
}
