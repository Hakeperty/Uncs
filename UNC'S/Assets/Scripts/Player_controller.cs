using UnityEngine;
using UnityEngine.InputSystem;

public class Player_controller : MonoBehaviour
{
    public float speed = 1.0f;
    private Rigidbody2D rb;
    private Heart_manager hearts;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody2D>(); //Gets rigidbody component
        hearts = FindAnyObjectByType<Heart_manager>(); //finds the heart manager in the scene
    }

    private void OnDestroy()
    {
        // unsubscribe from static events so we don't leak references
        Time_manger.OnTimeUp -= HandleTimeUp;
    }

    private void OnEnable()
    {
        Time_manger.OnTimeUp += HandleTimeUp;
    }

    private void HandleTimeUp()
    {
        // Mario-style: running out of time costs you a life (here, all your hearts)
        Debug.Log("Player died from TIME UP!");
        if (hearts != null) hearts.TakeDamage();
    }

    // Call this when the player touches an enemy/hazard (e.g. via a collision trigger)
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // plain string compare instead of CompareTag: CompareTag throws if the tag isn't defined in the project yet
        if (collision.gameObject.tag == "Enemy" || collision.gameObject.tag == "Hazard")
        {
            if (hearts != null && !hearts.TakeDamage())
            {
                // game over - deactivate the player or reload the level here
                Debug.Log("Player is out of hearts!");
            }
        }
    }

    // Power-up hooks: mushroom makes you big, shrinking puts you back to small (1 heart)
    public void MakeBig()
    {
        if (hearts != null)
        {
            hearts.SetSize(true);
            transform.localScale = transform.localScale * 1.5f; // grow the sprite, Mario-style
        }
    }

    public void MakeSmall()
    {
        if (hearts != null)
        {
            hearts.SetSize(false);
            transform.localScale = transform.localScale / 1.5f;
        }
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
