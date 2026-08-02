using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Starting : MonoBehaviour
{
    public GameObject Playbutton;
    public float zoomDuration = 0.5f;

    // public void Start()
    // {
    //     Playbutton.SetActive(false);
    //     StartCoroutine(ShowPlayButtonWithZoom());
    // }

    // public IEnumerator ShowPlayButtonWithZoom()
    // {
    //     yield return new WaitForSeconds(3f);

    //     Playbutton.SetActive(true);
    //     Playbutton.transform.localScale = Vector3.zero;

        
    //     LeanTween.scale(Playbutton, Vector3.one, zoomDuration).setEaseOutBack();
    // }

    public void OnPlay()
    {
        SceneManager.LoadScene("Garage");
    }
}
