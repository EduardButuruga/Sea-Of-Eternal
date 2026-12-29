using UnityEngine;

public class Menu : MonoBehaviour
{
    public GameObject mainMenuUI;
    public GameObject settingsUI;
    private bool paused;

    void Start()
    {
        Pause();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
            TogglePause();
    }

    private void TogglePause()
    {
        if (settingsUI != null && settingsUI.activeSelf)
        {
            OptionsUIClose();
            return;
        }

        if (paused)
            StartGame();
        else if (Time.timeScale > 0f)
            Pause();
    }

    public void StartGame()
    {
        paused = false;
        mainMenuUI.SetActive(false);
        Time.timeScale = 1f;
    }

    void Pause()
    {
        paused = true;
        mainMenuUI.SetActive(true);
        Time.timeScale = 0f;
    }

    public void OpenOptions()
    {
        Debug.Log("Open Options");
    }

    public void QuitGame()
    {
        Debug.Log("Quit Game");
        Application.Quit();
    }

    public void OptionsUIOpen()
    {
        settingsUI.SetActive(true);
    }
    public void OptionsUIClose()
    {
        settingsUI.SetActive(false);
    }
}
