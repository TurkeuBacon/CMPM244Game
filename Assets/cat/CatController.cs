using UnityEngine;
using UnityEngine.InputSystem;

public class CatController : MonoBehaviour {

    [SerializeField]
    private float walkSpeed, runSpeed;

    private Rigidbody2D rb;
    private CatAnimator catAnim;
    private Vector2 moveDir;
    private bool run;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start() {
        rb = GetComponent<Rigidbody2D>();
        catAnim = GetComponent<CatAnimator>();
        catAnim.setMaxSpeed(runSpeed);
    }

    // Update is called once per frame
    void Update() {
        moveDir = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) {
            moveDir += Vector2.up;
        }
        if (Keyboard.current.sKey.isPressed) {
            moveDir += Vector2.down;
        }
        if (Keyboard.current.aKey.isPressed) {
            moveDir += Vector2.left;
        }
        if (Keyboard.current.dKey.isPressed) {
            moveDir += Vector2.right;
        }
        run = Keyboard.current.shiftKey.isPressed;
    }

    void FixedUpdate() {
        rb.linearVelocity = moveDir.normalized * (run ? runSpeed : walkSpeed);
    }
}
