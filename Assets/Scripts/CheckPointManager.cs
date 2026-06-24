using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class CheckPointManager : MonoBehaviour
{
    public GameObject checkpointInfo;  // Assign in Inspector
    private GameObject currentPlayerCar;
    private Vector3 lastCheckpointPosition;
    private bool hasCheckpoint = false;
    private Coroutine displayCoroutine;

    private void Start()
    {
        if (checkpointInfo != null)
        {
            checkpointInfo.SetActive(false);
        }
    }

    private void Update()
    {
        // Check for R key press
        if (Input.GetKeyDown(KeyCode.R))
        {
            RespawnPlayer();
        }
    }

    public void OnCheckpointTriggered(GameObject car, Vector3 checkpointPos)
    {
        currentPlayerCar = car;
        lastCheckpointPosition = checkpointPos;
        hasCheckpoint = true;

        if (checkpointInfo != null)
        {
            // If a coroutine is already running, stop it to restart the timer
            if (displayCoroutine != null)
            {
                StopCoroutine(displayCoroutine);
            }

            checkpointInfo.SetActive(true);
            displayCoroutine = StartCoroutine(HideCheckpointInfoAfterDelay(2f));
        }
    }

    private IEnumerator HideCheckpointInfoAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        checkpointInfo.SetActive(false);
    }

    public void RespawnPlayer()
    {
        if (hasCheckpoint && currentPlayerCar != null)
        {
            float heightOffset = 5f;
            Vector3 spawnPosition = lastCheckpointPosition + new Vector3(0, heightOffset, 0);

            Rigidbody rb = currentPlayerCar.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = spawnPosition;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.WakeUp();
            }
            else
            {
                currentPlayerCar.transform.position = spawnPosition;
            }

            Debug.Log("Respawned: " + currentPlayerCar.name + " at " + spawnPosition);
        }
    }
}
