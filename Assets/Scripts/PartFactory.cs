// =============================================================
// HARDWARE TUTOR -- builds any part from its description, at runtime.
// No 3D modelling needed: a coloured body, a name label, gold pins along
// the front edge (each one pointable), plus extras by kind:
//   led -> a dome that glows      display -> a screen with text
//   button -> a cap you can press  buzzer -> a speaker for beeps
// Add a part to parts_library.py and it appears here automatically.
// =============================================================

using TMPro;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class PartFactory
{
    // Quest builds don't include the editor's default material, so primitives turn pink.
    // Make materials from the URP Lit shader instead (the template's own materials use it,
    // so it is always in the build).
    static Shader litShader;
    public static Material Mat(Color color)
    {
        if (!litShader)
            litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
        var m = new Material(litShader);
        m.color = color;                                    // sets _BaseColor on URP Lit
        return m;
    }

    // give a freshly created primitive a build-safe material
    public static void Paint(GameObject go, Color color) => go.GetComponent<Renderer>().sharedMaterial = Mat(color);

    public static SimPart Build(PartDef def, string id, Vector3 position, Quaternion rotation, TutorController tutor)
    {
        float s = tutor.partScale;                         // real parts are tiny: scale them up for VR hands
        float w = Mathf.Clamp(def.size[0] / 1000f * s, 0.05f, 0.32f);
        float d = Mathf.Clamp(def.size[1] / 1000f * s, 0.05f, 0.24f);
        float h = def.kind == "board" ? 0.008f : 0.018f;

        // build while inactive, so the XR components read OUR collider lists when they wake up
        var root = new GameObject(def.label + " (" + id + ")");
        root.SetActive(false);
        root.transform.SetPositionAndRotation(position, rotation);
        var part = root.AddComponent<SimPart>();
        part.partId = id;
        part.def = def;

        // ---- body ----
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(w, h, d);
        body.transform.localPosition = new Vector3(0, h / 2, 0);
        part.body = body.GetComponent<Renderer>();
        ColorUtility.TryParseHtmlString(def.color, out var c);
        Paint(body, c);
        part.body.material.SetFloat("_Smoothness", 0.55f);        // a little sheen, like a real PCB

        // ---- name label, lying flat on top ----
        part.label = Text(root.transform, def.label, new Vector3(0, h + 0.002f, d * 0.15f), w * 0.9f, tutor.labelSize);

        // ---- pins along the front edge (1 or 2 rows) ----
        int n = def.pins.Length;
        int perRow = n > 5 ? Mathf.CeilToInt(n / 2f) : n;
        float gap = w / (perRow + 1);
        for (int k = 0; k < n; k++)
        {
            int row = k / perRow, col = k % perRow;
            var pos = new Vector3(-w / 2 + gap * (col + 1), h + 0.004f, -d / 2 + 0.012f + row * 0.03f);
            BuildPin(root.transform, part, def.pins[k], pos, Mathf.Min(0.012f, gap * 0.45f), tutor);
        }

        // ---- extras by kind ----
        if (def.kind == "led")
        {
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(dome.GetComponent<Collider>());
            dome.transform.SetParent(root.transform, false);
            dome.transform.localScale = Vector3.one * 0.022f;
            dome.transform.localPosition = new Vector3(0, h + 0.012f, d * 0.2f);
            Paint(dome, new Color(0.35f, 0.08f, 0.07f));
            part.ledDome = dome.GetComponent<Renderer>();
            // a real point light so a lit LED glows onto the bench
            var lightGo = new GameObject("LED light");
            lightGo.transform.SetParent(dome.transform, false);
            part.ledLight = lightGo.AddComponent<Light>();
            part.ledLight.type = LightType.Point;
            part.ledLight.color = new Color(1f, 0.3f, 0.2f);
            part.ledLight.range = 0.35f;
            part.SetLed(false);
        }
        else if (def.kind == "display")
        {
            var scr = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(scr.GetComponent<Collider>());
            scr.transform.SetParent(root.transform, false);
            scr.transform.localScale = new Vector3(w * 0.85f, 0.002f, d * 0.55f);
            scr.transform.localPosition = new Vector3(0, h + 0.001f, d * 0.12f);
            Paint(scr, new Color(0.03f, 0.05f, 0.08f));
            part.label.transform.localPosition = new Vector3(0, h + 0.002f, d * 0.43f);   // move the name above the screen
            part.screen = Text(root.transform, "", new Vector3(0, h + 0.003f, d * 0.12f), w * 0.8f, tutor.labelSize * 0.9f);
            part.screen.color = new Color(0.25f, 0.82f, 0.79f);
        }
        else if (def.kind == "button")
        {
            var cap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cap.name = "Cap (press me)";
            cap.transform.SetParent(root.transform, false);
            cap.transform.localScale = new Vector3(0.022f, 0.006f, 0.022f);
            cap.transform.localPosition = new Vector3(0, h + 0.006f, d * 0.15f);
            Paint(cap, new Color(0.85f, 0.2f, 0.2f));
            var press = cap.AddComponent<XRSimpleInteractable>();
            press.colliders.Clear();
            press.colliders.Add(cap.GetComponent<Collider>());
            press.selectEntered.AddListener(_ => tutor.ButtonPressed(part));
        }
        else if (def.kind == "buzzer")
        {
            part.audioSrc = root.AddComponent<AudioSource>();
            part.audioSrc.spatialBlend = 1f;              // sound comes from the part in 3D
        }

        // ---- make the whole part grabbable by its body ----
        var rb = root.AddComponent<Rigidbody>();
        rb.isKinematic = true;                             // stays where you put it
        rb.useGravity = false;
        var grab = root.AddComponent<XRGrabInteractable>();
        grab.colliders.Clear();
        grab.colliders.Add(body.GetComponent<Collider>()); // only the body grabs; pins and caps stay clickable
        grab.throwOnDetach = false;
        grab.selectExited.AddListener(_ => tutor.PartReleased(part));

        root.SetActive(true);
        return part;
    }

    static void BuildPin(Transform parent, SimPart part, PinDef pinDef, Vector3 pos, float hitRadius, TutorController tutor)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Pin " + pinDef.name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * 0.008f;
        Paint(go, new Color(0.85f, 0.75f, 0.35f));             // gold pin
        // a bigger invisible hit zone than the visible dot, so pins are easy to point at
        var col = (SphereCollider)go.GetComponent<Collider>();
        col.radius = hitRadius / 0.008f;                   // collider radius is in local (scaled) units

        var pin = go.AddComponent<PinPoint>();
        pin.owner = part;
        pin.pinName = pinDef.name;
        pin.role = pinDef.role;
        pin.dot = go.GetComponent<Renderer>();

        var hit = go.AddComponent<XRSimpleInteractable>();
        hit.colliders.Clear();
        hit.colliders.Add(col);
        hit.selectEntered.AddListener(_ => tutor.PinClicked(pin));

        Text(parent, pinDef.name, pos + new Vector3(0, 0.001f, 0.012f), 0.05f, tutor.labelSize * 0.55f);
    }

    // flat text lying on the part, readable from above
    static TextMeshPro Text(Transform parent, string text, Vector3 localPos, float width, float size)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var t = go.AddComponent<TextMeshPro>();
        t.text = text;
        t.fontSize = size;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = true;
        t.rectTransform.sizeDelta = new Vector2(width, 0.05f);
        return t;
    }
}
