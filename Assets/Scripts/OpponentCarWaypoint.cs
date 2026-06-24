using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static RaceUIManager;

public class OpponentCarWaypoint : MonoBehaviour, IRaceParticipant
{
    [Header("Opponent Car")]
    public OpponentCar opponentCar;
    public Waypoint currentWayPoint;

    private void Awake()
    {
        if (opponentCar == null)
        {
            opponentCar = GetComponent<OpponentCar>();
        }
    }

    private void Start()
    {
        if (currentWayPoint != null && opponentCar != null)
        {
            opponentCar.LocateDestination(currentWayPoint.GetPosition());
        }
    }

    private void Update()
    {
        if (opponentCar.destinationReached && currentWayPoint.nextWaypoint != null)
        {
            currentWayPoint = currentWayPoint.nextWaypoint;
            opponentCar.LocateDestination(currentWayPoint.GetPosition());
        }
    }
    public float GetRaceProgress(WaypointProgressTracker tracker)
    {
        if (currentWayPoint == null) return 0f;
        return tracker.GetProgress(currentWayPoint.transform.position);
    }

    public Vector3 GetPositionForRanking()
    {
        return currentWayPoint != null ? currentWayPoint.transform.position : transform.position;
    }
}
