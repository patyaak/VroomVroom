using UnityEngine;
using TMPro;
using System.Collections;

public class CheckpointTrigger : MonoBehaviour
{
    private CheckPointManager manager;
    public GameObject checkpointText;  // Assign this in Inspector (Text under the checkpoint)

    private void Start()
    {
        manager = GetComponentInParent<CheckPointManager>();

        if (checkpointText != null)
        {
            checkpointText.gameObject.SetActive(false); // Hide initially
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && manager != null)
        {
            manager.OnCheckpointTriggered(other.gameObject, transform.position);
            ShowCheckpointText();
        }
    }

    private void ShowCheckpointText()
    {
        if (checkpointText != null)
        {
            checkpointText.gameObject.SetActive(true);
            StartCoroutine(HideTextAfterDelay(2f)); 
        }
    }

    private IEnumerator HideTextAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (checkpointText != null)
        {
            checkpointText.gameObject.SetActive(false);
        }
    }
}
