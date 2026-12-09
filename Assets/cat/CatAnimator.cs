using UnityEngine;

public class CatAnimator : MonoBehaviour
{

    [SerializeField]
    private float maxSpeed;

    private Rigidbody2D rb;
    private Animator animator;
    private SpriteRenderer spriteRenderer;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        animator = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // Update is called once per frame
    void Update()
    {
        float normal_speed = rb.linearVelocity.magnitude / maxSpeed;
        if(rb.linearVelocity.x < 0f) {
            spriteRenderer.flipX = true;
        } else if(rb.linearVelocity.x > 0f) {
            spriteRenderer.flipX = false;
        }
        animator.SetFloat("normal_speed", normal_speed);
        // if(normal_speed < 0.1 && Random.value * 300f > 299f) {
        //     animator.SetTrigger("groom");
        //     Debug.Log("Grooming!");
        // }
    }

    public void setMaxSpeed(float maxSpeed) {
        this.maxSpeed = maxSpeed;
    }
}
