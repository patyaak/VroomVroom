using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class OpponentCar : MonoBehaviour
{
    [Header("Car Engine")]
    public float movingSpeed;
    public float turningSpeed = 50f;
    public float breakSpeed = 12f;
    public float acceleration = 8f;
    public float destinationReachDistance = 2f;

    [Header("Destination Var")]
    public Vector3 destination;
    public bool destinationReached;

    private Rigidbody carRigidbody;
    private float currentSpeed;

    private void Awake()
    {
        carRigidbody = GetComponent<Rigidbody>();

        if (carRigidbody != null)
        {
            carRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        }
    }

    private void FixedUpdate()
    {
        Drive();
    }

    public void Drive()
    {
        if (transform.position != destination)
        {
            Vector3 destinationDirection = destination - transform.position;
            destinationDirection.y = 0;
            float destinationDistance = destinationDirection.magnitude;

            if (destinationDistance > destinationReachDistance)
            {
                destinationReached = false;
                Quaternion targetRotation = Quaternion.LookRotation(destinationDirection);
                Quaternion nextRotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turningSpeed * Time.fixedDeltaTime);

                float slowDownDistance = Mathf.Max(breakSpeed, destinationReachDistance);
                float speedMultiplier = Mathf.Clamp01(destinationDistance / slowDownDistance);
                float targetSpeed = movingSpeed * speedMultiplier;
                currentSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, acceleration * Time.fixedDeltaTime);

                Vector3 nextPosition = transform.position + nextRotation * Vector3.forward * currentSpeed * Time.fixedDeltaTime;

                if (carRigidbody != null && !carRigidbody.isKinematic)
                {
                    carRigidbody.MoveRotation(nextRotation);
                    carRigidbody.MovePosition(nextPosition);
                }
                else
                {
                    transform.SetPositionAndRotation(nextPosition, nextRotation);
                }
            }
            else
            {
                currentSpeed = 0f;
                destinationReached = true;
            }
        }

    }

    public void LocateDestination(Vector3 destination)
    {
        this.destination = destination;
        destinationReached = false;
    }
}

