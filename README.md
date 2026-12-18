# Hardware Tutor

A VR workbench for learning electronics without breaking anything.

I've always had bad luck with hardware. Something stops working and I have no idea if it was the wiring, the code, or a part I already fried. So I built a place to practice first: you put on a headset, say what you want to make, and it walks you through building it on a virtual table, one part and one wire at a time.

I built it in my last few weeks with a Meta Quest 2 for my AR/VR class at Cornell Tech.

![Asking the AI for a project](screenshots/2-plan-ready.jpg)

## If you've never used VR

The Meta Quest 2 is a headset that puts you inside a 3D room. You hold a controller in each hand, and you use them to point at things, grab them and move them around, kind of like a laser pointer that can also pick things up.

In Hardware Tutor, the room has a workbench in the middle, a keyboard panel on your left and an instructions panel on your right. Everything you build sits on the bench in front of you.

## What you can do

**Ask for any project.** Type something like "a door alarm" or "a reaction time game" on the floating keyboard and press *Plan it*. The AI comes back with a parts list and a step-by-step build using real boards: ESP32, Arduino Uno, Raspberry Pi.

![The AI tutor keyboard](screenshots/1-ask-the-ai.jpg)

**Follow the steps.** Each step tells you what to do *and why*, like "Place the ESP32. Why: it will run the game and measure your reaction time." The part you need next glows, so you always know what to pick up.

![Step one of a build](screenshots/3-step-one.jpg)

**Grab parts and wire them.** You pick up each part and put it on the bench. To connect a wire, point at one pin, pull the trigger, then point at the other pin.

![Picking up the ESP32](screenshots/4-grab-a-part.jpg)

**Mistakes are caught before they matter.** Every wire is checked. If it's wrong but harmless, you get a hint. If it would actually damage something, like plugging 5V into a pin that only handles 3.3V, the wire is blocked and you're told why.

![All the parts wired up](screenshots/5-all-wired.jpg)

**It actually runs.** When you finish, the device comes alive: press the button and the LED lights up, the buzzer beeps, the screen shows text. Projects with sensors get a slider so you can fake the reading, for example making the room "more humid" until the alarm goes off.

![The finished build](screenshots/6-built.jpg)

If you'd rather watch, the **Auto-build** button puts the whole thing together by itself.

## Built-in projects

These work without the AI:

| Project | What it does | Main parts |
|---|---|---|
| Memory Box | Press to record a story, LED glows while recording | Raspberry Pi 4, mic, speaker |
| Plant Pal | Shows "Water me" when the soil is dry | ESP32, OLED screen, soil sensor |
| Mealie | Recipe steps on a touchscreen with automatic timers | Raspberry Pi 4, touchscreen, buzzer |
| Stuffy Room Alarm | Beeps when humidity goes above 65% | Arduino Uno, DHT22 sensor, buzzer |

## How it's put together

- **Unity** with the XR Interaction Toolkit, built for **Meta Quest 2**
- **Claude** plans the AI projects. The headset sends your idea to a small Python server running on my laptop, which returns the plan as JSON in the same format as the built-in projects.

The main scripts are in `Assets/Scripts`:

| Script | What it does |
|---|---|
| `TutorController.cs` | Runs the build: loads projects, steps through them, checks wires, runs the finished device |
| `AiTutor.cs` | The keyboard panel where you type your idea |
| `PlanClient.cs` | Sends the idea to the AI server and gets the plan back |
| `PartFactory.cs` | Builds the 3D parts (boards, LEDs, sensors…) from the project data |
| `SimPart.cs` / `PinPoint.cs` | A single part and a single pin on it: glowing, lighting up, buzzing |
| `AutoScene.cs` | Sets up the panels and scene automatically |
| `PlanData.cs` | The shape of a project: parts, steps, behaviour |

Built-in projects live in `Assets/Resources/projects.json`.

## Running it

1. Open the project in Unity (with Android build support installed).
2. Connect a Quest 2 with developer mode on, then use **Build and Run**.
3. The built-in projects work straight away. For the AI panel, run the planner server on a computer on the same Wi-Fi and put its address in the `aiServerUrl` field on `AutoScene`. The server script isn't in this repo yet.

## What's next

Trying all of this on real circuits, which was the whole point. I'd also like to add more parts to the library and record a proper demo video.

Made by [Maitri Mudumbi](https://www.linkedin.com/in/maitri-mudumbi-a7a45531b/).
