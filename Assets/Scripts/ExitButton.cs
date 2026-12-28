using UnityEngine;
using UnityEngine.UI;

public class ExitButton : MonoBehaviour
{
    public Button exitButton;
    void Start()
    {
        // A web page can't be closed by the game, so the button would do nothing.
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            exitButton.gameObject.SetActive(false);
            return;
        }

        Button btn = exitButton.GetComponent<Button>();
		btn.onClick.AddListener(ExitGame);
    }
    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("Exiting...");
    }
}
