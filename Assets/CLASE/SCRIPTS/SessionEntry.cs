using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class SessionEntry : MonoBehaviour
{
    [FormerlySerializedAs("lobbyNameLabel")]
    [SerializeField] private TMP_Text serverName;
    [FormerlySerializedAs("playerCountLabel")]
    [SerializeField] private TMP_Text currentPlayers;
    [SerializeField] private Button joinButton;
    private PhotonManager photonManager;
    private string sessionName;

    public void Initialize(PhotonManager manager)
    {
        photonManager = manager;
        MenuUI menuUi = GetComponentInParent<MenuUI>(true);
        if (menuUi != null) menuUi.registerButtonSound(joinButton);
        joinButton.onClick.RemoveListener(JoinSession);
        joinButton.onClick.AddListener(JoinSession);
    }

    public void SetInfo(ServerDataStruct serverData)
    {
        sessionName = serverData.serverName;
        serverName.text = serverData.serverName;
        currentPlayers.text = serverData.currentPlayers + " / " + serverData.maxPlayers;
        joinButton.interactable = serverData.currentPlayers < serverData.maxPlayers;
    }

    private void JoinSession()
    {
        photonManager.JoinSessionByName(sessionName);
    }
}
