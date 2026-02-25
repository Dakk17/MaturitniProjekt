using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;
using InputIA;


public class GameMenuManager : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject pausePanel;
    public GameObject startPanel;

    [Header("Config Inputs")]
    public TMP_InputField widthInput;
    public TMP_InputField heightInput;
    public TMP_InputField depthInput;
    public TMP_InputField seedInput;
    public TMP_InputField islandSeedInput;
    public Slider perlinXSlider;
    public Slider perlinZSlider;
    public Toggle universalPlatformToggle;
    public TMP_Dropdown gridTypeDropdown;
    public TMP_Dropdown heightMapTypeDropdown;
    public Slider treeDensitySlider;
    public TMP_InputField minTreeHeightInput;
    public TMP_InputField maxTreeHeightInput;

    [Header("References")]
    public CameraMovement cameraScript;
    public VoxelTiles voxelTilesScript;

    [Header("Settings Inputs")]
    public Slider sensitivitySlider;

    private MovementIA _input;
    private bool _isPaused = false;
    private bool _gameStarted = false;
    
    void Awake()
    {
        _input = new MovementIA();

        _input.movement.Pause.performed += ctx => OnPausePressed();

    }

    void OnEnable() => _input.Enable();
    void OnDisable() => _input.Disable();

    void Start()
    {
        ShowMainMenu();

        _gameStarted = false;
        
        if (voxelTilesScript != null)
        {
            widthInput.text = voxelTilesScript._width.ToString();
            heightInput.text = voxelTilesScript._height.ToString();
            depthInput.text = voxelTilesScript._depth.ToString();
            seedInput.text = voxelTilesScript._perlinSeed.ToString();
            islandSeedInput.text = voxelTilesScript._islandSeed.ToString();
            minTreeHeightInput.text = voxelTilesScript._minTreeHeight.ToString();
            maxTreeHeightInput.text = voxelTilesScript._maxTreeHeight.ToString();
        }
        else
        {
            widthInput.text = "100";
            heightInput.text = "30";
            depthInput.text = "100";
            seedInput.text = "3852485";
            islandSeedInput.text = "6456825";
            minTreeHeightInput.text = "6";
            maxTreeHeightInput.text = "9";
        }

        DisableCamera();
    }

    public void OnPausePressed()
    {
        if (!_gameStarted)
        {
            if (settingsPanel.activeSelf || startPanel.activeSelf)
            {
                ShowMainMenu();
            }
            return;
        }

        _isPaused = !_isPaused;

        if (_isPaused)
        {
            PauseGame();
        }
        else
        {
            UnpauseGame();
        }
    }

    public void ShowMainMenu()
    {
        _gameStarted = false;
        mainMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
        startPanel.SetActive(false);
        pausePanel.SetActive(false);
    }
    public void BackFromMenus()
    {
        settingsPanel.SetActive(false);
        startPanel.SetActive(false);
        if (_gameStarted) pausePanel.SetActive(true);
    }
    public void ShowSettings()
    {
        settingsPanel.SetActive(true);
        startPanel.SetActive(false);
        pausePanel.SetActive(false);
    }
    public void ShowStartMenu()
    {
        settingsPanel.SetActive(false);
        startPanel.SetActive(true);
    }
    public void PauseGame()
    {
        DisableCamera();
        pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }
    public void UnpauseGame()
    {
        EnableCamera();
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        startPanel.SetActive(false);
        Time.timeScale = 1f;
    }

    public void ResumeGame()
    {
        mainMenuPanel.SetActive(false);
    }

    public void CloseAllMenus()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(false);
        startPanel.SetActive(false);
    }

    public void ExitGame()
    {
        Application.Quit();
        Debug.Log("Game Closed");
    }

    public void OnSensitivityChanged(float value)
    {
        if (cameraScript != null)
        {
            cameraScript.MouseSensitivity = value;
        }
    }

    public void OnTreeDensityChanged(float value)
    {
        if (voxelTilesScript != null)
        {
            voxelTilesScript._treeDensity = value;
        }
    }
    public void OnPerlinXChanged(float value)
    {
        if (voxelTilesScript != null)
        {
            voxelTilesScript._perlinX= value;
        }
    }
    public void OnPerlinZChanged(float value)
    {
        if (voxelTilesScript != null)
        {
            voxelTilesScript._perlinZ= value;
        }
    }

    public void StartGame()
    {
        if (voxelTilesScript != null)
        {
            int width = int.Parse(widthInput.text);
            int height = int.Parse(heightInput.text);
            int depth = int.Parse(depthInput.text);
            int perlinSeed = int.Parse(seedInput.text);
            int islandSeed = int.Parse(islandSeedInput.text);
            bool universalPlatform = universalPlatformToggle.isOn;
            VoxelTiles.GridType gridType = (VoxelTiles.GridType)gridTypeDropdown.value;
            VoxelTiles.HeightMapType heightMapType = (VoxelTiles.HeightMapType)heightMapTypeDropdown.value;

            voxelTilesScript._width = width;
            voxelTilesScript._height = height;
            voxelTilesScript._depth = depth;
            voxelTilesScript._perlinSeed = perlinSeed;
            voxelTilesScript._islandSeed = islandSeed;
            voxelTilesScript._generateUniversalPlatform = universalPlatform;
            voxelTilesScript._gridType = gridType;
            voxelTilesScript._heightMapType = heightMapType;

            voxelTilesScript.GenerateWorld();
            
            CloseAllMenus();
            EnableCamera();
            _gameStarted = true;
            _isPaused = false;
            Time.timeScale = 1f;
        }
    }
    public void DisableCamera()
    {
        if (cameraScript != null)
        {
            cameraScript.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void EnableCamera()
    {
        if (cameraScript != null)
        {
            cameraScript.enabled = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
