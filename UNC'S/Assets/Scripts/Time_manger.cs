using UnityEngine;

public class Time_manger : MonoBehaviour
{
    public float timer = 0f;
    public bool timeStart = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        timeStart = true;
    }

    // Update is called once per frame
    void Update()
    {
        timer += Time.deltaTime;

        // Example: trigger an event after 3 seconds
        if (timer >= 3f)
        {
        Debug.Log("3 seconds passed!");
        timer -= 3f; // Subtracting the target preserves leftover frame time
        }
    }
}
