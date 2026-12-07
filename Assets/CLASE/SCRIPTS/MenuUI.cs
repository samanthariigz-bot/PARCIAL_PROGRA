using UnityEngine;
using Fusion;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Threading;
using System;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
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
    [SerializeField] private GameObject loginPanel;
    [SerializeField] private GameObject createAccountPanel;
    [SerializeField] private TMP_InputField loginEmail;
    [SerializeField] private TMP_InputField loginPassword;
    [SerializeField] private TMP_InputField createEmail;
    [SerializeField] private TMP_InputField createUsername;
    [SerializeField] private TMP_InputField createPassword;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button createAccountButton;
    private bool authenticating;
    public bool connecting;
    public bool lobbyReady;
    [SerializeField] private GameObject errorWindow;
    [SerializeField] private TMP_Text errorMessage;
    [SerializeField] private Button errorAcceptButton;
    private TMP_Text profileText;
    [SerializeField] private Image weaponPreview;
    private Button colorButton;
    [SerializeField] private GameObject customizationPanel;
    [SerializeField] private RawImage colorWheel;
    [SerializeField] private RectTransform wheelCursor;
    [SerializeField] private Slider brightnessSlider;
    [SerializeField] private TMP_Text colorValues;
    [SerializeField] private TMP_Text colorStatus;
    [SerializeField] private Button saveColorButton;
    [SerializeField] private Button backColorButton;
    private float colorHue;
    private float colorSaturation;
    private float colorBrightness;
    private bool savingWeaponColor;
    private bool customizationReady;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private TextMeshProUGUI loadingText;
    [SerializeField] private TextMeshProUGUI loadingErrorText;

    private void Awake()
    {
        PhotonManager manager = FindFirstObjectByType<PhotonManager>();
        buttonAudioSource = gameObject.AddComponent<AudioSource>();
        buttonAudioSource.playOnAwake = false;
        buttonAudioSource.loop = false;
        buttonAudioSource.spatialBlend = 0f;
        foreach (Button button in GetComponentsInChildren<Button>(true))
            registerButtonSound(button);
        if (errorAcceptButton != null) registerButtonSound(errorAcceptButton);
        if (errorWindow != null) errorWindow.SetActive(false);
        createCustomizationPanel();
        if (customizationPanel != null) customizationPanel.SetActive(false);
    }

    public void registerButtonSound(Button button)
    {
        button.onClick.RemoveListener(playButtonSound);
        button.onClick.AddListener(playButtonSound);
    }

    private void playButtonSound()
    {
        if (buttonAudioSource != null && buttonAudioSource.isActiveAndEnabled && buttonClickSound != null)
            buttonAudioSource.PlayOneShot(buttonClickSound);
    }

    private async void Start()
    {
        if (gameNotFoundText != null) gameNotFoundText.SetActive(false);
        loadingErrorText.gameObject.SetActive(false);
        hideLoading();
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        configureFinalMenu();
        if (PhotonManager.returningToMenu && PlayFabClientAPI.IsClientLoggedIn())
        {
            PhotonManager.returningToMenu = false;
            await connectLobbyAsync();
            try
            {
                await GetComponent<PlayfabManager>().preparePlayerDataAfterLogin();
                ShowMainMenu();
            }
            catch (Exception exception)
            {
                showLoginPanel();
                showError("No se pudieron cargar tus datos. " + exception.Message);
            }
            if (!string.IsNullOrEmpty(PhotonManager.returnMessage))
            {
                showError(PhotonManager.returnMessage);
                PhotonManager.returnMessage = null;
            }
        }
        else ShowStart();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private async void beginConnection()
    {
        if (connecting) return;
        await connectLobbyAsync();
        if (this != null) showLoginPanel();
    }

    public async Task connectLobbyAsync()
    {
        if (connecting) return;
        connecting = true;
        lobbyReady = false;
        CloseAll();
        CreateLoadingPanel();
        PhotonManager manager = FindFirstObjectByType<PhotonManager>();
        while (this != null && !lobbyReady)
        {
            try
            {
                using var timeout = new CancellationTokenSource(15000);
                var result = await manager.connectLobby(timeout.Token);
                if (this == null) return;
                if (result.Ok) lobbyReady = true;
                else loadingText.text = "CARGANDO";
            }
            catch (Exception)
            {
                if (this == null) return;
                loadingText.text = "CARGANDO";
            }
            if (!lobbyReady) await Task.Delay(2500);
        }
        if (this == null) return;
        connecting = false;
        hideLoading();
    }

    private void CreateLoadingPanel()
    {
        loadingText.text = "CARGANDO";
        loadingPanel.transform.SetAsLastSibling();
        loadingPanel.SetActive(true);
    }

    public void showLoading()
    {
        loadingErrorText.gameObject.SetActive(false);
        loadingText.text = "CARGANDO";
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
            beginConnection();
        }
#elif ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
        {
            beginConnection();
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
        if (!canEnterGame()) return;
        refreshProfile();
        CloseAll();

        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }
    }

    public void ShowServers()
    {
        if (connecting || !canEnterGame()) return;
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
        if (connecting || !canEnterGame()) return;
        CloseAll();

        if (createGamePanel != null)
        {
            createGamePanel.SetActive(true);
        }
    }

    public void ShowJoinGame()
    {
        if (connecting || !canEnterGame()) return;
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

    public void showLoginPanel()
    {
        if (connecting || authenticating) return;
        CloseAll();
        if (loginPanel != null) loginPanel.SetActive(true);
    }

    public void showCreateAccountPanel()
    {
        if (connecting || authenticating) return;
        CloseAll();
        createAccountPanel.SetActive(true);
    }

    public async void login()
    {
        if (authenticating) return;
        string email = loginEmail.text.Trim();
        string password = loginPassword.text;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
        {
            showError("Completa el correo y la contrasena.");
            return;
        }
        if (string.IsNullOrWhiteSpace(PlayFabSettings.TitleId))
        {
            showError("Falta configurar PlayFab.");
            return;
        }
        authenticating = true;
        loginButton.interactable = false;
        createAccountButton.interactable = false;
        try
        {
            await loginAsync(email, password);
            Debug.Log("Inicio de sesion exitoso.");
            PlayfabManager playerDataManager = GetComponent<PlayfabManager>();
            if (playerDataManager != null)
                await playerDataManager.preparePlayerDataAfterLogin();
            else
                throw new Exception("Falta PlayfabManager en el Canvas.");
            ShowMainMenu();
        }
        catch (Exception exception)
        {
            showError("No se pudo iniciar sesion. Revisa el correo y la contrasena.\n" + exception.Message);
        }
        finally
        {
            if (this != null)
            {
                authenticating = false;
                loginButton.interactable = true;
                createAccountButton.interactable = true;
                loginPassword.text = string.Empty;
            }
        }
    }

    private async Task loginAsync(string email, string password)
    {
        var completion = new TaskCompletionSource<LoginResult>();
        PlayFabClientAPI.LoginWithEmailAddress(new LoginWithEmailAddressRequest
        {
            Email = email,
            Password = password
        }, result => completion.TrySetResult(result),
            error => completion.TrySetException(new Exception(error.ErrorMessage)));
        if (await Task.WhenAny(completion.Task, Task.Delay(15000)) != completion.Task)
            throw new TimeoutException("La conexion tardo demasiado. Intentalo de nuevo.");
        await completion.Task;
    }

    public async void createAccount()
    {
        if (authenticating) return;
        string email = createEmail.text.Trim();
        string username = createUsername.text.Trim();
        string password = createPassword.text;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(username) ||
            string.IsNullOrEmpty(password))
        {
            showError("Completa el correo, el usuario y la contrasena.");
            return;
        }
        if (password.Length < 6 || password.Length > 100)
        {
            showError("La contrasena debe tener entre 6 y 100 caracteres.");
            return;
        }
        if (string.IsNullOrWhiteSpace(PlayFabSettings.TitleId))
        {
            showError("Falta configurar PlayFab.");
            return;
        }
        authenticating = true;
        loginButton.interactable = false;
        createAccountButton.interactable = false;
        try
        {
            await createAccountAsync(email, username, password);
            Debug.Log("Cuenta creada correctamente.");
            await GetComponent<PlayfabManager>().preparePlayerDataAfterLogin();
            ShowMainMenu();
        }
        catch (Exception exception)
        {
            showError("No se pudo crear la cuenta. Revisa el correo, usuario y contrasena.\n" + exception.Message);
        }
        finally
        {
            if (this != null)
            {
                authenticating = false;
                loginButton.interactable = true;
                createAccountButton.interactable = true;
                createPassword.text = string.Empty;
            }
        }
    }

    private async Task createAccountAsync(string email, string username, string password)
    {
        var completion = new TaskCompletionSource<RegisterPlayFabUserResult>();
        PlayFabClientAPI.RegisterPlayFabUser(new RegisterPlayFabUserRequest
        {
            Email = email,
            Username = username,
            Password = password,
            RequireBothUsernameAndEmail = true
        }, result => completion.TrySetResult(result),
            error => completion.TrySetException(new Exception(error.ErrorMessage)));
        if (await Task.WhenAny(completion.Task, Task.Delay(15000)) != completion.Task)
            throw new TimeoutException("La conexion tardo demasiado. Intentalo de nuevo.");
        await completion.Task;
    }

    public bool canEnterGame()
    {
        if (lobbyReady && PlayFabClientAPI.IsClientLoggedIn() && GetComponent<PlayfabManager>().dataReady)
            return true;
        showLoginPanel();
        showError("Primero inicia sesion y carga tus datos para jugar.");
        return false;
    }

    private void configureFinalMenu()
    {
        PhotonManager manager = FindFirstObjectByType<PhotonManager>();
        configureMenuButton("Create", "Iniciar partida", new Vector2(0f, 130f), manager.StartQuickGameAsHost);
        configureMenuButton("Join", "Entrar a partida rapida", new Vector2(0f, -10f), manager.StartQuickGameAsClient);
        configureMenuButton("Servers", "Buscar lobby", new Vector2(0f, -150f), ShowServers);
        Transform openLogin = mainMenuPanel.transform.Find("OpenLoginButton");
        if (openLogin != null) openLogin.gameObject.SetActive(false);
        profileText = createLabel(mainMenuPanel.transform, "Perfil", new Vector2(0f, 360f), new Vector2(1200f, 120f));
        profileText.color = new Color32(90, 56, 42, 255);
        colorButton = createPlainButton(mainMenuPanel.transform, "Personalizar", new Vector2(0f, -330f), changeWeaponColor);
        createPlainButton(mainMenuPanel.transform, "Salir del juego", new Vector2(0f, -440f), quitGame);
        createPlainButton(startPanel.transform, "Iniciar", new Vector2(0f, -320f), beginConnection);
        foreach (TMP_Text prompt in startPanel.GetComponentsInChildren<TMP_Text>(true))
            if (prompt.gameObject.name == "StartPromptText") prompt.text = "Presiona una tecla o el boton Iniciar";
    }

    private void configureMenuButton(string buttonName, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        Transform target = mainMenuPanel.transform.Find(buttonName);
        if (target == null) return;
        Button button = target.GetComponent<Button>();
        place(target.GetComponent<RectTransform>(), position, new Vector2(700f, 100f));
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(action);
        registerButtonSound(button);
        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        text.text = label;
        text.enableAutoSizing = true;
        text.fontSizeMin = 20f;
        text.fontSizeMax = 42f;
    }

    public static void place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.localScale = Vector3.one;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    public TMP_Text createLabel(Transform parent, string label, Vector2 position, Vector2 size)
    {
        TMP_Text text = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>();
        text.transform.SetParent(parent, false);
        place(text.rectTransform, position, size);
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 32f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.richText = false;
        text.raycastTarget = false;
        text.text = label;
        return text;
    }

    public Button createPlainButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject target = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        target.transform.SetParent(parent, false);
        place(target.GetComponent<RectTransform>(), position, new Vector2(440f, 70f));
        Button button = target.GetComponent<Button>();
        button.targetGraphic = target.GetComponent<Image>();
        button.colors = ColorBlock.defaultColorBlock;
        TMP_Text text = createLabel(target.transform, label, Vector2.zero, new Vector2(420f, 60f));
        text.fontSize = 28f;
        text.color = Color.black;
        button.onClick.AddListener(action);
        registerButtonSound(button);
        return button;
    }

    public void refreshProfile()
    {
        PlayfabManager data = GetComponent<PlayfabManager>();
        if (profileText != null)
            profileText.text = data.playerNickname + "\nKills: " + data.kills + " | Muertes: " + data.deaths;
        if (weaponPreview != null && ColorUtility.TryParseHtmlString(data.weaponColor, out Color color))
            weaponPreview.color = color;
    }

    private void changeWeaponColor()
    {
        if (connecting || !canEnterGame()) return;
        if (!customizationReady)
        {
            showError("Revisa las referencias de PersonalizarArma en MenuUI.");
            return;
        }
        ColorUtility.TryParseHtmlString(GetComponent<PlayfabManager>().weaponColor, out Color storedColor);
        Color.RGBToHSV(storedColor, out colorHue, out colorSaturation, out colorBrightness);
        brightnessSlider.SetValueWithoutNotify(colorBrightness);
        refreshColorSelection();
        colorStatus.text = "Este es tu color guardado. Elige otro y pulsa Guardar color.";
        CloseAll();
        customizationPanel.SetActive(true);
        customizationPanel.transform.SetAsLastSibling();
    }

    private void createCustomizationPanel()
    {
        if (customizationPanel == null || colorWheel == null || wheelCursor == null ||
            brightnessSlider == null || weaponPreview == null ||
            colorStatus == null || saveColorButton == null || backColorButton == null)
        {
            Debug.LogError("Faltan referencias de PersonalizarArma en MenuUI.");
            return;
        }
        EventTrigger trigger = colorWheel.GetComponent<EventTrigger>();
        EventTrigger.Entry press = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
        press.callback.AddListener(eventData => selectWheelColor((PointerEventData)eventData));
        trigger.triggers.Add(press);
        EventTrigger.Entry drag = new EventTrigger.Entry { eventID = EventTriggerType.Drag };
        drag.callback.AddListener(eventData => selectWheelColor((PointerEventData)eventData));
        trigger.triggers.Add(drag);
        createColorBrightnessSlider();
        saveColorButton.onClick.RemoveListener(saveWeaponColor);
        saveColorButton.onClick.AddListener(saveWeaponColor);
        backColorButton.onClick.RemoveListener(ShowMainMenu);
        backColorButton.onClick.AddListener(ShowMainMenu);
        customizationReady = true;
    }

    private void createColorBrightnessSlider()
    {
        brightnessSlider.onValueChanged.RemoveListener(changeColorBrightness);
        brightnessSlider.onValueChanged.AddListener(changeColorBrightness);
    }

    private void changeColorBrightness(float value)
    {
        if (savingWeaponColor || !customizationReady) return;
        colorBrightness = value;
        refreshColorSelection();
    }

    private void selectWheelColor(PointerEventData eventData)
    {
        if (savingWeaponColor || !customizationReady) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(colorWheel.rectTransform,
            eventData.position, eventData.pressEventCamera, out Vector2 point)) return;
        float radius = colorWheel.rectTransform.rect.width * 0.5f;
        colorSaturation = Mathf.Clamp01(point.magnitude / radius);
        if (point.sqrMagnitude > 0.001f)
            colorHue = Mathf.Repeat(Mathf.Atan2(point.y, point.x) / (2f * Mathf.PI), 1f);
        refreshColorSelection();
    }

    private void refreshColorSelection()
    {
        Color selectedColor = Color.HSVToRGB(colorHue, colorSaturation, colorBrightness);
        weaponPreview.color = selectedColor;
        colorWheel.color = new Color(colorBrightness, colorBrightness, colorBrightness, 1f);
        wheelCursor.anchoredPosition = new Vector2(Mathf.Cos(colorHue * Mathf.PI * 2f), Mathf.Sin(colorHue * Mathf.PI * 2f)) *
            colorSaturation * colorWheel.rectTransform.rect.width * 0.5f;
        Color32 rgb = selectedColor;
        if (colorValues != null) colorValues.text = "R: " + rgb.r + "   G: " + rgb.g + "   B: " + rgb.b + "\n#" + ColorUtility.ToHtmlStringRGB(selectedColor);
        if (colorStatus != null)
        {
            string selectedHex = "#" + ColorUtility.ToHtmlStringRGB(selectedColor);
            colorStatus.text = string.Equals(selectedHex, GetComponent<PlayfabManager>().weaponColor, StringComparison.OrdinalIgnoreCase)
                ? "Este es tu color guardado."
                : "Color sin guardar. Pulsa Guardar color para conservarlo.";
        }
    }

    private async void saveWeaponColor()
    {
        if (savingWeaponColor || !customizationReady || !canEnterGame()) return;
        PlayfabManager data = GetComponent<PlayfabManager>();
        string previousColor = data.weaponColor;
        data.weaponColor = "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(colorHue, colorSaturation, colorBrightness));
        savingWeaponColor = true;
        saveColorButton.interactable = false;
        backColorButton.interactable = false;
        brightnessSlider.interactable = false;
        colorStatus.text = "CARGANDO";
        try
        {
            await data.saveCombatDataAsync();
            if (this != null) colorStatus.text = "Color guardado. Se usara en tu arma y al volver a iniciar sesion.";
        }
        catch (Exception exception)
        {
            data.weaponColor = previousColor;
            if (this != null)
            {
                colorStatus.text = "No se guardo el color. Puedes volver a intentarlo.";
                showError("No se pudo guardar el color del arma. " + exception.Message);
            }
        }
        finally
        {
            savingWeaponColor = false;
            if (this != null)
            {
                saveColorButton.interactable = true;
                backColorButton.interactable = true;
                brightnessSlider.interactable = true;
            }
        }
    }

    public void showError(string message)
    {
        Debug.LogWarning(message);
        if (errorWindow == null || errorMessage == null)
        {
            Debug.LogError("Faltan las referencias de la ventana de error en MenuUI.");
            return;
        }
        errorMessage.text = System.Text.RegularExpressions.Regex.Replace(message.Normalize(System.Text.NormalizationForm.FormD), @"\p{Mn}", "");
        errorWindow.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private async void quitGame()
    {
        PhotonManager manager = FindFirstObjectByType<PhotonManager>();
        if (manager != null) await manager.exitGameAsync();
    }

    private void OnDestroy()
    {
    }

    private void CloseAll()
    {
        if (customizationPanel != null) customizationPanel.SetActive(false);
        if (loginPanel != null) loginPanel.SetActive(false);
        if (createAccountPanel != null) createAccountPanel.SetActive(false);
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
