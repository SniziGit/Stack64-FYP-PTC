using UnityEngine;

public class BoolTracker : MonoBehaviour
{
    public static new BoolTracker Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public bool BusStation_helpedElderly = false;
    public bool BusStation_stoppedBoys = false;
    public bool BusStation_elderlySatOnLeftSeats = false;
    public bool BusStation_elderlySatOnRightSeats = false;
}
