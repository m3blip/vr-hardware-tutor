// =============================================================
// HARDWARE TUTOR -- the project data shapes (match tools/projects.json)
// Unity's JsonUtility needs plain [Serializable] classes with public
// fields and arrays -- no dictionaries -- so the export uses lists.
// =============================================================

using System;

[Serializable] public class PinDef { public string name; public string role; }

[Serializable]
public class PartDef
{
    public string type;        // e.g. "esp32"
    public string label;       // e.g. "ESP32 DevKit"
    public string kind;        // board, led, resistor, button, buzzer, sensor, display, mic, speaker, servo
    public string color;       // "#1F2A44"
    public float[] size;       // footprint in millimetres [width, depth]
    public float gpio_volts;   // 3.3 or 5 for boards, 0 otherwise
    public string sensor;      // what a sensor measures, e.g. "humidity %"
    public PinDef[] pins;
}

[Serializable] public class PartRef { public string id; public string type; }

[Serializable]
public class StepDef
{
    public string kind;        // "place", "wire" or "action"
    public string part;        // place: which part
    public string from, to;    // wire: "partId.pin"
    public string text;        // the instruction
    public string why;         // the one-line lesson
}

[Serializable]
public class ActionDef { public string action; public string part; public string text; public float seconds; }

[Serializable]
public class RuleDef { public string when; public string part; public float value; public ActionDef[] then; }

[Serializable]
public class ProjectLibrary { public PlanData[] projects; }   // the whole projects.json

[Serializable]
public class PlanData
{
    public bool ok;
    public string id;          // e.g. "mealie" (also what an RFID card could map to later)
    public string message;     // AI only: why a plan couldn't be made (when ok is false)
    public string project;
    public string summary;
    public PartRef[] parts;
    public PartDef[] defs;
    public StepDef[] steps;
    public RuleDef[] behavior;
}
