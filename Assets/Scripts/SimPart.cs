// =============================================================
// HARDWARE TUTOR -- one simulated part on the bench.
// Holds its id + description, and knows how to "behave" when the
// finished project runs: light an LED, show text, buzz, report a sensor.
// It also glows teal when it's the part you should grab next.
// PartFactory builds these at runtime from the project library.
// =============================================================

using TMPro;
using UnityEngine;

public class SimPart : MonoBehaviour
{
    public string partId;            // e.g. "pi" (ids come from projects.json)
    public PartDef def;              // size, colour, pins, kind
    public Renderer body;            // the coloured body (glows when hinted)
    public TextMeshPro label;        // name shown on the part
    public Renderer ledDome;         // LEDs only
    public Light ledLight;           // LEDs only: real light spilling onto the bench
    public TextMeshPro screen;       // displays only
    public AudioSource audioSrc;     // buzzers only

    static readonly Color Teal = new Color(0.25f, 0.82f, 0.79f);
    static readonly Color LedOff = new Color(0.35f, 0.08f, 0.07f);
    static readonly Color LedOn = new Color(1f, 0.25f, 0.2f);

    bool hint;
    float shakeUntil;
    Color baseColor;
    Vector3 restPos;

    public void SetLed(bool on)
    {
        if (ledDome) ledDome.material.color = on ? new Color(1f, 0.55f, 0.45f) : LedOff;   // bright when on
        if (ledLight) ledLight.intensity = on ? 1.5f : 0f;
    }

    public void Show(string text) { if (screen) screen.text = text; }

    public void Buzz(AudioClip clip)
    {
        if (audioSrc && clip) audioSrc.PlayOneShot(clip);
        shakeUntil = Time.time + 0.6f;               // the buzzer visibly rattles
        restPos = transform.position;
    }

    public void SetHint(bool on)
    {
        hint = on;
        if (label) label.color = on ? Teal : Color.white;
        if (body && !on && baseColor.a > 0) body.material.color = baseColor;
    }

    void Start() { if (body) baseColor = body.material.color; }

    void Update()
    {
        // pulsing teal tint on the part to grab next (colour only, so it works on every Quest build)
        if (hint && body)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
            body.material.color = Color.Lerp(baseColor, Teal, 0.15f + 0.35f * k);
        }
        // buzzer rattle
        if (Time.time < shakeUntil) transform.position = restPos + new Vector3(Mathf.Sin(Time.time * 90f) * 0.002f, 0, 0);
        else if (shakeUntil > 0) { transform.position = restPos; shakeUntil = 0; }
    }
}
