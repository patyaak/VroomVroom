using System.Collections;
using System.Collections.Generic;
using TMPro;

//using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FInish : MonoBehaviour
{
    [Header("Finish UI Var")]
    public GameObject finishUI;
    public GameObject playerUI;
    public GameObject playerCar;
  
    [Header("Win/Lose Status")]
    public TextMeshProUGUI status;
    public TextMeshProUGUI rankText;  // Text to display player's finishing position

    private int finishPosition = 1;  // Track what position cars finish in
    private int playerPosition = 0;  // Track player's finishing position
    private bool playerFinished = false;  // Has the player crossed the finish line
    public GameObject ConfirmationPanel;

    // List to keep track of all cars that have finished
    private List<GameObject> finishedCars = new List<GameObject>();

    private void Start()
    {
        StartCoroutine(WaitForTheFinishUI());
    }

    private void OnTriggerEnter(Collider other)
    {
        // If the collider is already disabled, don't process this collision
        if (!gameObject.GetComponent<Collider>().enabled)
            return;

        if (other.gameObject.tag == "Player")
        {
            playerPosition = finishPosition;
            finishPosition++;
            finishedCars.Add(other.gameObject);
            playerFinished = true;

            // Show finish UI only if player crosses the line
            StartCoroutine(FinishZoneTimer());
            gameObject.GetComponent<Collider>().enabled = false;

            // Set status text based on player position
            SetPlayerRankText();
        }
        else if (other.gameObject.tag == "OpponentCar")
        {
            // Add opponent car to finished list and increment position
            finishedCars.Add(other.gameObject);
            finishPosition++;

            // If player already finished, update their position text
            if (playerFinished)
            {
                SetPlayerRankText();
            }
        }
    }

    private void SetPlayerRankText()
    {
        // Set appropriate text based on player position
        switch (playerPosition)
        {
            case 1:
                status.text = "You Win!";
                rankText.text = "1st Place";
                break;
            case 2:
                status.text = "Not Bad!";
                rankText.text = "2nd Place";
                break;
            case 3:
                status.text = "Good Try!";
                rankText.text = "3rd Place";
                break;
            case 4:
                status.text = "Better Luck Next Time!";
                rankText.text = "4th Place";
                break;
            case 5:
                status.text = "You Lose";
                rankText.text = "5th Place";
                break;
            default:
                status.text = "Race Complete";
                rankText.text = playerPosition + "th Place";
                break;
        }
    }

    IEnumerator WaitForTheFinishUI()
    {
        gameObject.GetComponent<Collider>().enabled = false;
        yield return new WaitForSeconds(25f);
        gameObject.GetComponent<Collider>().enabled = true;
    }

    IEnumerator FinishZoneTimer()
    {
        yield return new WaitForSeconds(3f);
        finishUI.SetActive(true);
        playerUI.SetActive(false);
        playerCar.SetActive(false);
        yield return new WaitForSeconds(5f);
        Time.timeScale = 0f;
    }


    public void ConfirmationPanelClicked()
    {
        ConfirmationPanel.SetActive(true);
    }

    public void NoBtnClicked()
    {
        ConfirmationPanel.SetActive(false);
   
    }
}