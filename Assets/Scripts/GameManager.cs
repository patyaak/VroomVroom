using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private List<PlayerCarController> playerCarControllers = new List<PlayerCarController>();

    [Header("Speedometer Settings")]
    public GameObject needle;
    public float startPosition = 220f;
    public float endPosition = -41f;

    [Header("Needle Movement")]
    [Range(0.1f, 10f)]
    public float needleSmoothness = 5f;
    public float maxSpeed = 120f;

    private float currentNeedleAngle;
    private float targetNeedleAngle;
    private float desiredPositionRange;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        desiredPositionRange = startPosition - endPosition;
        currentNeedleAngle = startPosition;

        if (needle != null)
        {
            needle.transform.eulerAngles = new Vector3(0, 0, startPosition);
        }
    }

    private void Update()
    {
        if (needle != null)
        {
            currentNeedleAngle = Mathf.Lerp(currentNeedleAngle, targetNeedleAngle, Time.deltaTime * needleSmoothness);
            needle.transform.eulerAngles = new Vector3(0, 0, currentNeedleAngle);
        }
    }

    private void FixedUpdate()
    {
        if (playerCarControllers.Count > 0)
        {
            float vehicleSpeed = GetVehicleSpeed();
            UpdateSpeedometer(vehicleSpeed);
        }
    }

    public void RegisterCar(PlayerCarController carController)
    {
        if (!playerCarControllers.Contains(carController))
        {
            playerCarControllers.Add(carController);
        }
    }

    public void DeregisterCar(PlayerCarController carController)
    {
        playerCarControllers.Remove(carController);
    }

    private float GetVehicleSpeed()
    {
        if (playerCarControllers.Count > 0)
        {
            PlayerCarController controller = playerCarControllers[0];
            Rigidbody rb = controller.GetComponent<Rigidbody>();

            if (rb != null)
                return rb.linearVelocity.magnitude * 3.6f;
            else
                return Mathf.Abs(controller.presentAccerelation) / 30f;
        }

        return 0f;
    }

    public void UpdateSpeedometer(float vehicleSpeed)
    {
        float clampedSpeed = Mathf.Clamp(vehicleSpeed, 0, maxSpeed);
        float speedPercentage = clampedSpeed / maxSpeed;
        targetNeedleAngle = startPosition - (speedPercentage * desiredPositionRange);
    }

    public void ResetSpeedometer()
    {
        targetNeedleAngle = startPosition;
    }

    public List<PlayerCarController> GetAllCars()
    {
        return playerCarControllers;
    }
}
