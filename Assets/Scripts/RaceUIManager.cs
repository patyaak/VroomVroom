using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;

public class RaceUIManager : MonoBehaviour
{
    public TextMeshProUGUI positionText; // Will display "X/Y" (e.g., "1/5")
    public TextMeshProUGUI timerText;

    public PlayerCarController playerCar;
    private float raceTimer = 0f;
    private bool isRaceOngoing = false;

    private List<IRaceParticipant> allParticipants;
    public WaypointProgressTracker waypointTracker;

    // For smooth position updates
    private float positionUpdateInterval = 0.1f; // Updates 10 times per second
    private float lastPositionUpdateTime = 0f;
    private string lastPositionText = "";

    public interface IRaceParticipant
    {
        float GetRaceProgress(WaypointProgressTracker tracker);
        Transform transform { get; }
        Vector3 GetPositionForRanking();
    }

    void Start()
    {
        isRaceOngoing = false;
        InitializeParticipants();
    }

    void InitializeParticipants()
    {
        allParticipants = new List<IRaceParticipant>();

        // Add player car
        if (playerCar != null)
        {
            allParticipants.Add(playerCar);
        }

        // Add all other participants in the scene
        var participantObjects = FindObjectsOfType<MonoBehaviour>().OfType<IRaceParticipant>();
        allParticipants.AddRange(participantObjects.Where(p => p != playerCar));

        // Remove any duplicates
        allParticipants = allParticipants.Distinct().ToList();
    }

    void Update()
    {
        if (playerCar == null || waypointTracker == null || allParticipants == null)
            return;

        if (isRaceOngoing)
        {
            raceTimer += Time.deltaTime;
            UpdateTimerUI();

            // Update positions at fixed intervals for better performance
            if (Time.time - lastPositionUpdateTime >= positionUpdateInterval)
            {
                UpdatePositions();
                lastPositionUpdateTime = Time.time;
            }
        }
    }

    void UpdatePositions()
    {
        if (allParticipants.Count == 0) return;

        // Get current progress for all participants
        var sortedParticipants = allParticipants
            .Select(p => new {
                Participant = p,
                Progress = p.GetRaceProgress(waypointTracker),
                Position = p.GetPositionForRanking()
            })
            .OrderByDescending(x => x.Progress)
            .ThenBy(x => Vector3.Distance(x.Position, GetPositionAlongPath(x.Progress)))
            .ToList();

        // Find player's position
        int playerPosition = sortedParticipants.FindIndex(x => x.Participant.transform == playerCar.transform) + 1;
        int totalParticipants = allParticipants.Count;

        // Format position as "X/Y" (e.g., "1/5")
        string newPositionText = $"{playerPosition}/{totalParticipants}";

        // Only update UI if position changed
        if (newPositionText != lastPositionText)
        {
            positionText.text = newPositionText;
            lastPositionText = newPositionText;
        }
    }

    Vector3 GetPositionAlongPath(float progress)
    {
        if (waypointTracker == null) return Vector3.zero;
        return waypointTracker.GetPositionAtProgress(progress);
    }

    void UpdateTimerUI()
    {
        int minutes = Mathf.FloorToInt(raceTimer / 60f);
        float seconds = raceTimer % 60f;
        timerText.text = $"{minutes:00}:{seconds:00.00}";
    }

    public void StopRace() => isRaceOngoing = false;

    public void ResetRace()
    {
        raceTimer = 0f;
        isRaceOngoing = false;
        UpdateTimerUI();
        positionText.text = "-/-"; // Default position display when race isn't running
        lastPositionText = "";
    }

    public void StartRace()
    {
        isRaceOngoing = true;
        InitializeParticipants(); // Refresh participant list in case cars were added/removed
    }
}