using UnityEngine;

public class Menu : MonoBehaviour
{
    public GameObject mainMenuUI;
    public GameObject settingsUI;
    [SerializeField] private GameObject pauseMenuUI;

    void Start()
    {
        mainMenuUI.SetActive(true);
        pauseMenuUI.SetActive(false);
        settingsUI.SetActive(false);
        Time.timeScale = 0f;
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

        if (pauseMenuUI.activeSelf)
            StartGame();
        else if (!mainMenuUI.activeSelf && Time.timeScale > 0f)
        {
            pauseMenuUI.SetActive(true);
            Time.timeScale = 0f;
        }
    }

    public void StartGame()
    {
        pauseMenuUI.SetActive(false);
        mainMenuUI.SetActive(false);
        Time.timeScale = 1f;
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
