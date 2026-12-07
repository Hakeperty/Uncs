using UnityEngine;
using UnityEngine.InputSystem;

public class Player_controller : MonoBehaviour
{

    private Rigidbody2D rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>();

    }

    private void FixedUpdate()
    {
        float horizontal = 0.0f;

        bool isLeftPressed = ((Keyboard.current.aKey.isPressed) || (Keyboard.current.leftArrowKey.isPressed));
        bool isRightPressed = ((Keyboard.current.dKey.isPressed) || (Keyboard.current.rightArrowKey.isPressed));

        if (isLeftPressed || isRightPressed)
        {
            int direction = isLeftPressed ? -1 : 1;
            
            if (direction == 0)
            {
                horizontal = 1.0f * direction;
            }
            transform.localScale = new Vector3(direction, 1, 1);

        }

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
