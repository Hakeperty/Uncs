using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEditor.Searcher.SearcherWindow.Alignment;

public class Player_controller : MonoBehaviour
{
    public float speed = 1.0f;
    public float jumpStrength = 1.0f;
    public bool isGrounded = false;
    public float horizontal = 0.0f; // horizontal velocity
    public float vertical = 0.0f; // vertical velocity

    private Rigidbody2D rb;
    private Heart_manager hearts;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); //Gets rigidbody component
    }

    private void FixedUpdate()
    {
        bool isLeftPressed = ((Keyboard.current.aKey.isPressed) || (Keyboard.current.leftArrowKey.isPressed));
        bool isRightPressed = ((Keyboard.current.dKey.isPressed) || (Keyboard.current.rightArrowKey.isPressed));
        bool isSpacePressed = ((Keyboard.current.spaceKey.isPressed) || (Keyboard.current.upArrowKey.isPressed));

        if (isLeftPressed || isRightPressed) //checks if input left or right
        {
            int direction = isLeftPressed ? -1 : 1; //sets direction based on input
            
            if (direction == 0)
            {
                horizontal = 1.0f * direction; // sets velocity to direction
            }
            transform.localPosition = new Vector3(rb.position.x + direction * speed * Time.deltaTime, rb.position.y, 1);
        }

        if (isSpacePressed && isGrounded) // Jumping
        {
            vertical = 1.0f * jumpStrength;
            transform.localPosition = new Vector3(rb.position.x, rb.position.y + vertical, 1);
        }
    }

    // Update is called once per frame
    void Update()
    {
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.CompareTag("Map"))
        {
            isGrounded = true;
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Map"))
        {
            isGrounded = false;
        }
    }
}
