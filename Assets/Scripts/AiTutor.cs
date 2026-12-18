// =============================================================
// HARDWARE TUTOR -- the "Ask the AI" panel
// Type an idea on the floating keyboard (or tap a quick idea), press
// "Plan it", and the AI's checked plan loads into the tutor like any
// built-in project. AutoScene builds this panel and its keyboard.
// =============================================================

using TMPro;
using UnityEngine;

public class AiTutor : MonoBehaviour
{
    public TutorController tutor;
    public PlanClient client;
    public TMP_Text inputText;       // shows what you've typed
    public TMP_Text statusText;      // "Planning…", errors, "Here's your plan"

    string idea = "";
    bool busy;

    void Start() { Refresh(); statusText.text = "Type what you want to build, then press Plan it."; }

    // ---------- called by the keyboard buttons ----------
    public void Type(string s) { if (idea.Length < 120) { idea += s; Refresh(); } }
    public void Backspace() { if (idea.Length > 0) { idea = idea.Substring(0, idea.Length - 1); Refresh(); } }
    public void Clear() { idea = ""; Refresh(); }
    public void SetIdea(string s) { idea = s; Refresh(); }    // quick-idea buttons

    void Refresh() { inputText.text = (idea.Length > 0 ? idea : "<color=#6B7480>e.g. a door alarm</color>") + "<color=#3FD0C9>|</color>"; }

    // ---------- send it to the AI ----------
    public void Submit()
    {
        if (busy) return;
        if (idea.Trim().Length < 3) { statusText.text = "<color=#E8B04A>Type an idea first.</color>"; return; }
        busy = true;
        statusText.text = "Planning your build… (about 10–30 s)";
        StartCoroutine(client.RequestPlan(idea.Trim(), OnPlan));
    }

    void OnPlan(PlanData plan)
    {
        busy = false;
        if (plan == null || !plan.ok)
        {
            statusText.text = "<color=#FF6B5F>" + (plan != null && !string.IsNullOrEmpty(plan.message) ? plan.message : "Something went wrong.") + "</color>";
            return;
        }
        statusText.text = "<color=#4CC46A>Here's your plan: " + plan.project + " (" + plan.steps.Length + " steps). Look at the table!</color>";
        tutor.LoadPlan(plan);
    }
}
