using UnityEngine;
using Fusion;
using TMPro;
using UnityEngine.UI;
using System.Threading;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MenuUI : MonoBehaviour
{
    public GameObject startPanel;
    public GameObject mainMenuPanel;
    public GameObject serversPanel;
    public GameObject createGamePanel;
    public GameObject joinGamePanel;
    public GameObject noServersText;
    public GameObject gameNotFoundText;

    [SerializeField] private AudioClip buttonClickSound;
    private AudioSource buttonAudioSource;
    private bool connecting;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private TextMeshProUGUI loadingErrorText;

    private void Awake()
    {
        PhotonManager manager = FindFirstObjectByType<PhotonManager>();
        buttonAudioSource = manager.gameObject.AddComponent<AudioSource>();
        buttonAudioSource.playOnAwake = false;
        buttonAudioSource.loop = false;
        buttonAudioSource.spatialBlend = 0f;
        foreach (Button button in GetComponentsInChildren<Button>(true))
            registerButtonSound(button);
    }

    public void registerButtonSound(Button button)
    {
        button.onClick.RemoveListener(playButtonSound);
        button.onClick.AddListener(playButtonSound);
    }

    private void playButtonSound()
    {
        if (buttonAudioSource != null && buttonClickSound != null)
            buttonAudioSource.PlayOneShot(buttonClickSound);
    }

    private async void Start()
    {
        if (gameNotFoundText != null)
        {
            gameNotFoundText.SetActive(false);
        }

        loadingErrorText.gameObject.SetActive(false);
        connecting = true;
        CloseAll();
        CreateLoadingPanel();

        try
        {
            var manager = FindFirstObjectByType<PhotonManager>();
            var runner = manager != null ? manager.GetComponent<NetworkRunner>() : null;
            if (runner == null)
                throw new System.InvalidOperationException("No se encontro el NetworkRunner.");

            using var timeout = new CancellationTokenSource(15000);
            var result = await runner.JoinSessionLobby(
                SessionLobby.Custom, "Looby de pruebas para clase",
                cancellationToken: timeout.Token);
            if (this == null) return;
            if (!result.Ok)
                throw new System.InvalidOperationException(result.ShutdownReason.ToString());

        }
        catch (System.Exception exception)
        {
            if (this == null) return;
            Debug.LogException(exception, this);
            loadingErrorText.text = "No se pudo conectar al servidor.\nPuedes navegar el menu; para reconectar, reinicia Play.";
            loadingErrorText.gameObject.SetActive(true);
        }
        finally
        {
            if (this != null)
            {
                connecting = false;
                if (loadingPanel != null) loadingPanel.SetActive(false);
                ShowMainMenu();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }
    }

    private void CreateLoadingPanel()
    {
        loadingText.text = "Cargando...\nConectando al servidor";
        loadingPanel.transform.SetAsLastSibling();
        loadingPanel.SetActive(true);
    }

    public void showLoading()
    {
        loadingErrorText.gameObject.SetActive(false);
        loadingText.text = "Cargando...\nConectando a la sala";
        loadingPanel.transform.SetAsLastSibling();
        loadingPanel.SetActive(true);
    }

    public void hideLoading()
    {
        if (loadingPanel != null) loadingPanel.SetActive(false);
    }

    private void Update()
    {
        if (startPanel == null || !startPanel.activeInHierarchy)
        {
            return;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.anyKeyDown)
        {
            ShowMainMenu();
        }
#elif ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            ShowMainMenu();
        }
#endif
    }

    public void ShowStart()
    {
        if (connecting) return;
        CloseAll();

        if (startPanel != null)
        {
            startPanel.SetActive(true);
        }
    }

    public void ShowMainMenu()
    {
        if (connecting) return;
        CloseAll();

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }
    }

    public void ShowServers()
    {
        if (connecting) return;
        CloseAll();

        if (serversPanel != null)
        {
            serversPanel.SetActive(true);
        }

        if (noServersText != null)
        {
            var manager = FindFirstObjectByType<PhotonManager>();
            noServersText.SetActive(manager == null || manager.sessionList.Count == 0);
        }
    }

    public void ShowCreateGame()
    {
        if (connecting) return;
        CloseAll();

        if (createGamePanel != null)
        {
            createGamePanel.SetActive(true);
        }
    }

    public void ShowJoinGame()
    {
        if (connecting) return;
        CloseAll();

        if (gameNotFoundText != null)
        {
            gameNotFoundText.SetActive(false);
        }

        if (joinGamePanel != null)
        {
            joinGamePanel.SetActive(true);
        }
    }

    public void ShowGameNotFound()
    {
        if (gameNotFoundText != null)
        {
            gameNotFoundText.SetActive(true);
        }
    }

    private void CloseAll()
    {
        if (startPanel != null)
        {
            startPanel.SetActive(false);
        }

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        if (serversPanel != null)
        {
            serversPanel.SetActive(false);
        }

        if (createGamePanel != null)
        {
            createGamePanel.SetActive(false);
        }

        if (joinGamePanel != null)
        {
            joinGamePanel.SetActive(false);
        }
    }
}
