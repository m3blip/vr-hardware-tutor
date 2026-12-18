// =============================================================
// HARDWARE TUTOR -- sends your idea to the AI planner on your Mac
// POST {serverUrl}/plan  {"idea": "..."}  ->  PlanData JSON (same shape as projects.json)
// =============================================================

using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class PlanClient : MonoBehaviour
{
    [Tooltip("Printed by tools/ai_server.py, e.g. http://192.168.1.23:8000 (http://localhost:8000 works in the editor)")]
    public string serverUrl = "http://localhost:8000";

    [Serializable] class IdeaBody { public string idea; }

    public IEnumerator RequestPlan(string idea, Action<PlanData> onDone)
    {
        string body = JsonUtility.ToJson(new IdeaBody { idea = idea });
        using (var req = new UnityWebRequest(serverUrl.TrimEnd('/') + "/plan", "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 120;                                 // Claude may take a while, and may retry once

            yield return req.SendWebRequest();

            if (req.result != UnityWebRequest.Result.Success)
            {
                onDone(new PlanData { ok = false, message = "Can't reach the AI on your Mac (" + req.error + "). Is ai_server.py running?" });
                yield break;
            }
            onDone(JsonUtility.FromJson<PlanData>(req.downloadHandler.text));
        }
    }
}
