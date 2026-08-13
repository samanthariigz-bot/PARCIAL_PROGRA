using System.Collections;
using TMPro;
using UnityEngine;

public class Killed : MonoBehaviour
{
    public static Killed instance;

    [SerializeField] private TMP_Text killMessageText;
    [SerializeField] private float displayTime = 3f;

    private Coroutine hideCoroutine;

    private void Awake()
    {
        instance = this;
        killMessageText.gameObject.SetActive(false);
    }

    public void ShowMessage(int attackerNumber, int victimNumber)
    {
        killMessageText.text =
            $"Jugador {attackerNumber} mató a Jugador {victimNumber}";

        killMessageText.gameObject.SetActive(true);

        if (hideCoroutine != null)
        {
            StopCoroutine(hideCoroutine);
        }

        hideCoroutine = StartCoroutine(HideMessage());
    }

    private IEnumerator HideMessage()
    {
        yield return new WaitForSeconds(displayTime);

        killMessageText.gameObject.SetActive(false);
    }
}