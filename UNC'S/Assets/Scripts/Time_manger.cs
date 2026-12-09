using System;
using UnityEngine;

public class Time_manger : MonoBehaviour
{
    [Header("Level time")]
    public float startingTime = 300f;   // Mario-style: level starts at 300
    public float currentTime;            // counts down to 0
    public bool isRunning = true;

    // Fired when the timer hits zero (time over!)
    public static event Action OnTimeUp;

    void Start()
    {
        currentTime = startingTime;
        isRunning = true;
    }

    // Freeze the clock the moment the player dies, so it doesn't keep ticking
    // behind the game over screen.
    void OnEnable()  { Heart_manager.OnGameOver += StopForGameOver; }
    void OnDisable() { Heart_manager.OnGameOver -= StopForGameOver; }

    void StopForGameOver()
    {
        isRunning = false;
    }

    void Update()
    {
        if (!isRunning) return;

        // Mario ticks the clock once per second, not every frame
        currentTime -= Time.deltaTime;

        if (currentTime <= 0f)
        {
            currentTime = 0f;
            isRunning = false;
            OnTimeUp?.Invoke();
            Debug.Log("TIME UP!");
        }
    }

    public void ResetTimer()
    {
        currentTime = startingTime;
        isRunning = true;
    }
}
