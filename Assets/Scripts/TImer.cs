using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class TImer : MonoBehaviour
{
    [Header("Timer")]
    public float countDownTimer = 5f;

    [Header("Things to stop")]
    public PlayerCarController playerCarController;
    public PlayerCarController playerCarController1;
    public PlayerCarController playerCarController2;
    public OpponentCar opponentCar;
    public OpponentCar opponentCar1;
    public OpponentCar opponentCar2;
    public OpponentCar opponentCar3;
    public OpponentCarSplineFollower[] splineOpponentCars;

    public Text countDownText;
    public bool countdownFinished = false;
    private bool timerStarted = false;

    public GameObject InfoPanel;
    public GameObject MiniMapCanvas;
    public GameObject SpeedMeter;
    public GameObject PauseBtn;
    public GameObject playedTimer;

    [Header("Race UI")]
    public RaceUIManager raceUIManager;

    void Start()
    {
        InfoPanel.SetActive(true);
        MiniMapCanvas.SetActive(false);
        SpeedMeter.SetActive(false);
        PauseBtn.SetActive(false);
        playedTimer.SetActive(false);
        timerStarted = false;
        countDownText.gameObject.SetActive(false);

        playerCarController.accelerationForce = 0f;
        playerCarController1.accelerationForce = 0f;
        playerCarController2.accelerationForce = 0f;

        opponentCar.movingSpeed = 0f;
        opponentCar1.movingSpeed = 0f;
        opponentCar2.movingSpeed = 0f;
        opponentCar3.movingSpeed = 0f;

        SetSplineOpponentMovement(false);
    }

    public void OkbuttonClick()
    {
        InfoPanel.SetActive(false);
        MiniMapCanvas.SetActive(true);
        SpeedMeter.SetActive(true);
        PauseBtn.SetActive(true);
        playedTimer.SetActive(true);
        countDownText.gameObject.SetActive(true);
        timerStarted = true;
        StartCoroutine(TimeCount());
    }

    void Update()
    {
        if (!timerStarted && !countdownFinished)
        {
           
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                OkbuttonClick();
            }
        }

        if (!timerStarted || countdownFinished)
            return;

        if (countDownTimer > 0)
        {
            playerCarController.accelerationForce = 0f;
            playerCarController1.accelerationForce = 0f;
            playerCarController2.accelerationForce = 0f;

            opponentCar.movingSpeed = 0f;
            opponentCar1.movingSpeed = 0f;
            opponentCar2.movingSpeed = 0f;
            opponentCar3.movingSpeed = 0f;

            SetSplineOpponentMovement(false);
        }
    }

    IEnumerator TimeCount()
    {
        while (countDownTimer > 0)
        {
            countDownText.text = countDownTimer.ToString("F0");
            yield return new WaitForSeconds(1f);
            countDownTimer--;
        }

        countDownText.text = "GO";

        // Enable movement
        playerCarController.accelerationForce = 190f;
        playerCarController1.accelerationForce = 190f;
        playerCarController2.accelerationForce = 190f;

        opponentCar.movingSpeed = 14f;
        opponentCar1.movingSpeed = 16f;
        opponentCar2.movingSpeed = 18f;
        opponentCar3.movingSpeed = 17f;
        SetSplineOpponentMovement(true);

        // Start the race timer now
        raceUIManager.StartRace();

        yield return new WaitForSeconds(1f);
        countDownText.gameObject.SetActive(false);

        countdownFinished = true;
    }

    private void SetSplineOpponentMovement(bool canMove)
    {
        if (splineOpponentCars == null || splineOpponentCars.Length == 0)
        {
            splineOpponentCars = FindObjectsOfType<OpponentCarSplineFollower>();
        }

        foreach (OpponentCarSplineFollower splineOpponentCar in splineOpponentCars)
        {
            if (splineOpponentCar != null)
            {
                splineOpponentCar.SetMovementEnabled(canMove);
            }
        }
    }
}
