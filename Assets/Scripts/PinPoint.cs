// =============================================================
// HARDWARE TUTOR -- one pin on a part. Point at it and pull the
// trigger to start or finish a wire. It can glow to show "wire here".
// =============================================================

using UnityEngine;

public class PinPoint : MonoBehaviour
{
    public SimPart owner;          // the part this pin belongs to
    public string pinName;         // e.g. "GPIO17"
    public string role;            // e.g. "gpio" (see parts_library.py)
    public Renderer dot;           // the visible pin, recoloured for highlights

    public string Id => owner.partId + "." + pinName;   // "pi.GPIO17", same format as the plan

    static readonly Color Idle = new Color(0.85f, 0.75f, 0.35f);   // gold pin
    static readonly Color Hint = new Color(0.25f, 0.82f, 0.79f);   // teal: wire here
    static readonly Color Picked = Color.white;                    // first end chosen
    static readonly Color Bad = new Color(1f, 0.35f, 0.3f);        // unsafe

    bool hint, picked;
    float badUntil;

    public void SetHint(bool on) { hint = on; }
    public void SetPicked(bool on) { picked = on; }
    public void FlashBad() { badUntil = Time.time + 1.2f; }

    void Update()
    {
        if (!dot) return;
        Color c = Idle;
        if (Time.time < badUntil) c = Bad;
        else if (picked) c = Picked;
        else if (hint) c = Color.Lerp(Idle, Hint, 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));   // pulse
        dot.material.color = c;
    }
}
