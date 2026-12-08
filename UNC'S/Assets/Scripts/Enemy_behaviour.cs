using UnityEngine;

public class Enemy_behaviour : MonoBehaviour
{
    public GameObject Player;
    public Rigidbody2D rb;

    public float stride;
    public int enemyType = 1;



    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        stride = 0.5f;
        rb = GetComponent<Rigidbody2D>(); // grab the rigidbody BEFORE touching it
        rb.gravityScale = 50.0f;
        Player = GameObject.FindGameObjectWithTag("Player");
    }

    private void FixedUpdate()
    {
        rb.transform.localPosition = new Vector2((transform.localPosition.x + stride), transform.localPosition.y);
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
