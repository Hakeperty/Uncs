using UnityEngine;

public class Enemy_behaviour : MonoBehaviour
{
    public GameObject Player;
    public Rigidbody2D rb;

    public float stride;
    public int enemyType = 1;

    private Sprite_animator anim;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        stride = 0.5f;
        rb = GetComponent<Rigidbody2D>(); // grab the rigidbody BEFORE touching it
        rb.gravityScale = 50.0f;
        Player = GameObject.FindGameObjectWithTag("Player");
        anim = GetComponent<Sprite_animator>();
        if (anim != null) anim.Play("walk");
    }

    private void FixedUpdate()
    {
        rb.transform.localPosition = new Vector2((transform.localPosition.x + stride), transform.localPosition.y);
        if (anim != null) anim.SetFacing(stride > 0 ? 1 : -1); // look the way we're walking
    }

    void Update()
    {
        
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("EnemyWall"))
        {
            stride *= -1;
        }
    }
}
