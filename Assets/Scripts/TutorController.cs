// =============================================================
// HARDWARE TUTOR -- the main script (one per scene)
//
//  1. Loads every project from Assets/Resources/projects.json
//  2. Builds the project's parts on the bench (PartFactory)
//  3. Walks you through the steps:
//       place  -> grab the glowing part and put it down
//       wire   -> point at one pin, pull the trigger, then the other pin
//       action -> press "Done"
//     Wrong-but-safe wires get a hint; UNSAFE wires are blocked with the
//     reason (same rules as tools/parts_library.py).
//  4. When built, "runs" the device: buttons, LEDs, screens, buzzer,
//     timer and a sensor slider follow the project's behaviour rules.
// =============================================================

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TutorController : MonoBehaviour
{
    [Header("Where parts appear")]
    public Transform bench;                 // empty object on the table top; its forward points AWAY from you
    public float partScale = 2.5f;          // real parts are tiny: scale for VR hands
    public float labelSize = 0.12f;         // TextMeshPro size of part labels (tweak if too big/small)
    public Material wireMaterial;           // any Unlit/Lit material; tinted per wire

    [Header("Panel UI (world-space canvas)")]
    public TMP_Text titleText;
    public TMP_Text stepText;
    public TMP_Text whyText;
    public TMP_Text feedbackText;
    public Button nextButton;
    public TMP_Text nextLabel;
    public Button autoButton;               // plays a whole build by itself: great for recording a demo
    public Transform projectButtonParent;   // a layout group for the project menu
    public Button projectButtonPrefab;      // a Button with a TMP_Text child
    public GameObject sensorRow;            // holds the slider + its label
    public Slider sensorSlider;
    public TMP_Text sensorLabel;

    [Header("Sound")]
    public AudioSource speaker;

    // ---------- state ----------
    PlanData[] projects;
    PlanData plan;
    readonly Dictionary<string, SimPart> parts = new Dictionary<string, SimPart>();
    int stepIdx;
    bool running, advancing;
    PinPoint firstPin;
    float timerLeft = -1f;
    SimPart sensorPart;
    readonly Dictionary<RuleDef, bool> sensorState = new Dictionary<RuleDef, bool>();

    class Wire { public PinPoint a, b; public LineRenderer line; public float born; }
    const int WirePoints = 24;                 // points along each curved wire
    readonly List<Wire> wires = new List<Wire>();

    AudioClip okClip, badClip, buzzClip;

    // ================= setup =================
    void Start()
    {
        okClip = Tone(1800, .12f); badClip = Tone(300, .35f); buzzClip = Tone(2400, 1f);

        var json = Resources.Load<TextAsset>("projects");
        if (json == null) { titleText.text = "projects.json not found in Assets/Resources"; return; }
        projects = JsonUtility.FromJson<ProjectLibrary>(json.text).projects;

        // one menu button per project
        for (int k = 0; k < projects.Length; k++)
        {
            int idx = k;
            var b = Instantiate(projectButtonPrefab, projectButtonParent);
            b.gameObject.SetActive(true);              // the template itself stays hidden
            b.GetComponentInChildren<TMP_Text>().text = projects[k].project;
            b.onClick.AddListener(() => LoadProject(idx));
        }
        nextButton.onClick.AddListener(OnNext);
        if (autoButton) autoButton.onClick.AddListener(() =>
        {
            LoadPlan(plan);                                      // fresh start (this also stops any running demo)
            StartCoroutine(AutoBuild());
        });
        sensorSlider.minValue = 0; sensorSlider.maxValue = 100; sensorSlider.value = 50;
        sensorSlider.onValueChanged.AddListener(OnSensor);

        LoadProject(0);
    }

    public void LoadProject(int index) => LoadPlan(projects[index]);

    // load any plan: a built-in project, or one the AI just made
    public void LoadPlan(PlanData newPlan)
    {
        StopAllCoroutines();
        foreach (var p in parts.Values) Destroy(p.gameObject);
        foreach (var w in wires) Destroy(w.line.gameObject);
        parts.Clear(); wires.Clear(); sensorState.Clear();
        firstPin = null; running = false; advancing = false; timerLeft = -1; sensorPart = null;

        plan = newPlan;
        var defs = plan.defs.ToDictionary(d => d.type);

        // build every part, then line them up by width at the back of the bench (the "tray")
        foreach (var pr in plan.parts)
        {
            var part = PartFactory.Build(defs[pr.type], pr.id, bench.position, bench.rotation, this);
            parts[pr.id] = part;
            if (part.def.kind == "sensor" && sensorPart == null) sensorPart = part;
        }
        const float gap = 0.05f;
        float total = parts.Values.Sum(p => p.body.transform.localScale.x) + gap * (parts.Count - 1);
        float x = -total / 2;
        foreach (var part in parts.Values)
        {
            float w = part.body.transform.localScale.x;
            part.transform.position = bench.position + bench.right * (x + w / 2) + bench.forward * 0.2f;
            x += w + gap;
        }

        stepIdx = 0;
        sensorRow.SetActive(false);
        ShowStep();
    }

    // ================= steps =================
    StepDef Cur => (!running && stepIdx < plan.steps.Length) ? plan.steps[stepIdx] : null;

    void ShowStep()
    {
        foreach (var p in parts.Values) { p.SetHint(false); foreach (var pin in p.GetComponentsInChildren<PinPoint>()) pin.SetHint(false); }
        var st = Cur;
        titleText.text = plan.project + "  ·  Step " + (stepIdx + 1) + " of " + plan.steps.Length;
        stepText.text = st.text;
        whyText.text = string.IsNullOrEmpty(st.why) ? "" : "Why: " + st.why;
        nextButton.gameObject.SetActive(st.kind == "action");
        nextLabel.text = "Done";

        if (st.kind == "place")
        {
            parts[st.part].SetHint(true);
            Say("Grab the glowing " + parts[st.part].def.label + " and put it in front of you.");
        }
        else if (st.kind == "wire")
        {
            FindPin(st.from)?.SetHint(true);
            FindPin(st.to)?.SetHint(true);
            Say("Point at a glowing pin and pull the trigger, then do the same on the other one.");
        }
        else Say("Press Done when you've finished.");
    }

    void OnNext()
    {
        if (running) { LoadPlan(plan); return; }   // "Build again"
        if (Cur != null && Cur.kind == "action") Advance();
    }

    void Advance()
    {
        if (!advancing) StartCoroutine(AdvanceSoon());
    }

    IEnumerator AdvanceSoon()
    {
        advancing = true;
        yield return new WaitForSeconds(0.8f);             // let "Got it!" be seen
        advancing = false;
        stepIdx++;
        if (stepIdx >= plan.steps.Length) EnterRun(); else ShowStep();
    }

    // called by PartFactory when you let go of a part
    public void PartReleased(SimPart part)
    {
        var st = Cur;
        if (st != null && st.kind == "place" && st.part == part.partId && !advancing)
        {
            part.SetHint(false);
            Good("Got it!");
            Advance();
        }
    }

    // ================= wiring =================
    public void PinClicked(PinPoint pin)
    {
        if (running || advancing) return;
        if (firstPin == null) { firstPin = pin; pin.SetPicked(true); Say("Now pick the other end of the wire."); return; }
        if (pin == firstPin) { pin.SetPicked(false); firstPin = null; Say("Wire cancelled."); return; }

        PinPoint a = firstPin, b = pin;
        a.SetPicked(false); firstPin = null;

        // safety first: unsafe wires are never made
        string danger = CheckWire(a, b);
        if (danger != null)
        {
            a.FlashBad(); b.FlashBad();
            Bad("Unsafe! " + danger);
            return;
        }

        var st = Cur;
        if (st != null && st.kind == "wire" && Matches(st, a, b))
        {
            AddWire(a, b);
            Good("Got it!");
            Advance();
        }
        else if (st != null && st.kind == "wire")
            Say("<color=#E8B04A>Not quite.</color> This step connects " + Pretty(st.from) + " to " + Pretty(st.to) + ".");
        else
            Say("Finish this step first.");
    }

    static bool Matches(StepDef st, PinPoint a, PinPoint b) =>
        (st.from == a.Id && st.to == b.Id) || (st.from == b.Id && st.to == a.Id);

    // the same rules as tools/parts_library.py check_wire()
    static string CheckWire(PinPoint a, PinPoint b)
    {
        string ra = a.role, rb = b.role;
        bool Has(string r) => ra == r || rb == r;
        bool isPort(string r) => r.StartsWith("port_");

        if (isPort(ra) || isPort(rb))
            return ra == rb ? null : "That cable doesn't fit there: connectors only plug into the same kind of port.";
        bool power = Has("5v") || Has("3v3");
        if (power && Has("gnd")) return "That joins power straight to ground: a short circuit that can kill the board.";
        if (power && Has("gnd_in")) return "That feeds power into the part's GND pin. Power the wrong way round can destroy it.";
        if (Has("5v") && Has("3v3")) return "That joins 5 V to 3.3 V: two power rails fighting each other.";
        if ((ra == "5v" && rb == "gpio" && b.owner.def.gpio_volts < 4f) || (rb == "5v" && ra == "gpio" && a.owner.def.gpio_volts < 4f))
            return "That puts 5 V into a 3.3 V pin, which can permanently damage it.";
        return null;
    }

    void AddWire(PinPoint a, PinPoint b)
    {
        var go = new GameObject("Wire " + a.Id + " - " + b.Id);
        var line = go.AddComponent<LineRenderer>();
        line.positionCount = WirePoints;
        line.startWidth = line.endWidth = 0.005f;
        line.numCapVertices = 4;                       // rounded ends
        line.material = new Material(wireMaterial);
        // colour code like a real build: red power, black ground, yellow signal
        bool power = a.role == "5v" || a.role == "3v3" || b.role == "5v" || b.role == "3v3" || a.role == "power_in" || b.role == "power_in";
        bool ground = a.role.StartsWith("gnd") || b.role.StartsWith("gnd");
        line.material.color = power ? new Color(0.9f, 0.2f, 0.15f) : ground ? new Color(0.12f, 0.12f, 0.12f) : new Color(0.95f, 0.75f, 0.2f);
        wires.Add(new Wire { a = a, b = b, line = line, born = Time.time });
    }

    PinPoint FindPin(string id)
    {
        string pid = id.Split('.')[0];
        return parts.TryGetValue(pid, out var p) ? p.GetComponentsInChildren<PinPoint>().FirstOrDefault(x => x.Id == id) : null;
    }

    string Pretty(string id)
    {
        var bits = id.Split('.');
        return parts.TryGetValue(bits[0], out var p) ? "<b>" + p.def.label + " " + bits[1] + "</b>" : id;
    }

    // ================= running the finished device =================
    void EnterRun()
    {
        running = true;
        foreach (var p in parts.Values) foreach (var pin in p.GetComponentsInChildren<PinPoint>()) pin.SetHint(false);
        titleText.text = "Built! " + plan.project;
        stepText.text = plan.summary;
        whyText.text = "Try it: press buttons" + (sensorPart ? " and move the sensor slider." : ".");
        nextButton.gameObject.SetActive(true);
        nextLabel.text = "Build again";
        Good("It's running.");

        if (sensorPart)
        {
            sensorRow.SetActive(true);
            sensorLabel.text = sensorPart.def.label + ": " + sensorPart.def.sensor;
        }
        Fire("start", "");
        if (sensorPart) OnSensor(sensorSlider.value);    // apply the starting reading
    }

    public void ButtonPressed(SimPart button)
    {
        if (running) Fire("button_pressed", button.partId);
        else Say("Finish building first, then press it!");
    }

    void OnSensor(float v)
    {
        if (!running || sensorPart == null) return;
        foreach (var rule in plan.behavior)
        {
            if (rule.when != "sensor_above" && rule.when != "sensor_below") continue;
            bool now = rule.when == "sensor_above" ? v > rule.value : v < rule.value;
            bool had = sensorState.TryGetValue(rule, out var was) && was;
            if (now && !had) Run(rule.then);              // fire once when the threshold is crossed
            sensorState[rule] = now;
        }
    }

    void Fire(string evt, string partId)
    {
        foreach (var rule in plan.behavior)
            if (rule.when == evt && (string.IsNullOrEmpty(rule.part) || rule.part == partId)) Run(rule.then);
    }

    void Run(ActionDef[] actions)
    {
        foreach (var a in actions)
        {
            parts.TryGetValue(a.part ?? "", out var target);
            switch (a.action)
            {
                case "display": if (target) target.Show(a.text); break;
                case "led_on": if (target) target.SetLed(true); break;
                case "led_off": if (target) target.SetLed(false); break;
                case "buzz": if (target) target.Buzz(buzzClip); break;
                case "start_timer": timerLeft = a.seconds; break;
                case "say": Say(a.text); break;
            }
        }
    }

    // ================= every frame =================
    void Update()
    {
        // wires arc between their pins, follow the parts, and "draw in" over 0.4 s
        foreach (var w in wires)
        {
            Vector3 p0 = w.a.transform.position, p2 = w.b.transform.position;
            Vector3 p1 = (p0 + p2) / 2 + Vector3.up * (0.05f + Vector3.Distance(p0, p2) * 0.3f);
            float grown = Mathf.Clamp01((Time.time - w.born) / 0.4f);
            for (int k = 0; k < WirePoints; k++)
            {
                float t = grown * k / (WirePoints - 1f);
                // quadratic Bezier curve: a smooth arc from pin to pin
                w.line.SetPosition(k, (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * p1 + t * t * p2);
            }
        }
        // the project's timer
        if (running && timerLeft > 0)
        {
            timerLeft -= Time.deltaTime;
            if (timerLeft <= 0) { timerLeft = -1; Fire("timer_done", ""); }
        }
    }

    // ================= auto-build (for recording a demo) =================
    IEnumerator AutoBuild()
    {
        yield return new WaitForSeconds(1f);
        while (!running)
        {
            var st = Cur;
            if (st.kind == "place")
            {
                var part = parts[st.part];
                // glide the part from the tray to the front of the bench
                Vector3 from = part.transform.position, to = from - bench.forward * 0.35f;
                for (float t = 0; t < 1; t += Time.deltaTime / 0.6f)
                {
                    part.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.08f;
                    yield return null;
                }
                part.transform.position = to;
                PartReleased(part);
            }
            else if (st.kind == "wire")
            {
                PinClicked(FindPin(st.from));
                yield return new WaitForSeconds(0.45f);
                PinClicked(FindPin(st.to));
            }
            else OnNext();
            yield return new WaitForSeconds(1.2f);
        }
        // show the finished device working
        yield return new WaitForSeconds(1f);
        var button = parts.Values.FirstOrDefault(p => p.def.kind == "button");
        if (button) ButtonPressed(button);
        if (sensorPart)
        {
            var rule = plan.behavior.FirstOrDefault(r => r.when.StartsWith("sensor"));
            float target = rule != null && rule.when == "sensor_below" ? 15f : 85f;
            while (Mathf.Abs(sensorSlider.value - target) > 1f)
            {
                sensorSlider.value = Mathf.MoveTowards(sensorSlider.value, target, 40f * Time.deltaTime);
                yield return null;
            }
        }
    }

    // ================= feedback + sound =================
    void Say(string t) { feedbackText.text = t; }
    void Good(string t) { feedbackText.text = "<color=#4CC46A>" + t + "</color>"; Play(okClip); }
    void Bad(string t) { feedbackText.text = "<color=#FF6B5F>" + t + "</color>"; Play(badClip); }
    void Play(AudioClip c) { if (speaker && c) speaker.PlayOneShot(c); }

    static AudioClip Tone(float freq, float seconds)
    {
        int rate = 44100, n = (int)(rate * seconds);
        var data = new float[n];
        for (int k = 0; k < n; k++) data[k] = Mathf.Sin(2 * Mathf.PI * freq * k / rate) * .2f * (1f - (float)k / n);
        var clip = AudioClip.Create("tone", n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
