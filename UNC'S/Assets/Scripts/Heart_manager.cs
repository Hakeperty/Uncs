using JetBrains.Annotations;
using UnityEngine;

public class Heart_manager : MonoBehaviour
{
    public int Active_lives = 1;
    public float Total_lives = 5;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Active_lives = 1;
        Total_lives = 5;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
