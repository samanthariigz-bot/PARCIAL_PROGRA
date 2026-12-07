using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;

public class PlayfabManager : MonoBehaviour
{
    public string playerNickname = "Jugador";
    public int playerLevel = 1;
    public bool tutorialCompleted;

    public int kills;
    public int deaths;
    public string weaponColor = "#FF80C0";
    public bool dataReady;
    private int savedKills;
    private int savedDeaths;
    private string savedWeaponColor;
    private Task combatSaveTask;
    private bool combatSaveQueued;

    private bool processingData;
    private bool callingHelloWorld;

    private bool validatePlayerData()
    {
        if (string.IsNullOrWhiteSpace(playerNickname))
        {
            Debug.LogWarning("El jugador necesita un nombre.");
            return false;
        }

        if (playerLevel < 1)
        {
            Debug.LogWarning("El nivel debe ser mayor a cero.");
            return false;
        }

        Debug.Log("Los datos son validos.");
        return true;
    }

    [ContextMenu("Subir Player Data")]
    public async void uploadPlayerData()
    {
        if (processingData) return;
        if (!validatePlayerData()) return;

        processingData = true;

        try
        {
            await uploadPlayerDataAsync();

            Debug.Log(
                "Player Data subido: " +
                playerNickname + ", " +
                playerLevel + ", " +
                tutorialCompleted
            );
        }
        catch (Exception exception)
        {
            Debug.LogWarning(exception.Message);
        }
        finally
        {
            processingData = false;
        }
    }

    public async Task uploadPlayerDataAsync()
    {
        if (!validatePlayerData()) throw new Exception("Revisa los datos antes de subirlos.");
        var response = await executeCloudScriptTask(
            "uploadPlayerData",
            new
            {
                playerNickname = playerNickname,
                playerLevel = playerLevel,
                tutorialCompleted = tutorialCompleted
            }
        );

        var data = readCloudScriptData(response);

        if (!Convert.ToBoolean(data["success"]))
        {
            throw new Exception("No se pudieron guardar los datos.");
        }
    }

    [ContextMenu("Obtener Player Data")]
    public async void getPlayerData()
    {
        if (processingData) return;

        processingData = true;

        try
        {
            await getPlayerDataAsync();

            Debug.Log("Nombre: " + playerNickname);
            Debug.Log("Nivel: " + playerLevel);
            Debug.Log("Tutorial: " + tutorialCompleted);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(exception.Message);
        }
        finally
        {
            processingData = false;
        }
    }

    public async Task getPlayerDataAsync()
    {
        var response = await executeCloudScriptTask(
            "getPlayerData",
            null
        );

        var data = readCloudScriptData(response);

        if (!Convert.ToBoolean(data["success"]))
        {
            throw new Exception("No se encontraron datos.");
        }

        string loadedNickname = data["playerNickname"].ToString();
        if (!int.TryParse(data["playerLevel"].ToString(), out int loadedLevel) || loadedLevel < 1)
            throw new Exception("El nivel recibido no es valido.");
        if (!bool.TryParse(data["tutorialCompleted"].ToString(), out bool loadedTutorial))
            throw new Exception("El tutorial recibido no es valido.");

        playerNickname = loadedNickname;
        playerLevel = loadedLevel;
        tutorialCompleted = loadedTutorial;
    }

    private Task<ExecuteCloudScriptResult> executeCloudScriptTask(
        string functionName,
        object parameters)
    {
        if (!PlayFabClientAPI.IsClientLoggedIn())
        {
            throw new Exception("Primero inicia sesion.");
        }

        var completion =
            new TaskCompletionSource<ExecuteCloudScriptResult>();

        var request = new ExecuteCloudScriptRequest()
        {
            FunctionName = functionName,
            FunctionParameter = parameters,
            RevisionSelection = CloudScriptRevisionOption.Live
        };

        PlayFabClientAPI.ExecuteCloudScript(
            request,
            result =>
            {
                if (result.Error != null)
                {
                    string details = result.Error.Error + " " + result.Error.Message + " " +
                        PlayFab.Json.PlayFabSimpleJson.SerializeObject(result.Logs);
                    Debug.LogWarning(functionName + ": " + details);
                    completion.TrySetException(createCloudScriptException(details, 0));
                }
                else
                {
                    completion.TrySetResult(result);
                }
            },
            error =>
            {
                string details = error.GenerateErrorReport();
                Debug.LogWarning(functionName + ": " + details);
                completion.TrySetException(createCloudScriptException(details, error.RetryAfterSeconds ?? 0));
            }
        );

        return waitForCloudScript(completion.Task);
    }

    private Exception createCloudScriptException(string details, double retryAfterSeconds)
    {
        var exception = new Exception("PlayFab no pudo completar la solicitud. Intentalo de nuevo.");
        string[] retryableErrors = { "APIClientRequestRateLimitExceeded", "APIConcurrentRequestLimitExceeded", "ConcurrentEditError", "DataUpdateRateExceeded", "DownstreamServiceUnavailable", "ServiceUnavailable" };
        foreach (string errorCode in retryableErrors)
        {
            if (details.IndexOf(errorCode, StringComparison.Ordinal) < 0) continue;
            exception.Data["retryable"] = true;
            break;
        }
        var retryMatch = System.Text.RegularExpressions.Regex.Match(details, @"""retryAfterSeconds""\s*:\s*(\d+)");
        if (retryMatch.Success && double.TryParse(retryMatch.Groups[1].Value, out double serverDelay))
            retryAfterSeconds = Math.Max(retryAfterSeconds, serverDelay);
        exception.Data["retryAfterSeconds"] = retryAfterSeconds;
        return exception;
    }

    private async Task<ExecuteCloudScriptResult> waitForCloudScript(Task<ExecuteCloudScriptResult> task)
    {
        if (await Task.WhenAny(task, Task.Delay(20000)) != task)
            throw new TimeoutException("PlayFab tardo demasiado. Intentalo otra vez.");
        return await task;
    }

    private Dictionary<string, object> readCloudScriptData(
        ExecuteCloudScriptResult response)
    {
        if (response.FunctionResult == null) throw new Exception("CloudScript llego sin datos.");
        string json =
            PlayFab.Json.PlayFabSimpleJson.SerializeObject(
                response.FunctionResult
            );

        var data =
            PlayFab.Json.PlayFabSimpleJson
                .DeserializeObject<Dictionary<string, object>>(
                    json
                );

        if (data == null || !data.ContainsKey("success"))
            throw new Exception("La respuesta de CloudScript esta incompleta.");
        return data;
    }

    public async Task preparePlayerDataAfterLogin()
    {
        dataReady = false;
        await onLoginSuccess();
        dataReady = true;
    }

    public async Task onLoginSuccess()
    {
        var response = await executeCloudScriptTask("loadCombatData", null);
        var data = readCloudScriptData(response);
        if (!Convert.ToBoolean(data["success"])) throw new Exception("No se pudieron cargar tus datos.");
        kills = Convert.ToInt32(data["kills"]);
        deaths = Convert.ToInt32(data["deaths"]);
        weaponColor = data["weaponColor"].ToString();
        if (kills < 0 || deaths < 0 || !ColorUtility.TryParseHtmlString(weaponColor, out Color loadedColor))
            throw new Exception("Los datos de combate recibidos no son validos.");
        playerNickname = data["nickname"].ToString();
        savedKills = kills;
        savedDeaths = deaths;
        savedWeaponColor = weaponColor;
        Debug.Log("Kills: " + kills + " | Muertes: " + deaths + " | Color del arma: " + weaponColor);
    }

    public void recordCombat(bool earnedKill)
    {
        if (!dataReady) return;
        if (earnedKill) kills++;
        else deaths++;
        saveCombatInBackground(true);
    }

    private async void saveCombatInBackground(bool delaySave = false)
    {
        if (delaySave && combatSaveQueued) return;
        if (delaySave) combatSaveQueued = true;
        try
        {
            if (delaySave) await Task.Delay(5000);
            if (this == null) return;
            await saveCombatDataAsync();
        }
        catch (Exception exception)
        {
            if (this == null) return;
            MenuUI menuUi = GetComponent<MenuUI>();
            if (menuUi != null) menuUi.showError("No se pudieron guardar tus datos. " + exception.Message);
        }
        finally
        {
            if (delaySave) combatSaveQueued = false;
        }
    }

    [ContextMenu("Guardar kills, muertes y color")]
    public void saveCombatData()
    {
        saveCombatInBackground();
    }

    public async Task saveCombatDataAsync()
    {
        if (!dataReady || !PlayFabClientAPI.IsClientLoggedIn()) return;
        while (combatSaveTask != null) await combatSaveTask;
        if (savedKills == kills && savedDeaths == deaths && savedWeaponColor == weaponColor) return;
        combatSaveTask = saveCombatSnapshotAsync();
        try
        {
            await combatSaveTask;
        }
        finally
        {
            combatSaveTask = null;
        }
        if (savedKills != kills || savedDeaths != deaths || savedWeaponColor != weaponColor)
            await saveCombatDataAsync();
    }

    private async Task saveCombatSnapshotAsync()
    {
        int pendingKills = kills;
        int pendingDeaths = deaths;
        string pendingColor = weaponColor;
        ExecuteCloudScriptResult response;
        for (int attempt = 0; ; attempt++)
        {
            try
            {
                response = await executeCloudScriptTask("saveCombatData", new
                {
                    kills = pendingKills,
                    deaths = pendingDeaths,
                    weaponColor = pendingColor
                });
                break;
            }
            catch (Exception exception)
            {
                if (attempt >= 2 || !exception.Data.Contains("retryable")) throw;
                double delaySeconds = Math.Max(2 * Math.Pow(2, attempt), Convert.ToDouble(exception.Data["retryAfterSeconds"]));
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
        }
        var data = readCloudScriptData(response);
        if (!Convert.ToBoolean(data["success"])) throw new Exception("PlayFab no confirmo el guardado.");
        savedKills = pendingKills;
        savedDeaths = pendingDeaths;
        savedWeaponColor = pendingColor;
        Debug.Log("Kills, muertes y color guardados en PlayFab.");
    }

    [ContextMenu("Hola estrellita")]
    public async void holaMundo()
    {
        if (callingHelloWorld) return;

        callingHelloWorld = true;

        try
        {
            var starReply = await callHelloWorldTask();

            if (starReply.Error != null)
            {
                throw new Exception(starReply.Error.Message);
            }

            var replyData =
                PlayFab.Json.PlayFabSimpleJson
                    .DeserializeObject<Dictionary<string, object>>(
                        PlayFab.Json.PlayFabSimpleJson.SerializeObject(
                            starReply.FunctionResult
                        )
                    );

            if (replyData != null &&
                replyData.TryGetValue(
                    "messageValue",
                    out object starMessage))
            {
                Debug.Log(
                    starMessage.ToString().Replace(
                        "Hola ",
                        "Holiwi "
                    ) + " uwu"
                );
            }
        }
        catch (Exception error)
        {
            Debug.LogWarning(error.Message);
        }
        finally
        {
            callingHelloWorld = false;
        }
    }

    public Task<ExecuteCloudScriptResult> callHelloWorldTask()
    {
        return executeCloudScriptTask(
            "helloWorld",
            new
            {
                playerNickname = playerNickname,
                playerLevel = playerLevel,
                tutorialCompleted = tutorialCompleted
            }
        );
    }
}
