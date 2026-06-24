using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    //public GameObject loginPanel;
    public GameObject signupPanel;
    public GameObject backButton;
   
    void Start()
    {
        // Disable login panel on start
        //loginPanel.SetActive(false);
        signupPanel.SetActive(false);
    }

    public void OnLoginButtonClick()
    {
        // Enable login panel when the login button is clicked
       // loginPanel.SetActive(true);
    }

    public void OnSignupButtonClick()
    {
        // Enable Sign Up panel when the signup button is clicked
        signupPanel.SetActive(true);
    }

    public void OnBackButtonClick()
    {
        //back button press then moves to 1st scene
        //loginPanel.SetActive(false);
        signupPanel.SetActive(false);
    }

  
}
