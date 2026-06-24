using System.Collections;
using UnityEngine;
using static RaceUIManager;

[RequireComponent(typeof(Rigidbody))]
public class PlayerCarController : MonoBehaviour, IRaceParticipant
{
    [Header("Wheels collider")]
    public WheelCollider frontRightWheelCollider;
    public WheelCollider frontLeftWheelCollider;
    public WheelCollider backRightWheelCollider;
    public WheelCollider backLeftWheelCollider;

    [Header("Wheels transform")]
    public Transform frontRightWheelTransform;
    public Transform frontLeftWheelTransform;
    public Transform backRightWheelTransform;
    public Transform backLeftWheelTransform;

    [Header("Car Engine")]
    public float accelerationForce = 5000f;
    public float breakingForce = 3000f;
    public float maxSpeed = 160f;
    public float presentBreakForce = 0f;
    public float presentAccerelation = 0f;
    public Rigidbody carRigidbody;

    [Header("Car Steering")]
    public float maxSteerAngle = 40f;
    public float highSpeedSteerAngle = 25f;
    public float steerAngleChangeSpeed = 10f;
    public float presentTurnAngle = 0f;
    public float targetSteerAngle = 0f;

    [Header("Anti-Flip & Stability")]
    public float antiRollForce = 6000f;
    public float downforceModifier = 2.5f;
    public float centerOfMassHeight = -0.8f;
    public float traction = 1.5f;
    public float stabilityAssist = 0.9f;

    [Header("Suspension")]
    public float suspensionSpring = 45000f;
    public float suspensionDamper = 5000f;
    public float suspensionTargetPosition = 0.4f;

    [HideInInspector] public float verticalInput = 0f;
    [HideInInspector] public float horizontalInput = 0f;


    private void Start()
    {
        // Register this car with GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterCar(this);
        }

        carRigidbody = GetComponent<Rigidbody>();
        if (!carRigidbody)
            carRigidbody = gameObject.AddComponent<Rigidbody>();

        carRigidbody.centerOfMass = new Vector3(0, centerOfMassHeight, 0);
        carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        carRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        ConfigureWheelColliders();
    }

    private void OnDestroy()
    {
        // Deregister car from GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.DeregisterCar(this);
        }
    }

    private void Update()
    {
        UpdateWheelVisuals();
    }

    private void FixedUpdate()
    {
        bool isSpacePressed = Input.GetKey(KeyCode.Space);

        if (isSpacePressed)
        {
            ApplyBrakeForce(breakingForce);
            presentAccerelation = 0f;
            SoundManager.Instance?.StopAccelerateLoop();
        }
        else
        {
            MoveCar();
        }

        CarSteering();
        AddDownforce();
        ApplyAntiRoll();
        StabilizeVehicle();
    }

    public void MoveCar()
    {
        float inputAcceleration = SimpleInput.GetAxis("Vertical");
        float currentSpeed = carRigidbody.linearVelocity.magnitude * 3.6f;

        if (Mathf.Abs(inputAcceleration) > 0.1f)
        {
            SoundManager.Instance?.StartAccelerateLoop();
        }
        else
        {
            SoundManager.Instance?.StopAccelerateLoop();
        }

        if (currentSpeed < maxSpeed || inputAcceleration < 0)
        {
            float speedFactor = 1.0f - (currentSpeed / maxSpeed);
            float targetAccel = accelerationForce * inputAcceleration * Mathf.Lerp(0.7f, 1.0f, speedFactor);
            presentAccerelation = Mathf.Lerp(presentAccerelation, targetAccel, Time.fixedDeltaTime * 5f);

            frontLeftWheelCollider.motorTorque = presentAccerelation;
            frontRightWheelCollider.motorTorque = presentAccerelation;
            backLeftWheelCollider.motorTorque = presentAccerelation;
            backRightWheelCollider.motorTorque = presentAccerelation;
        }
        else
        {
            presentAccerelation = 0;
            frontLeftWheelCollider.motorTorque = 0;
            frontRightWheelCollider.motorTorque = 0;
            backLeftWheelCollider.motorTorque = 0;
            backRightWheelCollider.motorTorque = 0;
        }

        if (Mathf.Abs(inputAcceleration) < 0.1f)
        {
            ApplyBrakeForce(1500f); // Auto-brake
        }
        else
        {
            ApplyBrakeForce(presentBreakForce);
        }
    }

    void ApplyBrakeForce(float force)
    {
        frontLeftWheelCollider.brakeTorque = force;
        frontRightWheelCollider.brakeTorque = force;
        backLeftWheelCollider.brakeTorque = force;
        backRightWheelCollider.brakeTorque = force;
    }

    public void CarSteering()
    {
        float inputSteering = SimpleInput.GetAxis("Horizontal");
        float currentSpeed = carRigidbody.linearVelocity.magnitude;

        float speedFactor = Mathf.Clamp01(currentSpeed / 50.0f);
        float dynamicSteerAngle = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor);

        targetSteerAngle = inputSteering * dynamicSteerAngle;
        presentTurnAngle = Mathf.Lerp(presentTurnAngle, targetSteerAngle, Time.fixedDeltaTime * steerAngleChangeSpeed);

        frontLeftWheelCollider.steerAngle = presentTurnAngle;
        frontRightWheelCollider.steerAngle = presentTurnAngle;
    }

    public void UpdateWheelVisuals()
    {
        UpdateWheelTransform(frontLeftWheelCollider, frontLeftWheelTransform);
        UpdateWheelTransform(frontRightWheelCollider, frontRightWheelTransform);
        UpdateWheelTransform(backLeftWheelCollider, backLeftWheelTransform);
        UpdateWheelTransform(backRightWheelCollider, backRightWheelTransform);
    }

    void UpdateWheelTransform(WheelCollider collider, Transform transform)
    {
        Vector3 pos;
        Quaternion rot;
        collider.GetWorldPose(out pos, out rot);
        transform.position = pos;
        transform.rotation = rot;
    }

    public void ConfigureWheelColliders()
    {
        WheelCollider[] wheels = { frontLeftWheelCollider, frontRightWheelCollider, backLeftWheelCollider, backRightWheelCollider };

        foreach (WheelCollider wheel in wheels)
        {
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = suspensionSpring;
            spring.damper = suspensionDamper;
            spring.targetPosition = suspensionTargetPosition;
            wheel.suspensionSpring = spring;

            wheel.wheelDampingRate = 0.3f;

            WheelFrictionCurve forwardFriction = wheel.forwardFriction;
            forwardFriction.stiffness = traction * 1.2f;
            wheel.forwardFriction = forwardFriction;

            WheelFrictionCurve sidewaysFriction = wheel.sidewaysFriction;
            sidewaysFriction.stiffness = traction * 1.5f;
            wheel.sidewaysFriction = sidewaysFriction;
        }
    }

    public void AddDownforce()
    {
        float speed = carRigidbody.linearVelocity.magnitude;
        float downforce = speed * speed * downforceModifier;
        carRigidbody.AddForce(-transform.up * downforce);
    }

    public void ApplyAntiRoll()
    {
        ApplyAntiRollBar(frontLeftWheelCollider, frontRightWheelCollider);
        ApplyAntiRollBar(backLeftWheelCollider, backRightWheelCollider);
    }

    void ApplyAntiRollBar(WheelCollider left, WheelCollider right)
    {
        float travelL = 1.0f;
        float travelR = 1.0f;

        bool groundedL = left.GetGroundHit(out WheelHit hitL);
        if (groundedL)
            travelL = (-left.transform.InverseTransformPoint(hitL.point).y - left.radius) / left.suspensionDistance;

        bool groundedR = right.GetGroundHit(out WheelHit hitR);
        if (groundedR)
            travelR = (-right.transform.InverseTransformPoint(hitR.point).y - right.radius) / right.suspensionDistance;

        float antiRollForceAmt = (travelL - travelR) * antiRollForce;

        if (groundedL)
            carRigidbody.AddForceAtPosition(left.transform.up * -antiRollForceAmt, left.transform.position);
        if (groundedR)
            carRigidbody.AddForceAtPosition(right.transform.up * antiRollForceAmt, right.transform.position);
    }

    public void StabilizeVehicle()
    {
        if (stabilityAssist > 0)
        {
            carRigidbody.angularVelocity = Vector3.Lerp(
                carRigidbody.angularVelocity,
                new Vector3(0, carRigidbody.angularVelocity.y, 0),
                stabilityAssist * Time.fixedDeltaTime * 5
            );

            if (!IsGrounded())
            {
                Quaternion targetRotation = Quaternion.Euler(0, carRigidbody.rotation.eulerAngles.y, 0);
                Quaternion nextRotation = Quaternion.Slerp(carRigidbody.rotation, targetRotation, Time.fixedDeltaTime * 2.0f);
                carRigidbody.MoveRotation(nextRotation);
            }
        }
    }

    public void ApplyBreaks()
    {
        StartCoroutine(CarBreaks());
    }

    IEnumerator CarBreaks()
    {
        presentBreakForce = breakingForce;
        ApplyBrakeForce(presentBreakForce);
        yield return new WaitForSeconds(1f);
        presentBreakForce = 0f;
        ApplyBrakeForce(presentBreakForce);
    }

    public bool IsGrounded()
    {
        return frontLeftWheelCollider.isGrounded && frontRightWheelCollider.isGrounded &&
               backLeftWheelCollider.isGrounded && backRightWheelCollider.isGrounded;
    }

    public float GetRaceProgress(WaypointProgressTracker tracker)
    {
        return tracker.GetProgress(this.transform.position);
    }

    public Vector3 GetPositionForRanking()
    {
        return transform.position;
    }
}
