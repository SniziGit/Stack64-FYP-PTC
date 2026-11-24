using UnityEngine;

/// <summary>
/// Scene-level tracker that reports when the assigned "elderly" character
/// sits on any registered seat, recording which side group
/// ("Left Seats" / "Right Seats") the seat belongs to into a BoolTracker.
///
/// Add ONE instance per scene that needs elderly-seat tracking — it observes
/// every SeatManager.Seat, so SitInteraction stays generic and reusable.
/// </summary>
public class ElderlySeatTracker : MonoBehaviour
{
    [Tooltip("The NPC considered 'elderly' for tracking purposes")]
    [SerializeField] private GameObject elderlyNPC;

    [Tooltip("BoolTracker that receives the seating flags")]
    [SerializeField] private BoolTracker boolTracker;

    private bool tracked;

    private void Update()
    {
        if (tracked || elderlyNPC == null || boolTracker == null)
            return;

        SeatManager seatManager = SeatManager.Instance;
        if (seatManager == null)
            return;

        foreach (SeatManager.Seat seat in seatManager.Seats)
        {
            if (seat == null || seat.Occupant != elderlyNPC)
                continue;

            tracked = true;

            // Check if this seat position is parented to Left Seats or Right Seats
            Transform currentParent = seat.Position != null
                ? seat.Position
                : seat.Bench.transform;
            while (currentParent != null)
            {
                if (currentParent.name == "Left Seats")
                {
                    boolTracker.BusStation_elderlySatOnLeftSeats = true;
                    Debug.Log("Elderly sat on Left Seats");
                    break;
                }
                else if (currentParent.name == "Right Seats")
                {
                    boolTracker.BusStation_elderlySatOnRightSeats = true;
                    Debug.Log("Elderly sat on Right Seats");
                    break;
                }
                currentParent = currentParent.parent;
            }

            break;
        }
    }
}
