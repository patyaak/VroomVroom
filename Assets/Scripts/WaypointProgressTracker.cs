using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class WaypointProgressTracker : MonoBehaviour
{
    public Waypoint startWaypoint;
    private List<Waypoint> waypointChain;
    private float totalTrackLength = 0f;

    private void Awake()
    {
        waypointChain = new List<Waypoint>();
        Waypoint current = startWaypoint;

        // Build waypoint chain and calculate total track length
        while (current != null)
        {
            waypointChain.Add(current);
            if (current.nextWaypoint != null)
            {
                totalTrackLength += Vector3.Distance(current.transform.position, current.nextWaypoint.transform.position);
            }
            current = current.nextWaypoint;
        }
    }

    public float GetProgress(Vector3 position)
    {
        if (waypointChain.Count == 0) return 0f;

        // Find closest segment
        int bestSegmentIndex = 0;
        float bestDistance = float.MaxValue;
        float segmentT = 0f;
        float accumulatedDistance = 0f;

        for (int i = 0; i < waypointChain.Count - 1; i++)
        {
            Vector3 start = waypointChain[i].transform.position;
            Vector3 end = waypointChain[i + 1].transform.position;
            Vector3 segment = end - start;
            float segmentLength = segment.magnitude;

            Vector3 startToPos = position - start;
            float t = Vector3.Dot(startToPos, segment.normalized) / segmentLength;
            t = Mathf.Clamp01(t);

            Vector3 projectedPoint = Vector3.Lerp(start, end, t);
            float dist = Vector3.Distance(position, projectedPoint);

            if (dist < bestDistance)
            {
                bestDistance = dist;
                bestSegmentIndex = i;
                segmentT = t;
            }
        }

        // Calculate accumulated distance up to best segment
        for (int i = 0; i < bestSegmentIndex; i++)
        {
            accumulatedDistance += Vector3.Distance(
                waypointChain[i].transform.position,
                waypointChain[i + 1].transform.position
            );
        }

        // Add distance within the best segment
        accumulatedDistance += segmentT * Vector3.Distance(
            waypointChain[bestSegmentIndex].transform.position,
            waypointChain[bestSegmentIndex + 1].transform.position
        );

        // Return normalized progress (0 to 1)
        return accumulatedDistance / totalTrackLength;
    }

    public Vector3 GetPositionAtProgress(float progress)
    {
        if (waypointChain == null || waypointChain.Count == 0) return Vector3.zero;

        progress = Mathf.Clamp01(progress) * (waypointChain.Count - 1);
        int index = Mathf.FloorToInt(progress);
        float t = progress - index;

        if (index >= waypointChain.Count - 1)
            return waypointChain[waypointChain.Count - 1].transform.position;

        return Vector3.Lerp(
            waypointChain[index].transform.position,
            waypointChain[index + 1].transform.position,
            t
        );
    }
}