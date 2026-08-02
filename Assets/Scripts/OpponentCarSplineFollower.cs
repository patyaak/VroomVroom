using UnityEngine;
using static RaceUIManager;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class OpponentCarSplineFollower : MonoBehaviour, IRaceParticipant
{
    public enum PathFollowMode
    {
        Linear,
        Spline
    }

    [Header("Path")]
    public Transform pathRoot;
    public Transform[] pathPoints;
    public PathFollowMode followMode = PathFollowMode.Linear;
    public bool loopPath;
    [Range(0f, 1f)] public float startProgress;
    public float laneOffset;
    public float verticalOffset = 0.05f;

    [Header("Path Gizmos")]
    public bool drawPathGizmos = true;
    public bool drawPointLabels = true;
    public bool drawDirectionArrows = true;
    public float pointGizmoRadius = 0.6f;
    public float arrowSize = 1.5f;

    [Header("Movement")]
    public bool canMove;
    public float maxSpeed = 18f;
    public float acceleration = 8f;
    public float rotationSmoothness = 8f;
    public float lookAheadDistance = 0.02f;
    public bool makeRigidbodyKinematic = true;

    [Header("Ground Alignment")]
    public bool snapToGround = true;
    public LayerMask groundMask = ~0;
    public float groundRayHeight = 3f;
    public float groundRayDistance = 8f;
    public float groundClearance = 0.1f;
    public float groundPositionSmoothness = 20f;
    public float groundNormalSmoothness = 12f;

    [Header("Opponent Avoidance")]
    public bool avoidOtherOpponents = true;
    [Tooltip("How far ahead/around to detect other cars for avoidance.")]
    public float avoidanceDetectionRadius = 8f;
    [Tooltip("How far to the side to steer when avoiding (lane change amount).")]
    public float avoidanceLaneOffset = 2.75f;
    [Tooltip("How smoothly the car steers into and out of the avoidance lane. Higher = faster transition.")]
    public float avoidanceSmoothness = 3f;
    [Tooltip("How close another car must be before triggering a lane change.")]
    public float avoidanceTriggerDistance = 6f;
    [Tooltip("How far away a car must be before the avoidance lane change ends.")]
    public float avoidanceClearDistance = 10f;
    public float frontBlockDistance = 5f;
    public float sideBlockWidth = 2.2f;
    public float blockedBrakeSpeed = 18f;
    public float pathBlockDistance = 8f;
    [Tooltip("Minimum distance before the separation force kicks in.")]
    public float separationMinDistance = 5f;
    [Tooltip("Strength multiplier for the separation push.")]
    public float separationStrength = 0.5f;

    private LTSpline path;
    private Vector3[] linearPoints;
    private float[] linearDistances;
    private float linearPathDistance;
    private Rigidbody carRigidbody;
    private Collider carCollider;
    private float progress;
    private float currentSpeed;
    private int completedLaps;
    private Vector3 smoothedGroundPosition;
    private Vector3 smoothedGroundNormal = Vector3.up;
    private bool hasGroundPosition;
    private float currentAvoidanceOffset;
    private float targetAvoidanceOffset;
    private bool isAvoidingOpponent;

    private static readonly System.Collections.Generic.List<OpponentCarSplineFollower> ActiveFollowers =
        new System.Collections.Generic.List<OpponentCarSplineFollower>();

    private void OnEnable()
    {
        if (!ActiveFollowers.Contains(this))
        {
            ActiveFollowers.Add(this);
        }
    }

    private void OnDisable()
    {
        ActiveFollowers.Remove(this);
    }

    private void Awake()
    {
        DisableOldWaypointMovement();

        carRigidbody = GetComponent<Rigidbody>();
        carCollider = GetComponent<Collider>();
        if (carCollider == null)
        {
            carCollider = GetComponentInChildren<Collider>();
        }

        if (carRigidbody != null)
        {
            carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            carRigidbody.isKinematic = makeRigidbodyKinematic;
        }

        BuildPath();
        progress = startProgress;
    }

    private void FixedUpdate()
    {
        if (!canMove)
            return;

        float pathDistance = GetPathDistance();

        if (pathDistance <= 0f)
            return;

        float targetSpeed = IsOpponentBlockingFront() || IsOpponentBlockingPathProgress() ? 0f : maxSpeed;
        float speedChange = targetSpeed > currentSpeed ? acceleration : blockedBrakeSpeed;
        currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, speedChange * Time.fixedDeltaTime);
        progress += (currentSpeed / pathDistance) * Time.fixedDeltaTime;

        if (loopPath)
        {
            if (progress >= 1f)
            {
                completedLaps += Mathf.FloorToInt(progress);
                progress = Mathf.Repeat(progress, 1f);
            }
        }
        else
        {
            progress = Mathf.Clamp01(progress);
        }

        UpdateAvoidanceOffset();

        Vector3 position = GetPathPosition(progress);
        Vector3 lookPosition = GetPathPosition(GetLookAheadProgress());
        Vector3 groundNormal = Vector3.up;

        if (snapToGround)
        {
            position = SnapPositionToGround(position, ref smoothedGroundPosition, ref smoothedGroundNormal, ref hasGroundPosition);
            groundNormal = smoothedGroundNormal;

            Vector3 lookGroundPosition = lookPosition;
            Vector3 lookGroundNormal = groundNormal;
            bool hasLookGroundPosition = false;
            lookPosition = SnapPositionToGround(lookPosition, ref lookGroundPosition, ref lookGroundNormal, ref hasLookGroundPosition);
        }

        // Smooth separation: gradually pushes cars apart when they're too close.
        UpdateSeparation(ref position);

        Vector3 direction = Vector3.ProjectOnPlane(lookPosition - position, groundNormal);

        Quaternion targetRotation = transform.rotation;
        if (direction.sqrMagnitude > 0.001f)
        {
            targetRotation = Quaternion.LookRotation(direction.normalized, groundNormal);
        }

        Quaternion nextRotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSmoothness * Time.fixedDeltaTime
        );

        // Always use MovePosition/MoveRotation so physics collision detection works,
        // even for kinematic rigidbodies (required for Continuous collision detection).
        if (carRigidbody != null)
        {
            carRigidbody.MovePosition(position);
            carRigidbody.MoveRotation(nextRotation);
        }
        else
        {
            transform.SetPositionAndRotation(position, nextRotation);
        }
    }

    public float GetRaceProgress(WaypointProgressTracker tracker)
    {
        return completedLaps + progress;
    }

    public Vector3 GetPositionForRanking()
    {
        return transform.position;
    }

    public void SetMovementEnabled(bool isEnabled)
    {
        canMove = isEnabled;

        if (!isEnabled)
        {
            currentSpeed = 0f;
        }
    }

    private void BuildPath(bool logWarnings = true)
    {
        Transform[] points = pathPoints;

        if ((points == null || points.Length == 0) && pathRoot != null)
        {
            points = new Transform[pathRoot.childCount];
            for (int i = 0; i < pathRoot.childCount; i++)
            {
                points[i] = pathRoot.GetChild(i);
            }
        }

        if (points == null || points.Length < 2)
        {
            if (logWarnings)
                Debug.LogWarning($"{name} needs at least 2 spline path points.", this);

            return;
        }

        Vector3[] splinePoints = BuildSplinePoints(points);
        path = new LTSpline(splinePoints);

        BuildLinearPath(points);
    }

    private Vector3[] BuildSplinePoints(Transform[] points)
    {
        Vector3[] splinePoints = new Vector3[points.Length + 2];

        if (loopPath)
        {
            splinePoints[0] = points[points.Length - 1].position;
            for (int i = 0; i < points.Length; i++)
            {
                splinePoints[i + 1] = points[i].position;
            }
            splinePoints[splinePoints.Length - 1] = points[0].position;
        }
        else
        {
            splinePoints[0] = points[0].position;
            for (int i = 0; i < points.Length; i++)
            {
                splinePoints[i + 1] = points[i].position;
            }
            splinePoints[splinePoints.Length - 1] = points[points.Length - 1].position;
        }

        return splinePoints;
    }

    private Vector3 GetPathPosition(float pathProgress)
    {
        float wrappedProgress = loopPath ? Mathf.Repeat(pathProgress, 1f) : Mathf.Clamp01(pathProgress);

        if (followMode == PathFollowMode.Linear)
            return GetLinearPathPosition(wrappedProgress);

        Vector3 center = path.point(wrappedProgress);
        Vector3 ahead = path.point(loopPath ? Mathf.Repeat(wrappedProgress + lookAheadDistance, 1f) : Mathf.Clamp01(wrappedProgress + lookAheadDistance));
        Vector3 forward = ahead - center;

        Vector3 right = forward.sqrMagnitude > 0.001f
            ? Vector3.Cross(Vector3.up, forward.normalized)
            : transform.right;

        return center + right * GetTotalLaneOffset() + Vector3.up * verticalOffset;
    }

    private void BuildLinearPath(Transform[] points)
    {
        int pointCount = loopPath ? points.Length + 1 : points.Length;
        linearPoints = new Vector3[pointCount];
        linearDistances = new float[pointCount];

        for (int i = 0; i < points.Length; i++)
        {
            linearPoints[i] = points[i].position;
        }

        if (loopPath)
        {
            linearPoints[linearPoints.Length - 1] = points[0].position;
        }

        linearPathDistance = 0f;
        linearDistances[0] = 0f;

        for (int i = 1; i < linearPoints.Length; i++)
        {
            linearPathDistance += Vector3.Distance(linearPoints[i - 1], linearPoints[i]);
            linearDistances[i] = linearPathDistance;
        }
    }

    private Vector3 GetLinearPathPosition(float pathProgress)
    {
        if (linearPoints == null || linearPoints.Length == 0 || linearPathDistance <= 0f)
            return transform.position;

        float targetDistance = Mathf.Clamp01(pathProgress) * linearPathDistance;

        for (int i = 0; i < linearPoints.Length - 1; i++)
        {
            if (targetDistance > linearDistances[i + 1])
                continue;

            float segmentDistance = linearDistances[i + 1] - linearDistances[i];
            float segmentProgress = segmentDistance > 0f
                ? (targetDistance - linearDistances[i]) / segmentDistance
                : 0f;

            Vector3 center = Vector3.Lerp(linearPoints[i], linearPoints[i + 1], segmentProgress);
            Vector3 forward = linearPoints[i + 1] - linearPoints[i];

            Vector3 right = forward.sqrMagnitude > 0.001f
                ? Vector3.Cross(Vector3.up, forward.normalized)
                : transform.right;

            return center + right * GetTotalLaneOffset() + Vector3.up * verticalOffset;
        }

        return linearPoints[linearPoints.Length - 1] + Vector3.up * verticalOffset;
    }

    private float GetTotalLaneOffset()
    {
        return laneOffset + currentAvoidanceOffset;
    }

    /// <summary>
    /// Smooth lane-change avoidance system. When a nearby opponent is detected,
    /// the car commits to steering left or right. It holds that offset until
    /// the opponent is fully clear, then smoothly returns to its original lane.
    /// </summary>
    private void UpdateAvoidanceOffset()
    {
        if (!avoidOtherOpponents || ActiveFollowers.Count <= 1)
        {
            // No opponents — smoothly return to center.
            targetAvoidanceOffset = 0f;
            isAvoidingOpponent = false;
            currentAvoidanceOffset = Mathf.Lerp(currentAvoidanceOffset, 0f, avoidanceSmoothness * Time.fixedDeltaTime);
            return;
        }

        // Find the closest opponent.
        float closestDistance = float.MaxValue;
        OpponentCarSplineFollower closestOpponent = null;
        Vector3 closestToOther = Vector3.zero;

        for (int i = 0; i < ActiveFollowers.Count; i++)
        {
            OpponentCarSplineFollower other = ActiveFollowers[i];
            if (other == null || other == this)
                continue;

            Vector3 toOther = other.transform.position - transform.position;
            toOther.y = 0f;
            float dist = toOther.magnitude;

            if (dist < closestDistance)
            {
                closestDistance = dist;
                closestOpponent = other;
                closestToOther = toOther;
            }
        }

        if (closestOpponent == null)
        {
            targetAvoidanceOffset = 0f;
            isAvoidingOpponent = false;
            currentAvoidanceOffset = Mathf.Lerp(currentAvoidanceOffset, 0f, avoidanceSmoothness * Time.fixedDeltaTime);
            return;
        }

        // Phase 1: TRIGGER — opponent is close, start a lane change.
        if (closestDistance < avoidanceTriggerDistance)
        {
            if (!isAvoidingOpponent)
            {
                // Decide which side to steer to (away from the opponent).
                // Positive dot = opponent is to our right → steer left (negative offset).
                // Negative dot = opponent is to our left → steer right (positive offset).
                float sideSign = Vector3.Dot(transform.right, closestToOther);
                targetAvoidanceOffset = sideSign >= 0f ? -avoidanceLaneOffset : avoidanceLaneOffset;
                isAvoidingOpponent = true;
            }
            // If already avoiding, keep the committed direction (don't flip mid-maneuver).
        }
        // Phase 2: HOLD — still somewhat close, maintain the lane offset.
        else if (closestDistance < avoidanceClearDistance && isAvoidingOpponent)
        {
            // Keep the current target offset, just hold position in the avoidance lane.
        }
        // Phase 3: CLEAR — opponent is far away, smoothly return to the original lane.
        else
        {
            targetAvoidanceOffset = 0f;
            isAvoidingOpponent = false;
        }

        // Smoothly interpolate toward the target offset for a natural lane-change feel.
        currentAvoidanceOffset = Mathf.Lerp(
            currentAvoidanceOffset,
            targetAvoidanceOffset,
            avoidanceSmoothness * Time.fixedDeltaTime
        );
    }

    /// <summary>
    /// Uses Box Colliders (Physics.ComputePenetration) to accurately detect physical
    /// 3D box overlaps between kinematic opponent cars, and shifts currentAvoidanceOffset
    /// so position changes persist smoothly without snapping back on subsequent frames.
    /// </summary>
    private void UpdateSeparation(ref Vector3 position)
    {
        if (!avoidOtherOpponents || ActiveFollowers.Count <= 1)
            return;

        for (int i = 0; i < ActiveFollowers.Count; i++)
        {
            OpponentCarSplineFollower other = ActiveFollowers[i];
            if (other == null || other == this)
                continue;

            Vector3 toOther = other.transform.position - position;
            toOther.y = 0f;
            float distance = toOther.magnitude;

            if (distance > 15f) // Quick distance check for efficiency
                continue;

            // 1. Box Collider Physical Overlap Check via Physics.ComputePenetration
            if (carCollider != null && other.carCollider != null)
            {
                Vector3 direction;
                float dist;
                bool isPenetrating = Physics.ComputePenetration(
                    carCollider, position, transform.rotation,
                    other.carCollider, other.transform.position, other.transform.rotation,
                    out direction, out dist
                );

                if (isPenetrating && dist > 0.001f)
                {
                    direction.y = 0f;
                    float lateralShift = Vector3.Dot(transform.right, direction.normalized) * dist;

                    if (Mathf.Abs(lateralShift) < 0.01f)
                    {
                        float pushSide = Vector3.Dot(transform.right, toOther) >= 0f ? -1f : 1f;
                        lateralShift = pushSide * dist;
                    }

                    // Crucial: Update currentAvoidanceOffset so the change persists on future frames!
                    currentAvoidanceOffset += lateralShift * separationStrength;
                    targetAvoidanceOffset = currentAvoidanceOffset;
                    position += transform.right * (lateralShift * separationStrength);
                    continue;
                }
            }

            // 2. Proximity Proactive Nudge (before colliders touch)
            if (separationMinDistance > 0f && distance < separationMinDistance && distance > 0.01f)
            {
                float lateralDot = Vector3.Dot(transform.right, toOther);
                float pushSide = lateralDot >= 0f ? -1f : 1f;
                float overlapAmount = (separationMinDistance - distance) * Time.fixedDeltaTime;

                currentAvoidanceOffset += pushSide * overlapAmount * separationStrength;
                position += transform.right * (pushSide * overlapAmount * separationStrength);
            }
        }
    }

    private bool IsOpponentBlockingFront()
    {
        if (!avoidOtherOpponents || ActiveFollowers.Count <= 1)
            return false;

        for (int i = 0; i < ActiveFollowers.Count; i++)
        {
            OpponentCarSplineFollower other = ActiveFollowers[i];
            if (other == null || other == this)
                continue;

            Vector3 toOther = other.transform.position - transform.position;
            float forwardDistance = Vector3.Dot(transform.forward, toOther);

            if (forwardDistance <= 0f || forwardDistance > frontBlockDistance)
                continue;

            float sideDistance = Mathf.Abs(Vector3.Dot(transform.right, toOther));
            if (sideDistance <= sideBlockWidth)
                return true;
        }

        return false;
    }

    private bool IsOpponentBlockingPathProgress()
    {
        if (!avoidOtherOpponents || ActiveFollowers.Count <= 1)
            return false;

        for (int i = 0; i < ActiveFollowers.Count; i++)
        {
            OpponentCarSplineFollower other = ActiveFollowers[i];
            if (other == null || other == this || other.pathRoot != pathRoot)
                continue;

            float distanceAhead = GetProgressDistanceAhead(progress, other.progress) * GetPathDistance();

            if (distanceAhead > 0f && distanceAhead < pathBlockDistance)
                return true;
        }

        return false;
    }

    private float GetProgressDistanceAhead(float myProgress, float otherProgress)
    {
        if (loopPath)
        {
            return Mathf.Repeat(otherProgress - myProgress, 1f);
        }

        return otherProgress - myProgress;
    }

    private Vector3 SnapPositionToGround(
        Vector3 position,
        ref Vector3 smoothedPosition,
        ref Vector3 smoothedNormal,
        ref bool hasSmoothedPosition
    )
    {
        Vector3 rayOrigin = position + Vector3.up * groundRayHeight;
        RaycastHit[] hits = Physics.RaycastAll(
            rayOrigin,
            Vector3.down,
            groundRayDistance,
            groundMask,
            QueryTriggerInteraction.Ignore
        );

        RaycastHit? bestHit = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform.root == transform.root)
                continue;

            if (hits[i].distance < bestDistance)
            {
                bestDistance = hits[i].distance;
                bestHit = hits[i];
            }
        }

        if (bestHit.HasValue)
        {
            RaycastHit hit = bestHit.Value;
            Vector3 targetPosition = hit.point + hit.normal * groundClearance;

            if (!hasSmoothedPosition)
            {
                smoothedPosition = targetPosition;
                smoothedNormal = hit.normal;
                hasSmoothedPosition = true;
            }
            else
            {
                smoothedPosition = Vector3.Lerp(
                    smoothedPosition,
                    targetPosition,
                    groundPositionSmoothness * Time.fixedDeltaTime
                );
                smoothedNormal = Vector3.Slerp(
                    smoothedNormal,
                    hit.normal,
                    groundNormalSmoothness * Time.fixedDeltaTime
                ).normalized;
            }

            return smoothedPosition;
        }

        return position;
    }

    private float GetPathDistance()
    {
        if (followMode == PathFollowMode.Linear)
            return linearPathDistance;

        return path != null ? path.distance : 0f;
    }

    private void DisableOldWaypointMovement()
    {
        OpponentCar oldOpponentCar = GetComponent<OpponentCar>();
        if (oldOpponentCar != null && oldOpponentCar.enabled)
        {
            oldOpponentCar.enabled = false;
        }

        OpponentCarWaypoint oldWaypointFollower = GetComponent<OpponentCarWaypoint>();
        if (oldWaypointFollower != null && oldWaypointFollower.enabled)
        {
            oldWaypointFollower.enabled = false;
        }
    }

    private float GetLookAheadProgress()
    {
        return loopPath
            ? Mathf.Repeat(progress + lookAheadDistance, 1f)
            : Mathf.Clamp01(progress + lookAheadDistance);
    }

    private void OnDrawGizmos()
    {
        if (drawPathGizmos)
            DrawPathGizmos(false);
    }

    private void OnDrawGizmosSelected()
    {
        if (drawPathGizmos)
            DrawPathGizmos(true);
    }

    private void DrawPathGizmos(bool isSelected)
    {
        BuildPath(false);

        Transform[] points = GetPathPointTransforms();
        if (points == null || points.Length < 2)
            return;

        if (followMode == PathFollowMode.Linear && linearPoints != null)
        {
            Gizmos.color = isSelected ? Color.cyan : new Color(0f, 0.8f, 1f, 0.65f);
            for (int i = 0; i < linearPoints.Length - 1; i++)
            {
                Gizmos.DrawLine(linearPoints[i], linearPoints[i + 1]);
                DrawDirectionArrow(linearPoints[i], linearPoints[i + 1]);
            }
        }
        else if (path != null)
        {
            path.drawGizmo(Color.cyan);

            for (int i = 0; i < points.Length - 1; i++)
            {
                DrawDirectionArrow(points[i].position, points[i + 1].position);
            }

            if (loopPath)
            {
                DrawDirectionArrow(points[points.Length - 1].position, points[0].position);
            }
        }

        DrawPointMarkers(points);
    }

    private Transform[] GetPathPointTransforms()
    {
        if (pathPoints != null && pathPoints.Length > 0)
            return pathPoints;

        if (pathRoot == null)
            return null;

        Transform[] points = new Transform[pathRoot.childCount];
        for (int i = 0; i < pathRoot.childCount; i++)
        {
            points[i] = pathRoot.GetChild(i);
        }

        return points;
    }

    private void DrawPointMarkers(Transform[] points)
    {
        for (int i = 0; i < points.Length; i++)
        {
            if (points[i] == null)
                continue;

            if (i == 0)
                Gizmos.color = Color.green;
            else if (i == points.Length - 1)
                Gizmos.color = loopPath ? Color.yellow : Color.red;
            else
                Gizmos.color = Color.white;

            Gizmos.DrawSphere(points[i].position, pointGizmoRadius);

#if UNITY_EDITOR
            if (drawPointLabels)
            {
                Handles.color = Gizmos.color;
                string label = i == 0 ? "START 0" : $"Point {i}";

                if (!loopPath && i == points.Length - 1)
                    label += " END";

                Handles.Label(points[i].position + Vector3.up * (pointGizmoRadius + 0.5f), label);
            }
#endif
        }
    }

    private void DrawDirectionArrow(Vector3 from, Vector3 to)
    {
        if (!drawDirectionArrows)
            return;

        Vector3 direction = to - from;
        if (direction.sqrMagnitude < 0.001f)
            return;

        Vector3 arrowPosition = Vector3.Lerp(from, to, 0.55f);
        Vector3 forward = direction.normalized;
        Vector3 right = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(0f, 150f, 0f) * Vector3.forward;
        Vector3 left = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(0f, -150f, 0f) * Vector3.forward;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(arrowPosition, arrowPosition + right * arrowSize);
        Gizmos.DrawLine(arrowPosition, arrowPosition + left * arrowSize);
    }

#if UNITY_EDITOR
    [ContextMenu("Create Path Root")]
    private void CreatePathRoot()
    {
        if (pathRoot != null)
            return;

        GameObject root = new GameObject($"{name} Path");
        Undo.RegisterCreatedObjectUndo(root, "Create opponent path root");
        root.transform.position = transform.position;
        pathRoot = root.transform;
        EditorUtility.SetDirty(this);
    }

    [ContextMenu("Add Path Point At Car")]
    private void AddPathPointAtCar()
    {
        EnsurePathRoot();
        CreatePathPoint(transform.position);
    }

    [ContextMenu("Add Path Point After Last")]
    private void AddPathPointAfterLast()
    {
        EnsurePathRoot();

        Transform[] points = GetPathPointTransforms();
        Vector3 pointPosition = transform.position;

        if (points != null && points.Length > 0 && points[points.Length - 1] != null)
        {
            Transform lastPoint = points[points.Length - 1];
            Vector3 direction = transform.forward;

            if (points.Length > 1 && points[points.Length - 2] != null)
            {
                direction = (lastPoint.position - points[points.Length - 2].position).normalized;
            }

            pointPosition = lastPoint.position + direction * 10f;
        }

        CreatePathPoint(pointPosition);
    }

    private void EnsurePathRoot()
    {
        if (pathRoot != null)
            return;

        CreatePathRoot();
    }

    private void CreatePathPoint(Vector3 position)
    {
        GameObject point = new GameObject($"Path Point {pathRoot.childCount}");
        Undo.RegisterCreatedObjectUndo(point, "Create opponent path point");
        Undo.SetTransformParent(point.transform, pathRoot, "Parent opponent path point");
        point.transform.position = position;

        path = null;
        linearPoints = null;
        EditorUtility.SetDirty(this);
        Selection.activeGameObject = point;
    }
#endif
}
