using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class FInish : MonoBehaviour
{
    [Header("Finish UI Var")]
    public GameObject finishUI;
    public GameObject playerUI;
    public GameObject playerCar;

    [Header("HUD UI To Turn Off On Finish")]
    public GameObject speedMeter;
    public GameObject miniMap;
    public GameObject pauseBtn;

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

        if (other.gameObject.CompareTag("Player"))
        {
            if (playerCar == null)
            {
                playerCar = other.gameObject;
            }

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
        else if (other.gameObject.CompareTag("OpponentCar"))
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
        if (status == null || rankText == null) return;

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

        FindUIElementsIfNeeded();

        // 1. Show Finish UI
        if (finishUI != null) finishUI.SetActive(true);

        // 2. Turn OFF HUD elements (Speedometer, MiniMap, Pause Button, Player UI)
        if (playerUI != null) playerUI.SetActive(false);
        if (speedMeter != null) speedMeter.SetActive(false);
        if (miniMap != null) miniMap.SetActive(false);
        if (pauseBtn != null) pauseBtn.SetActive(false);

        // Hide wrong direction UI if active
        GameObject wrongDir = GameObject.Find("Wrong Direction");
        if (wrongDir == null) wrongDir = GameObject.Find("WrongDirection");
        if (wrongDir != null) wrongDir.SetActive(false);

        // 3. Fix "No cameras rendering": Keep Camera rendering scene background
        if (playerCar != null)
        {
            // Disable player control script & apply brakes so car stops cleanly
            PlayerCarController controller = playerCar.GetComponent<PlayerCarController>();
            if (controller != null)
            {
                controller.ApplyBreaks();
                controller.enabled = false;
            }

            // Ensure Main Camera is detached if child of car, so it doesn't get disabled
            Camera mainCam = Camera.main;
            if (mainCam == null) mainCam = FindObjectOfType<Camera>();

            if (mainCam != null && mainCam.transform.IsChildOf(playerCar.transform))
            {
                mainCam.transform.SetParent(null);
            }
        }

        yield return new WaitForSeconds(5f);
        Time.timeScale = 0f;
    }

    private void FindUIElementsIfNeeded()
    {
        if (speedMeter == null)
        {
            speedMeter = GameObject.Find("SpeedMeter");
            if (speedMeter == null) speedMeter = GameObject.Find("Speedometer");
            if (speedMeter == null) speedMeter = GameObject.Find("SpeedometerCanvas");
        }

        if (miniMap == null)
        {
            miniMap = GameObject.Find("MiniMapCanvas");
            if (miniMap == null) miniMap = GameObject.Find("MiniMap");
        }

        if (pauseBtn == null)
        {
            pauseBtn = GameObject.Find("PauseBtn");
            if (pauseBtn == null) pauseBtn = GameObject.Find("PauseButton");
        }
    }

    public void ConfirmationPanelClicked()
    {
        if (ConfirmationPanel != null) ConfirmationPanel.SetActive(true);
    }

    public void NoBtnClicked()
    {
        if (ConfirmationPanel != null) ConfirmationPanel.SetActive(false);
    }
}