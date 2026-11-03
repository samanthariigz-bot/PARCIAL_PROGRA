using System.Collections.Generic;
using UnityEngine;

public class SessionManager : MonoBehaviour
{
    [SerializeField] private PhotonManager photonManager;
    [SerializeField] private GameObject noSessionsFoundMsg;
    [SerializeField] private GameObject sessionPrefab;
    [SerializeField] private Transform viewportContent;

    private readonly Dictionary<string, GameObject> sessions = new Dictionary<string, GameObject>();

    private void OnEnable()
    {
        photonManager.onSessionListUpdated.AddListener(OnSessionListUpdated);
        OnSessionListUpdated();
    }

    private void OnDisable()
    {
        if (photonManager != null)
            photonManager.onSessionListUpdated.RemoveListener(OnSessionListUpdated);
    }

    public void OnSessionListUpdated()
    {
        List<string> removedSessions = new List<string>();
        foreach (var session in sessions)
        {
            bool exists = false;
            for (int i = 0; i < photonManager.sessionList.Count; i++)
            {
                if (photonManager.sessionList[i].Name == session.Key)
                {
                    exists = true;
                    break;
                }
            }
            if (!exists) removedSessions.Add(session.Key);
        }

        foreach (string sessionName in removedSessions)
        {
            sessions[sessionName].SetActive(false);
            Destroy(sessions[sessionName]);
            sessions.Remove(sessionName);
        }

        noSessionsFoundMsg.SetActive(photonManager.sessionList.Count == 0);

        for (int i = 0; i < photonManager.sessionList.Count; i++)
        {
            string sessionName = photonManager.sessionList[i].Name;
            if (!sessions.TryGetValue(sessionName, out GameObject session))
            {
                session = Instantiate(sessionPrefab, viewportContent);
                session.GetComponent<SessionEntry>().Initialize(photonManager);
                sessions.Add(sessionName, session);
            }

            ServerDataStruct serverData = new ServerDataStruct();
            serverData.serverName = photonManager.sessionList[i].Name;
            serverData.currentPlayers = photonManager.sessionList[i].PlayerCount;
            serverData.maxPlayers = photonManager.sessionList[i].MaxPlayers;

            session.GetComponent<SessionEntry>().SetInfo(serverData);
        }
    }
}
