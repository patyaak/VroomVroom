using UnityEngine;

public class WrongDirectionDetector : MonoBehaviour
{
    public enum TrackType
    {
        Spline,
        WaypointTracker
    }

    [Header("Track Reference")]
    public TrackType trackType = TrackType.Spline;
    
    [Tooltip("Root GameObject containing path point children, or assign pathPoints directly.")]
    public Transform pathRoot;
    public Transform[] pathPoints;
    public bool loopPath = true;

    [Tooltip("If using WaypointProgressTracker instead of Spline path points.")]
    public WaypointProgressTracker waypointTracker;

    [Header("Player & Target UI")]
    [Tooltip("List of player car transforms (e.g. for car selection). The active car in hierarchy will be tracked.")]
    public System.Collections.Generic.List<Transform> playerCars = new System.Collections.Generic.List<Transform>();

    [Tooltip("Single player car transform (optional).")]
    public Transform playerCar;
    
    [Tooltip("GameObject UI element (e.g. named 'Wrong Direction') to activate when driving wrong way.")]
    public GameObject wrongDirectionUI;

    [Header("Detection Settings")]
    [Tooltip("Dot product threshold. Below this value (-0.2 means > 100 degrees off track direction), wrong direction triggers.")]
    [Range(-1f, 0.5f)]
    public float wrongDirectionThreshold = -0.2f;

    [Tooltip("Time in seconds player must be facing wrong direction before UI activates (prevents flicker during spins).")]
    public float activationDelay = 0.25f;

    [Header("Debug")]
    public bool drawGizmos = true;

    private Vector3 currentTrackForward = Vector3.forward;
    private float wrongDirectionTimer = 0f;
    private bool isWrongDirection = false;
    private Transform currentActiveCar;

    private void Start()
    {
        FindReferencesIfNeeded();

        if (wrongDirectionUI != null)
        {
            wrongDirectionUI.SetActive(false);
        }
    }

    private void Update()
    {
        currentActiveCar = GetActivePlayerCar();
        if (currentActiveCar == null)
        {
            FindReferencesIfNeeded();
            currentActiveCar = GetActivePlayerCar();
            if (currentActiveCar == null) return;
        }

        Vector3 trackForward = GetTrackForwardDirection(currentActiveCar.position);
        currentTrackForward = trackForward;

        if (trackForward.sqrMagnitude < 0.001f)
            return;

        Vector3 playerForward = currentActiveCar.forward;

        // Flatten vectors on horizontal XZ plane for accurate 2D track direction comparison
        Vector3 playerForward2D = Vector3.ProjectOnPlane(playerForward, Vector3.up).normalized;
        Vector3 trackForward2D = Vector3.ProjectOnPlane(trackForward, Vector3.up).normalized;

        float dot = Vector3.Dot(playerForward2D, trackForward2D);

        bool headingWrongWay = dot < wrongDirectionThreshold;

        if (headingWrongWay)
        {
            wrongDirectionTimer += Time.deltaTime;
            if (wrongDirectionTimer >= activationDelay)
            {
                isWrongDirection = true;
            }
        }
        else
        {
            wrongDirectionTimer = 0f;
            isWrongDirection = false;
        }

        if (wrongDirectionUI != null && wrongDirectionUI.activeSelf != isWrongDirection)
        {
            wrongDirectionUI.SetActive(isWrongDirection);
        }
    }

    public Transform GetActivePlayerCar()
    {
        if (playerCar != null && playerCar.gameObject.activeInHierarchy)
        {
            return playerCar;
        }

        if (playerCars != null)
        {
            foreach (Transform car in playerCars)
            {
                if (car != null && car.gameObject.activeInHierarchy)
                {
                    return car;
                }
            }
        }

        return null;
    }

    private void FindReferencesIfNeeded()
    {
        // 1. Auto-find Player Cars if list/single is empty or null
        if (GetActivePlayerCar() == null)
        {
            PlayerCarController[] controllers = FindObjectsOfType<PlayerCarController>();
            foreach (var controller in controllers)
            {
                if (controller != null && !playerCars.Contains(controller.transform))
                {
                    playerCars.Add(controller.transform);
                }
            }

            if (playerCars.Count == 0)
            {
                GameObject[] playerObjs = GameObject.FindGameObjectsWithTag("Player");
                foreach (var playerObj in playerObjs)
                {
                    if (playerObj != null && !playerCars.Contains(playerObj.transform))
                    {
                        playerCars.Add(playerObj.transform);
                    }
                }
            }
        }

        // 2. Auto-find Path / Spline from OpponentCarSplineFollower if present
        if (pathPoints == null || pathPoints.Length == 0)
        {
            if (pathRoot != null)
            {
                pathPoints = GetChildTransforms(pathRoot);
            }
            else
            {
                OpponentCarSplineFollower splineFollower = FindObjectOfType<OpponentCarSplineFollower>();
                if (splineFollower != null)
                {
                    if (splineFollower.pathRoot != null)
                    {
                        pathRoot = splineFollower.pathRoot;
                        pathPoints = GetChildTransforms(pathRoot);
                    }
                    else if (splineFollower.pathPoints != null && splineFollower.pathPoints.Length > 0)
                    {
                        pathPoints = splineFollower.pathPoints;
                    }
                }
            }
        }

        // 3. Auto-find Waypoint Tracker if path points not found
        if (waypointTracker == null)
        {
            waypointTracker = FindObjectOfType<WaypointProgressTracker>();
        }

        // 4. Auto-find UI GameObject named "Wrong Direction" or "WrongDirection"
        if (wrongDirectionUI == null)
        {
            wrongDirectionUI = GameObject.Find("Wrong Direction");
            if (wrongDirectionUI == null)
            {
                wrongDirectionUI = GameObject.Find("WrongDirection");
            }
        }
    }

    private Transform[] GetChildTransforms(Transform root)
    {
        Transform[] children = new Transform[root.childCount];
        for (int i = 0; i < root.childCount; i++)
        {
            children[i] = root.GetChild(i);
        }
        return children;
    }

    public Vector3 GetTrackForwardDirection(Vector3 position)
    {
        if (trackType == TrackType.Spline && pathPoints != null && pathPoints.Length >= 2)
        {
            return GetSplineSegmentDirection(position);
        }
        else if (waypointTracker != null)
        {
            return GetWaypointTrackerDirection(position);
        }

        return Vector3.forward;
    }

    private Vector3 GetSplineSegmentDirection(Vector3 position)
    {
        int pointCount = pathPoints.Length;
        int bestIndex = 0;
        float minDistanceSqr = float.MaxValue;
        Vector3 bestSegmentDirection = Vector3.forward;

        int segmentCount = loopPath ? pointCount : pointCount - 1;

        for (int i = 0; i < segmentCount; i++)
        {
            Vector3 start = pathPoints[i].position;
            Vector3 end = pathPoints[(i + 1) % pointCount].position;

            Vector3 segment = end - start;
            float segmentLengthSqr = segment.sqrMagnitude;
            if (segmentLengthSqr < 0.0001f) continue;

            float t = Vector3.Dot(position - start, segment) / segmentLengthSqr;
            t = Mathf.Clamp01(t);

            Vector3 projection = start + t * segment;
            float distSqr = (position - projection).sqrMagnitude;

            if (distSqr < minDistanceSqr)
            {
                minDistanceSqr = distSqr;
                bestIndex = i;
                bestSegmentDirection = segment.normalized;
            }
        }

        return bestSegmentDirection;
    }

    private Vector3 GetWaypointTrackerDirection(Vector3 position)
    {
        // Sample progress slightly ahead to get tangent direction
        float currentProgress = waypointTracker.GetProgress(position);
        float nextProgress = Mathf.Repeat(currentProgress + 0.01f, 1f);

        Vector3 posA = waypointTracker.GetPositionAtProgress(currentProgress);
        Vector3 posB = waypointTracker.GetPositionAtProgress(nextProgress);

        Vector3 dir = posB - posA;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
    }

    private void OnDrawGizmosSelected()
    {
        Transform activeCar = GetActivePlayerCar();
        if (!drawGizmos || activeCar == null) return;

        Gizmos.color = isWrongDirection ? Color.red : Color.green;
        Gizmos.DrawRay(activeCar.position + Vector3.up * 1.5f, activeCar.forward * 3f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(activeCar.position + Vector3.up * 1.5f, currentTrackForward * 3f);
    }
}
