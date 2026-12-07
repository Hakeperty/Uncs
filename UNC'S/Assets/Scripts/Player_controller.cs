using UnityEngine;
using UnityEngine.InputSystem;

public class Player_controller : MonoBehaviour
{
    public float speed = 1.0f;
    private Rigidbody2D rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); //Gets rigidbody component

    }

    private void FixedUpdate()
    {
        float horizontal = 0.0f; // horizontal velocity

        bool isLeftPressed = ((Keyboard.current.aKey.isPressed) || (Keyboard.current.leftArrowKey.isPressed));
        bool isRightPressed = ((Keyboard.current.dKey.isPressed) || (Keyboard.current.rightArrowKey.isPressed));
        // WHY USE BOOLS?!?!
        // TODO: FIX IT.


        if (isLeftPressed || isRightPressed) //checks if input left or right
        {
            int direction = isLeftPressed ? -1 : 1; //sets direction based on input
            
            if (direction == 0)
            {
                horizontal = 1.0f * direction; // sets velocity to direction
            }
            transform.localPosition = new Vector3(rb.position.x + direction * speed * Time.deltaTime, rb.position.y, 1);
            //fixed to localPostion instead of localScale change and mde the player move to current x + dictection
            // INSANE FIX!!!!!!!!!
        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
