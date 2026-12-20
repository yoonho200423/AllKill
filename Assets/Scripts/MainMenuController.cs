using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class MainMenuController : MonoBehaviour
{
    public string stageScenePath = "Assets/Scenes/SampleScene.unity";
    public GameObject mainPanel, controlsPanel;
    public Button startButton, controlsButton, quitButton, backButton;
    public TMP_Text statusLabel;
    public bool IsLoading { get; private set; }

    void Awake()
    {
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        mainPanel.SetActive(true);
        controlsPanel.SetActive(false);
        statusLabel.text = "";
    }
    void OnEnable()
    {
        startButton.onClick.AddListener(StartGame);
        controlsButton.onClick.AddListener(ShowControls);
        quitButton.onClick.AddListener(QuitGame);
        backButton.onClick.AddListener(HideControls);
    }
    void OnDisable()
    {
        startButton.onClick.RemoveListener(StartGame);
        controlsButton.onClick.RemoveListener(ShowControls);
        quitButton.onClick.RemoveListener(QuitGame);
        backButton.onClick.RemoveListener(HideControls);
    }
    void Update()
    {
        if (!IsLoading && controlsPanel.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            HideControls();
    }
    public void ShowControls()
    {
        if (IsLoading) return;
        mainPanel.SetActive(false);
        controlsPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(backButton.gameObject);
    }
    public void HideControls()
    {
        if (IsLoading) return;
        controlsPanel.SetActive(false);
        mainPanel.SetActive(true);
        EventSystem.current?.SetSelectedGameObject(controlsButton.gameObject);
    }
    public void StartGame()
    {
        if (IsLoading || controlsPanel.activeSelf) return;
        IsLoading = true;
        SetButtons(false);
        statusLabel.text = "불러오는 중...";
        Time.timeScale = 1;
        var index = SceneUtility.GetBuildIndexByScenePath(stageScenePath);
        if (index < 0 || !Application.CanStreamedLevelBeLoaded(index))
        {
            LoadFailed();
            return;
        }
        try
        {
            // A fresh single scene restores the existing authored health, magazine and enemies.
            if (SceneManager.LoadSceneAsync(index, LoadSceneMode.Single) == null) LoadFailed();
        }
        catch (Exception)
        {
            LoadFailed();
        }
    }
    void LoadFailed()
    {
        IsLoading = false;
        SetButtons(true);
        statusLabel.text = "스테이지를 불러올 수 없습니다. 다시 시도해 주세요.";
        EventSystem.current?.SetSelectedGameObject(startButton.gameObject);
    }
    void SetButtons(bool value)
    {
        startButton.interactable = controlsButton.interactable = quitButton.interactable = value;
    }
    public void QuitGame()
    {
        if (IsLoading) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
