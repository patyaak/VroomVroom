using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    [Header("All Menus")]
    public GameObject pauseMenuUI;
    public GameObject playerUI;
    public GameObject MiniMap;
    public GameObject TimerText;
    public GameObject ConfirmationPanel;
    public static bool GameIsStopped = false;
    public TImer timerScript;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (!pauseMenuUI.activeSelf)
            {
                Pause();
            }
            else
            {
                CrossBtnClick();
            }
        }
    }


    public void CrossBtnClick()
    {
        pauseMenuUI.SetActive(false);
        playerUI.SetActive(true);
        MiniMap.SetActive(true);
        Time.timeScale = 1f;

        if (!timerScript.countdownFinished)
        {
            TimerText.SetActive(true);
        }
        else
        {
            TimerText.SetActive(false);
        }
        GameIsStopped = false;
        SoundManager.Instance?.ResumeAccelerateLoop();
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        playerUI.SetActive(false);
        MiniMap.SetActive(false);
        Time.timeScale = 0f;
        TimerText.SetActive(false);
        GameIsStopped = true;
        SoundManager.Instance?.PauseAccelerateLoop();
    }
    public void Restart()
    {
        SceneManager.LoadScene("GameScene");
        Time.timeScale = 1f;
      
    }

    public void LoadMenu()
    {
        SceneManager.LoadScene("IntroScene");
        Time.timeScale = 1f;
    }

    public void QuitBtnClick()
    {
        ConfirmationPanel.SetActive(true);
    }
    public void YesBtnClicked()
    {
        Debug.Log("Quit game");
        Application.Quit();
    }

    public void NoBtnClicked()
    {
        ConfirmationPanel.SetActive(false);
        pauseMenuUI.SetActive(true);
    }


}