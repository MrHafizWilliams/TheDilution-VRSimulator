# The Dilution — Senior Developer & System Integration Prompt Engineering Kit & Complete Development Reference

> **Project**: `TheDilution-VRSimulator` (USM Cortex Maker — ISO Class 5 Pharmaceutical Compounding Digital Twin & Meta Quest 3 VR Simulator)  
> **Target Audience**: Senior XR/Robotics Developers, System Integration Engineers, and AI Coding Assistants continuing development of **The Dilution** platform.  
> **Scope**: Dual-runtime architecture covering **Unity 6.6 (`6000.6.11f1`) URP + OpenXR** (WebGL Digital Twin & Meta Quest 3 Standalone/Link VR), **Standalone Python/Three.js Wireless WebXR Simulator** (`WebXR_VR_Simulator/`), **Elephant Robotics myCobot 280 Pi + Adaptive Gripper URDF Kinematics**, and **Hardware/Dashboard System Integration**.

---

## Table of Contents

- [PART I: Senior Developer & System Integration Prompt Engineering Kit](#part-i-senior-developer--system-integration-prompt-engineering-kit)
  - [1.1 Master System Prompt (Copy-Paste Ready)](#11-master-system-prompt-copy-paste-ready)
  - [1.2 Modular Engineering Prompt Templates](#12-modular-engineering-prompt-templates)
  - [1.3 Context Injection Map & AI Guardrails](#13-context-injection-map--ai-guardrails)
- [PART II: System Architecture & Integration Topology](#part-ii-system-architecture--integration-topology)
  - [2.1 End-to-End Integration Architecture](#21-end-to-end-integration-architecture)
  - [2.2 Repository Layout & Asset Map](#22-repository-layout--asset-map)
  - [2.3 Toolchain, Unity Packages & Runtime Versions](#23-toolchain-unity-packages--runtime-versions)
- [PART III: Robotics Kinematics, URDF & Coordinate System Specification](#part-iii-robotics-kinematics-urdf--coordinate-system-specification)
  - [3.1 Tri-Space Coordinate System Contract (ROS 2 ↔ Unity ↔ Three.js)](#31-tri-space-coordinate-system-contract-ros-2--unity--threejs)
  - [3.2 myCobot 280 Pi + 6-Linkage Adaptive Gripper Kinematic Chain](#32-mycobot-280-pi--6-linkage-adaptive-gripper-kinematic-chain)
  - [3.3 Mesh Asset Pipelines (Unity OBJ vs WebXR Packed Binary)](#33-mesh-asset-pipelines-unity-obj-vs-webxr-packed-binary)
  - [3.4 Compounding Dilution State Machine, Waypoints & 24-Step Timeline](#34-compounding-dilution-state-machine-waypoints--24-step-timeline)
- [PART IV: Complete Codebase & Interface Reference](#part-iv-complete-codebase--interface-reference)
  - [4.1 Unity Core Runtime Scripts](#41-unity-core-runtime-scripts)
  - [4.2 Unity VR Subsystem Scripts](#42-unity-vr-subsystem-scripts)
  - [4.3 Unity Editor Automation & Publishing Tools](#43-unity-editor-automation--publishing-tools)
  - [4.4 WebGL JavaScript ↔ Unity Bridge Contract](#44-webgl-javascript--unity-bridge-contract)
  - [4.5 Standalone WebXR Server & Client Reference](#45-standalone-webxr-server--client-reference)
  - [4.6 Global `actionId` Interaction Registry](#46-global-actionid-interaction-registry)
- [PART V: Enclosure Geometry, Cleanroom Layout, XR Config & Build Cheat Sheet](#part-v-enclosure-geometry-cleanroom-layout-xr-config--build-cheat-sheet)
  - [5.1 Physical Machine Metric Coordinate Blueprint](#51-physical-machine-metric-coordinate-blueprint)
  - [5.2 Unity XR / OpenXR / Android PlayerSettings Audit](#52-unity-xr--openxr--android-playersettings-audit)
  - [5.3 Build, Run & Deployment Command Reference](#53-build-run--deployment-command-reference)
  - [5.4 Input & Controls Matrix (All 5 Modes)](#54-input--controls-matrix-all-5-modes)
- [PART VI: Technical Debt Audit, Parity Gaps & Continuation Roadmap](#part-vi-technical-debt-audit-parity-gaps--continuation-roadmap)
  - [6.1 Uncommitted Working-Tree Status Summary](#61-uncommitted-working-tree-status-summary)
  - [6.2 Verified Bugs, Discrepancies & Parity Gaps (Action Tracker)](#62-verified-bugs-discrepancies--parity-gaps-action-tracker)
  - [6.3 Phased System Integration & Development Roadmap](#63-phased-system-integration--development-roadmap)

---

# PART I: Senior Developer & System Integration Prompt Engineering Kit

Use the prompts below whenever working with an LLM coding agent (Claude, Gemini, GPT, Cursor, Antigravity, Copilot) on this repository. They encode the exact mathematical invariants, safety gates, scene-builder conventions, and dual-runtime parity contracts so AI outputs remain production-grade and never corrupt the project.

## 1.1 Master System Prompt (Copy-Paste Ready)

```markdown
You are a Senior XR/Robotics Software Engineer and System Integration Architect working on **TheDilution-VRSimulator** (USM Cortex Maker) — an ISO Class 5 automated pharmaceutical compounding Digital Twin and Meta Quest 3 VR Simulator built around an **Elephant Robotics myCobot 280 Pi** (6-DOF arm + 6-linkage Adaptive Gripper).

### REPOSITORY DUAL-RUNTIME ARCHITECTURE
This repository maintains TWO synchronized simulation runtimes plus an external FastAPI Dashboard integration:
1. **Unity 6.6 (`6000.6.11f1`) URP + OpenXR Project** (repo root):
   - `Assets/Scenes/TheDilutionDigitalTwin.unity`: Desktop/WebGL Digital Twin (2.4x display scale, `OrbitCameraController`, `DigitalTwinWebBridge`, `TheDilutionBridge.jslib`).
   - `Assets/Scenes/TheDilutionDigitalTwin_VR.unity`: Meta Quest 3 OpenXR VR cleanroom (`1:1` benchtop @ Y=0.88m ↔ `2.4x` walkthrough @ Y=0.0m, `VRJobAuthManager`, `VRRemoteControlController`, `VRClinicalAssistantController`, `VRScaleSwitcher`, `MetaQuestVRRigController`, `AutonomousDilutionController`).
   - **CRITICAL**: Both scenes are procedurally generated in C# by `Assets/TheDilution/Editor/TheDilutionSceneBuilder.cs` and `Assets/TheDilution/Editor/TheDilutionVRSetup.cs`. Always update the Builder C# scripts alongside any runtime script changes—NEVER rely solely on manual Inspector edits in `.unity` YAML that would be wiped on the next rebuild.
2. **Standalone Wireless Meta Quest 3 WebXR Simulator** (`WebXR_VR_Simulator/`):
   - Zero-dependency Python 3 stdlib HTTPS/HTTP server (`run_vr_simulator.py`) + Three.js WebXR client (`static/vr.html`, `static/vr-app.js`, packed binary robot meshes `static/vr-assets/meshes/mycobot_pack.bin` + `.json`).
3. **External Companion System ("Dashboard to Control")**:
   - FastAPI/JS dashboard at `http://localhost:8000` (polls/pushes `/api/status`, `/api/stop`, hosts built WebGL at `static/unity-twin/` via `twin-manifest.json`).

### NON-NEGOTIABLE ENGINEERING INVARIANTS
1. **Exact Tri-Space Coordinate Math**:
   - **ROS 2 URDF (RH FLU: +X Fwd, +Y Left, +Z Up)** → **Unity (LH RUF: +X Right, +Y Up, +Z Fwd)**:
     - Position/Axis: `(-y, z, x)` via `UrdfMath.PosRosToUnity` / `AxisRosToUnity`
     - Quaternion `(qx,qy,qz,qw)` → `(qy, -qz, -qx, qw)` (`det = -1`)
     - Revolute joint rotation: `Quaternion.AngleAxis(-angleDeg, unityAxis)`
     - In Unity scenes, machine front faces `-Z` toward operator; `robotRoot` has `localRotation = Euler(0, 180, 0)`.
   - **ROS 2 URDF** → **Three.js WebXR (RH RUB: +X Right, +Y Up, +Z Back)**:
     - Position: `(y, z, x)` (`det = +1`, pure SO(3))
     - Quaternion `(qx,qy,qz,qw)` → `(qy, qz, qx, qw)` (NO sign flip)
     - Revolute joint rotation around ROS `+Z` → `+rad` around Three.js `+Y`.
     - In Three.js WebXR, machine front faces `+Z` toward operator; all machine Z coordinates are negated relative to Unity.
2. **Zero-PhysX Deterministic Kinematics**:
   - Never attach `Rigidbody` or `ArticulationBody` to myCobot links unless explicitly requested for a physics migration. Pose smoothing uses frame-rate-independent exponential damping `1 - exp(-k * dt)` around serialized `zeroLocalRotation` / `zeroQ`.
   - Enforce myCobot 280 Pi hardware limits: `J1[-165,165]`, `J2[-135,135]`, `J3[-150,150]`, `J4[-145,145]`, `J5[-165,165]`, `J6[-175,175]`, Gripper `[0..100]` mapped to `[-0.70..+0.14]` rad.
3. **Clinical Safety & Operator Auth Gate**:
   - The compounding machine MUST start in `Standby` (`autoRunOnStart = false`, `machineMode = 'STANDBY'`). Never auto-loop batches without explicit operator trigger.
   - All machine/remote actions (`remote_start`, `remote_pause`, `remote_reset`, `estop`, `slot:*`, `tower_cycle`) MUST be gated by Job ID authentication.
   - E-Stop or Roof Interlock open MUST immediately halt motion, hide pour streams, and switch Tower Light to `RedBlink`.
4. **Cross-Runtime Parity & WebGL Hygiene**:
   - Whenever modifying compounding steps, waypoints, `actionId` tokens, auth rules, or telemetry schemas, check parity between Unity C# and `WebXR_VR_Simulator/` and explicitly report any intentional divergence.
   - Keep `WebGLInput.captureAllKeyboardInput = false` in `DigitalTwinWebBridge.cs` and keep the bridge GameObject named exactly `"DigitalTwinBridge"`.
   - Keep `run_vr_simulator.py` free of third-party `pip` dependencies unless explicitly approved.
5. **VR Performance Budget (Meta Quest 3 @ 72–90 FPS Stereo)**:
   - Use `MaterialPropertyBlock` in Unity for dynamic per-frame colors/emissions (never allocate new `Material` instances in `Update()`).
   - Avoid per-frame heap allocations (`new`, LINQ, string concat in hot loops); cache `CanvasTexture` redraws via dirty keys (as done in `vr-app.js`).
   - Use URP Lit / URP Unlit shaders only (`Universal Render Pipeline/Lit`, `_BaseColor`, `_BaseMap`, `_EmissionColor`).

### RESPONSE & EXECUTION PROTOCOL
For every engineering request:
1. **Inspect First**: Read relevant files before proposing edits. Cite exact file paths, class/method names, and line numbers.
2. **Verify Contracts**: Check coordinate signs (Unity `-Z` vs Three.js `+Z`), `actionId` strings, JSON DTO fields, and SceneBuilder wiring.
3. **Implement Cleanly**: Deliver minimal, surgical, production-ready diffs with clear inline comments on math/safety logic.
4. **Provide Verification Steps**: List concrete Editor / Quest 3 / WebXR / API test steps and edge cases (E-Stop mid-pour, logout mid-batch, scale toggle `1:1 ↔ 2.4x`, invalid PIN).
```

---

## 1.2 Modular Engineering Prompt Templates

Copy the matching template, fill in the `[BRACKETED]` placeholders, and pair it with the Master System Prompt above.

### Template A — Unity 6.6 Runtime Feature or VR Interaction

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: Implement Unity Feature — [FEATURE_NAME]
- **Target Runtime**: [Unity VR (`TheDilutionDigitalTwin_VR.unity`) / Unity WebGL (`TheDilutionDigitalTwin.unity`) / Both]
- **Objective**: [Describe exact behavior expected in Play Mode & on Meta Quest 3]
- **Primary Files to Inspect**:
  - `Assets/TheDilution/Scripts/[TARGET_SCRIPT].cs`
  - `Assets/TheDilution/Editor/[TheDilutionSceneBuilder.cs | TheDilutionVRSetup.cs]`
- **Requirements**:
  1. [Functional requirement 1]
  2. [Auth / E-Stop / Scale-mode interaction requirement]
  3. Update the procedural scene builder (`TheDilutionSceneBuilder` / `TheDilutionVRSetup`) so rebuilding the scene from menu automatically instantiates and wires all Inspector references.
- **Constraints**:
  - Use Unity 6 Input System (`#if ENABLE_INPUT_SYSTEM`) + `UnityEngine.XR.InputDevices` for Quest OpenXR compatibility, AND preserve desktop fallback (WASD + mouse click) when `!_xrDisplayActive`.
  - Use `MaterialPropertyBlock` for any runtime color/emission updates.
  - Maintain `nearClipPlane = 0.02f` compatibility and zero GC allocations in `Update()`.
- **Deliverables**:
  - Exact C# changes + builder wiring + verification checklist (Editor Desktop Play Mode + Quest 3 OpenXR).
```

### Template B — Standalone WebXR / Three.js Feature & Unity Parity Sync

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: WebXR Simulator Update — [FEATURE_NAME]
- **Files**: `WebXR_VR_Simulator/run_vr_simulator.py`, `WebXR_VR_Simulator/static/vr.html`, `WebXR_VR_Simulator/static/vr-app.js`
- **Objective**: [Describe UI/3D/WebXR/API change]
- **Coordinate Reminder**: Three.js uses Right-Handed RUB with machine front at `+Z`, operator spawn at `(0, 0, +1.18)`, and `posRosToThree(x,y,z) = (y,z,x)`.
- **Requirements**:
  1. Keep `run_vr_simulator.py` Python 3 standard-library-only (zero external packages).
  2. Ensure desktop preview (`http://localhost:8090/vr`) AND Meta Quest 3 Browser immersive-vr (`https://<LAN_IP>:8444/vr`) both work seamlessly.
  3. Cache any dynamic `CanvasTexture` redraws behind a dirty-state string key to protect 90 FPS on Quest 3 mobile GPU.
  4. List any corresponding changes needed in Unity (`Assets/TheDilution/...`) to maintain dual-runtime parity.
```

### Template C — Robotics Kinematics, IK Solver & Waypoint Calibration

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: Robotics Kinematics / Waypoint Engineering — [TASK_TITLE]
- **Robot**: Elephant Robotics myCobot 280 Pi + 6-Linkage Adaptive Gripper
- **Reference URDF**: `Assets/TheDilution/URDF/mycobot_280_pi/mycobot_280_pi_adaptive_gripper.urdf`
- **Files**: `UrdfMath.cs`, `MyCobot280PiController.cs`, `AutonomousDilutionController.cs`, `WebXR_VR_Simulator/static/vr-app.js`
- **Target Spatial Coordinates (Metric, Machine Local Frame)**:
  - Unity frame (`-Z` front): `[X, Y, Z]`
  - Three.js frame (`+Z` front): `[X, Y, -Z]`
- **Requirements**:
  1. Verify forward kinematics (FK) from `robotRoot` through `g_base → joint1 → J1..J6 → gripper_base → TCP (ROS 0, 0.055, 0)`.
  2. Respect strict hardware joint limits: `J1±165°`, `J2±135°`, `J3±150°`, `J4±145°`, `J5±165°`, `J6±175°`.
  3. Guarantee collision-free clearance against enclosure roof (`Y = 0.58m`), left acrylic panel (`X = -0.37m`), right wall (`X = +0.37m`), and blue deck risers (`X = -0.21m`, `X = +0.04m`).
  4. Synchronize resulting joint arrays identically between `AutonomousDilutionController.cs` and `vr-app.js` (`AUTO_POSES` / `AUTO_TIMELINE`).
```

### Template D — Hardware-in-the-Loop (HIL) & System Integration Architect

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: System Integration — [SUBSYSTEM_A] ↔ [SUBSYSTEM_B]
- **Physical Hardware Stack**:
  - Manipulator: Elephant Robotics myCobot 280 Pi (Raspberry Pi 4B onboard, `pymycobot` Python API / ROS 2)
  - Embedded Controller: Arduino / ESP32 (3× HX711 Load Cells `LC1..LC3`, 3× Peristaltic Pumps, DHT11 Temp/Humidity, Upper-Left Roof Interlock Linear Actuator, Physical E-Stop NC Contact, 3-Tier Industrial Tower Light Relay, 6-Slot Smart Tray IR/Weight Sensors + LEDs)
  - Middleware/Control Server: FastAPI Dashboard (`server.py` on `:8000` / `:8443`)
  - Digital Twins: Unity WebGL (`DigitalTwinWebBridge.cs`), Unity Quest 3 VR (`MetaQuestVRRigController.cs`), WebXR (`vr-app.js`)
- **Integration Goal**: [e.g., Replace HTTP 250ms polling with bidirectional WebSocket telemetry + command channel with Shadow vs Hardware-Live mode switch]
- **Requirements**:
  1. Define versioned JSON message schemas (telemetry frame, command frame, ack/nack, heartbeat/watchdog).
  2. Specify failure-safe behavior: network disconnect timeout (>1.5s), E-Stop precedence (hardware E-Stop ALWAYS overrides software), Roof Interlock safety gating, and stale-command rejection.
  3. Preserve backward compatibility with existing `DigitalTwinWebBridge.ApplyDashboardState(string json)` schema unless migrating both ends cleanly.
  4. Provide sequence diagram (Mermaid), schema contract, implementation code, and mock-hardware test harness.
```

### Template E — Auth, Security & GMP Audit Trail Engineering

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: Security & Clinical Compliance — [SCOPE]
- **Current Auth Implementations**:
  - WebXR (`run_vr_simulator.py`): PBKDF2-HMAC-SHA256 (100k iter), `users.json`, in-memory bearer tokens.
  - Unity VR (`VRJobAuthManager.cs`): Salted SHA-256, `Application.persistentDataPath/thedilution_vr_users.json`, 3D laser keypad.
- **Objective**: [e.g., Unify Unity VR & WebXR against a central FastAPI auth + GMP batch audit log service]
- **Requirements**:
  1. Enforce constant-time hash comparison, strong KDF (PBKDF2 ≥ 100k or Argon2id), session TTL & revocation.
  2. Never store plaintext PINs or log credentials.
  3. Record immutable batch audit records: `{batch_id, operator_job_id, role, recipe_id, start_utc, end_utc, lc_weights_g, estop_events, outcome}`.
  4. Maintain offline fallback demo login (`PHARM-001` / `1234`) ONLY behind an explicit dev/demo flag.
```

### Template F — Debugging, Quest 3 Performance Profiling & Root-Cause Analysis

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: Diagnose & Fix — [SYMPTOM]
- **Observed Behavior**: [Exact symptom, error log, FPS drop, visual misalignment, or failed build output]
- **Environment**: [Unity Editor 6000.6.11f1 / Meta Quest 3 APK / Quest Link / Quest 3 Browser WebXR / WebGL Dashboard]
- **Suspected Subsystem**: [Kinematics / OpenXR / URP Shaders / WebGL Bridge / TLS Cert / Auth]
- **Instructions**:
  1. Trace root cause directly in the source files—do NOT guess.
  2. Check common repo pitfalls first: Unity `-Z` vs Three.js `+Z` sign inversion, SceneBuilder not wiring newly added MonoBehaviour fields, `OpenXR Package Settings.asset` missing Standalone/Android profiles, port mismatch (`8000`/`8090`/`8443`/`8444`), URP `_BaseColor` vs Standard `_Color`, `WebGLInput.captureAllKeyboardInput`.
  3. Provide the minimal root-cause fix and a regression test step.
```

### Template G — Code Review & Release Gate Prompt

```markdown
[SYSTEM: Load Master System Prompt]

### TASK: Senior Architecture Review & Release Readiness Audit
Review the current `git diff` (or specified files) against:
1. **Safety & Auth**: Can any unauthenticated user or E-Stop state move the robot or trigger pumps?
2. **Coordinate & Kinematic Integrity**: Do all transforms preserve exact ROS↔Unity / ROS↔Three.js mappings and hardware joint clamps?
3. **Scene Builder Reproducibility**: If a developer clicks `TheDilution → Build Complete Digital Twin Scene` or `TheDilution → VR (Meta Quest) → 1. Build VR Inspection Scene`, does the regenerated scene match 100% with zero missing references?
4. **Dual-Runtime Parity**: Are Unity VR and WebXR out of sync on waypoints, timing, controls, or UI state?
5. **Quest 3 Stereo Performance & Build Config**: Any GC allocs in `Update()`, missing URP shader keywords, broken Android IL2CPP ARM64 / Vulkan settings, or hardcoded developer machine paths?
Output findings ordered by Severity (`P0 Critical`, `P1 High`, `P2 Medium`, `P3 Nice-to-have`) with exact file/line references.
```

---

## 1.3 Context Injection Map & AI Guardrails

### Minimal File Attachment Matrix (Optimize Context Window)

| Engineering Task | Attach / Read These Exact Files |
|---|---|
| Robot kinematics / joint angles / gripper | `UrdfMath.cs`, `MyCobot280PiController.cs`, `mycobot_280_pi_adaptive_gripper.urdf` |
| Dilution workflow / pouring / mixing | `AutonomousDilutionController.cs`, `TheDilutionMachineController.cs`, `vr-app.js` (L814–962, L1454–1632) |
| Unity Digital Twin (WebGL) & Dashboard bridge | `DigitalTwinWebBridge.cs`, `TheDilutionBridge.jslib`, `OrbitCameraController.cs`, `TheDilutionSceneBuilder.cs`, `TheDilutionWebGLPublisher.cs` |
| Unity Meta Quest 3 VR & Auth/Remote/Assistant | `MetaQuestVRRigController.cs`, `VRJobAuthManager.cs`, `VRRemoteControlController.cs`, `VRClinicalAssistantController.cs`, `VRScaleSwitcher.cs`, `TheDilutionVRSetup.cs` |
| Standalone WebXR simulator & TLS/Auth server | `WebXR_VR_Simulator/run_vr_simulator.py`, `WebXR_VR_Simulator/static/vr.html`, `WebXR_VR_Simulator/static/vr-app.js` |
| OpenXR / Android APK / URP build issues | `TheDilutionVRSetup.cs` (L951–1107), `Packages/manifest.json`, `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`, `Assets/XR/Settings/OpenXR Package Settings.asset`, `ProjectSettings/ProjectSettings.asset` |

### Anti-Patterns (Never Let an AI Agent Do These)

| Anti-Pattern | Why It Breaks This Project | Correct Approach |
|---|---|---|
| Editing `.unity` scene objects manually without updating Editor builders | Re-running `TheDilutionSceneBuilder` or `TheDilutionVRSetup` overwrites the entire scene from scratch. | Always author scene hierarchy & wiring inside `TheDilutionSceneBuilder.cs` / `TheDilutionVRSetup.cs`, then regenerate. |
| Copying Unity Z positions verbatim into `vr-app.js` (or vice versa) | Unity front is `-Z`, Three.js front is `+Z`. Unflipped coordinates mirror the entire machine backwards. | Negate machine-local `Z` and convert Euler/Quaternion signs via the Section 3.1 contract. |
| Changing `GameObject("DigitalTwinBridge")` name | External FastAPI Dashboard JS calls `unityInstance.SendMessage('DigitalTwinBridge', ...)`. | Keep exact name `"DigitalTwinBridge"`. |
| Using `renderer.material.color = ...` inside `Update()` | Leaks material instances every frame and breaks SRP Batcher on Quest 3. | Use `MaterialPropertyBlock` with `_BaseColor`, `_Color`, `_EmissionColor`. |
| Setting `autoRunOnStart = true` or removing auth gate | Violates clinical operator workflow & safety design (machine must wait in `Standby` until authenticated operator triggers Remote `START`). | Keep `autoRunOnStart = false` and require `authManager.IsAuthenticated`. |
| Adding `pip` packages to `run_vr_simulator.py` | Breaks the zero-dependency standalone Quest 3 Wi-Fi launcher promise. | Stick to Python 3 stdlib (or isolate optional integrations in a separate backend service). |
| Hardcoding user home paths (e.g., `C:\Users\Zulhafiz\...`) | Breaks builds on any other developer workstation or CI runner. | Use environment variables, `EditorPrefs`, or repo-relative paths with fallback. |

---

# PART II: System Architecture & Integration Topology

## 2.1 End-to-End Integration Architecture

```mermaid
flowchart TB
    subgraph HW["Physical Hardware Layer (Target HIL Integration)"]
        PI["Raspberry Pi 4B\n(myCobot 280 Pi / pymycobot / ROS 2)"]
        MCU["Microcontroller (Arduino / ESP32)\n3x HX711 Load Cells • 3x Pumps • DHT11\nRoof Actuator • E-Stop • Tower Light • 6-Slot Tray"]
        PI <-->|Serial / GPIO / ROS2| MCU
    end

    subgraph DASH["External Companion: Dashboard to Control (FastAPI)"]
        API["FastAPI Server (server.py)\nHTTP :8000 / HTTPS :8443\n/api/status • /api/stop • Control UI"]
        WEBGL_HOST["static/unity-twin/\n(Built WebGL + twin-manifest.json)"]
        API --- WEBGL_HOST
    end

    subgraph UNITY["Unity 6.6 (6000.6.11f1) URP + OpenXR Project"]
        DT_SCENE["TheDilutionDigitalTwin.unity\n(WebGL / Desktop Digital Twin, 2.4x Scale)"]
        VR_SCENE["TheDilutionDigitalTwin_VR.unity\n(Meta Quest 3 OpenXR VR, 1:1 <-> 2.4x)"]
        BRIDGE["DigitalTwinWebBridge.cs\n+ TheDilutionBridge.jslib"]
        CORE["Shared Machine Core\nUrdfMath • MyCobot280PiController\nTheDilutionMachineController • TowerLightController\nAutonomousDilutionController"]
        VR_SYS["VR Subsystems\nMetaQuestVRRigController • VRJobAuthManager\nVRRemoteControlController • VRClinicalAssistantController\nVRScaleSwitcher"]
        DT_SCENE --> BRIDGE --> CORE
        VR_SCENE --> VR_SYS --> CORE
        VR_SCENE -.->|Optional Live Sync| BRIDGE
    end

    subgraph WEBXR["Standalone Wireless WebXR Simulator (WebXR_VR_Simulator/)"]
        PY["run_vr_simulator.py\nZero-dep Python stdlib\nHTTP :8090 • HTTPS :8444 (Auto OpenSSL TLS)\nPBKDF2 Auth API + users.json"]
        THREE["static/vr.html + vr-app.js\nThree.js WebXR (local-floor)\nmycobot_pack.bin (3.65 MB, 15 meshes)"]
        PY <-->|HTTPS + REST Auth| THREE
    end

    subgraph QUEST["Meta Quest 3 / PC Clients"]
        Q_APK["Standalone Quest 3 APK\n(Android ARM64 IL2CPP Vulkan OpenXR)"]
        Q_LINK["PC Meta Horizon Link\n(Windows OpenXR)"]
        Q_WEB["Meta Quest 3 Built-in Browser\n(Wireless Wi-Fi WebXR)"]
        PC_WEB["Desktop Browser\n(FastAPI Dashboard / WebXR Preview)"]
    end

    HW <-->|Serial / REST / WS| API
    WEBGL_HOST -->|unityInstance.SendMessage| BRIDGE
    BRIDGE -->|window.onUnityDigitalTwinEvent| WEBGL_HOST
    DT_SCENE -.->|Editor HTTP Poll :8000/api/status| API
    VR_SCENE -->|BuildQuestApk| Q_APK
    VR_SCENE -->|Play Mode| Q_LINK
    THREE <-->|Wi-Fi HTTPS :8444/vr| Q_WEB
    THREE <-->|HTTP :8090/vr| PC_WEB
    WEBGL_HOST <--> PC_WEB
```

## 2.2 Repository Layout & Asset Map

```text
TheDilution-VRSimulator/
├── README.md                                  # Quick start & high-level overview
├── PROMPT_ENGINEERING_AND_DEV_REFERENCE.md    # THIS FILE (Master Prompt Kit & Dev Reference)
├── .gitignore                                 # Unity template + WebXR certs/users.json/pycache
├── Packages/
│   ├── manifest.json                          # Unity 6.6 URP, InputSystem, OpenXR, Meta OpenXR
│   └── packages-lock.json
├── ProjectSettings/
│   ├── ProjectVersion.txt                     # 6000.6.11f1 (34837772f4f8)
│   ├── EditorBuildSettings.asset              # Active scenes: DigitalTwin + DigitalTwin_VR
│   └── ProjectSettings.asset                  # USM_CortexMaker / TheDilution_VR / ARM64 / Linear
├── Assets/
│   ├── InputSystem_Actions.inputactions       # Project Input System actions asset
│   ├── Plugins/WebGL/
│   │   └── TheDilutionBridge.jslib            # Native JS interop (NotifyReady, NotifyEvent)
│   ├── Scenes/
│   │   ├── TheDilutionDigitalTwin.unity       # WebGL / Desktop Digital Twin scene
│   │   ├── TheDilutionDigitalTwin_VR.unity    # Meta Quest 3 OpenXR VR Cleanroom scene
│   │   └── SampleScene.unity                  # Template fallback scene
│   ├── Settings/                              # URP PC/Mobile Pipeline & Renderer assets
│   ├── XR/
│   │   ├── XRGeneralSettingsPerBuildTarget.asset  # OpenXRLoader assigned to Standalone & Android
│   │   ├── Loaders/                           # OpenXRLoader.asset, SimulationLoader.asset
│   │   └── Settings/                          # OpenXR Package Settings.asset
│   ├── BackRock Studios/LowPoly-Doctor/       # Imported rigged 3D Doctor NPC (FBX, Prefab, Anim, Mats)
│   └── TheDilution/
│       ├── Editor/
│       │   ├── MyCobotModelPostprocessor.cs   # Auto-configures URDF .obj/.dae ModelImporter
│       │   ├── TheDilutionSceneBuilder.cs     # Builds TheDilutionDigitalTwin.unity + shared machine helper
│       │   ├── TheDilutionVRSetup.cs          # Builds VR scene, configures OpenXR/Android, builds Quest APK
│       │   └── TheDilutionWebGLPublisher.cs   # Builds WebGL + twin-manifest.json to Dashboard
│       ├── Scripts/
│       │   ├── UrdfMath.cs                    # Exact ROS (RH FLU) -> Unity (LH RUF) transforms
│       │   ├── MyCobot280PiController.cs      # 6-DOF + 6-linkage mimic adaptive gripper kinematics
│       │   ├── AutonomousDilutionController.cs# 24-step compounding state machine & waypoints
│       │   ├── TheDilutionMachineController.cs# 6-slot tray, E-Stop cap, linear actuator, cup ripples
│       │   ├── TowerLightController.cs        # Upright R/A/G industrial stack light + auto/manual modes
│       │   ├── DigitalTwinWebBridge.cs        # Bidirectional JS<->Unity WebGL bridge + Editor HTTP poller
│       │   ├── OrbitCameraController.cs       # Orbit/pan/zoom camera + 6 presets + Dark/Light theme + raycast
│       │   ├── DigitalTwinInteractable.cs     # Tag component holding string actionId for raycast hits
│       │   └── VR/
│       │       ├── MetaQuestVRRigController.cs       # OpenXR rig, locomotion, lasers, desktop fallback, routing
│       │       ├── VRJobAuthManager.cs               # 3D laser keypad Job ID login/register + SHA-256 JSON DB
│       │       ├── VRClinicalAssistantController.cs  # Rigged doctor Animator + procedural fallback + holo-board
│       │       ├── VRRemoteControlController.cs      # 3D wireless remote (START/PAUSE/HOME/STOP + OLED + pedestal)
│       │       └── VRScaleSwitcher.cs                # Smooth 1:1 benchtop <-> 2.4x walkthrough scale controller
│       ├── Materials/                         # ~70 URP Lit/Transparent/Emissive .mat assets (auto-managed)
│       ├── Textures/
│       │   ├── Decals/                        # 6 USM/machine decals (button, cortex_maker, emergency, the_dilution, tower_light, usm_cs)
│       │   └── Environment/                   # pharma_cleanroom_sign.png, pharma_monitor_screen.png, vr_controls_card.png
│       └── URDF/
│           ├── adaptive_gripper/              # mycobot_adaptive_gripper.urdf & .xacro
│           ├── mycobot_280_pi/                # Official URDF variants, .dae meshes, joint1..7.png textures
│           └── Meshes_OBJ/                    # 15 pre-converted metric .obj meshes (already in Unity coord space)
└── WebXR_VR_Simulator/
    ├── run_vr_simulator.py                    # Zero-dependency HTTP(:8090)/HTTPS(:8444) + Job ID Auth server
    ├── certs/                                 # (gitignored) Auto-generated OpenSSL cert.pem & key.pem
    ├── users.json                             # (gitignored) Persistent PBKDF2 staff registry
    └── static/
        ├── vr.html                            # Auth gate UI + In-Sim HUD + Enter VR button
        ├── vr-app.js                          # Complete Three.js WebXR cleanroom, robot, remote, Dr. Aina, sequencer
        └── vr-assets/
            ├── vendor/three.module.min.js     # Vendored Three.js ES module (670 KB, offline-safe)
            ├── textures/                      # Mirrored decals, joint1..7.png, environment graphics
            └── meshes/
                ├── mycobot_pack.bin           # 3.65 MB interleaved Float32/Uint32 binary mesh pack
                └── mycobot_pack.json          # Byte-offset manifest for all 15 robot/gripper meshes
```

## 2.3 Toolchain, Unity Packages & Runtime Versions

| Component | Exact Version / Setting | Source |
|---|---|---|
| Unity Editor | `6000.6.11f1` (Unity 6.6, rev `34837772f4f8`) | `ProjectSettings/ProjectVersion.txt` |
| Universal Render Pipeline | `com.unity.render-pipelines.universal` `17.6.0` | `Packages/manifest.json` |
| Input System | `com.unity.inputsystem` `1.20.1` | `Packages/manifest.json` |
| XR Plug-in Management | `com.unity.xr.management` `4.7.0` | `Packages/manifest.json` |
| OpenXR Plugin | `com.unity.xr.openxr` `1.18.0` | `Packages/manifest.json` |
| Meta OpenXR | `com.unity.xr.meta-openxr` `2.6.1` | `Packages/manifest.json` |
| UGUI | `com.unity.ugui` `2.6.0` | `Packages/manifest.json` |
| IDE Packages | Rider `3.1.0`, Visual Studio `2.0.28` | `Packages/manifest.json` |
| Android App ID | `com.usm.cortexmaker.thedilutionvr` | `ProjectSettings/ProjectSettings.asset` |
| Android Backend / ABI / API | IL2CPP / ARM64 / Min API 29 / Target Auto | `TheDilutionVRSetup.cs` |
| Android Graphics APIs | Vulkan (primary), OpenGLES3 (fallback) | `TheDilutionVRSetup.cs` |
| Color Space | Linear (`m_ActiveColorSpace: 1`) | `ProjectSettings/ProjectSettings.asset` |
| WebXR Engine | Vendored `three.module.min.js` (ES module, ACESFilmic, SRGB, `local-floor`) | `WebXR_VR_Simulator/static/` |
| WebXR Launcher | Python 3.10+ stdlib only (`ThreadingHTTPServer`, `ssl`, `hashlib.pbkdf2_hmac`) + OpenSSL CLI | `WebXR_VR_Simulator/run_vr_simulator.py` |

---

# PART III: Robotics Kinematics, URDF & Coordinate System Specification

## 3.1 Tri-Space Coordinate System Contract (ROS 2 ↔ Unity ↔ Three.js)

Getting coordinate conversions right is the #1 source of bugs in robotic digital twins. Keep this reference table pinned:

| Property | ROS 2 URDF (Source) | Unity 6.6 (`UrdfMath.cs`) | Three.js WebXR (`vr-app.js`) |
|---|---|---|---|
| **Handedness** | Right-Handed (FLU) | Left-Handed (RUF) | Right-Handed (RUB) |
| **Axes** | `+X` Fwd, `+Y` Left, `+Z` Up | `+X` Right, `+Y` Up, `+Z` Fwd | `+X` Right, `+Y` Up, `+Z` Toward Viewer |
| **Position Mapping** | `(x, y, z)` | `(-y, z, x)` | `(y, z, x)` |
| **Mapping Determinant** | `+1` | `-1` (improper reflection → flips rotation sign) | `+1` (cyclic permutation in `SO(3)`) |
| **URDF RPY → Quat** | Hamilton `qz(y)*qy(p)*qx(r)` = `(qx, qy, qz, qw)` | `(qy, -qz, -qx, qw).normalized` | `(qy, qz, qx, qw).normalize()` |
| **Revolute Joint `+θ` about ROS `+Z`** | `+θ` around `(0, 0, 1)` | `AngleAxis(-θ_deg, (0, 1, 0))` | `setFromAxisAngle((0, 1, 0), +θ_rad)` |
| **Inverse TCP Mapping (→ ROS mm)** | `(x, y, z) * 1000` | `(localPos.z, -localPos.x, localPos.y) * 1000` | `(localPos.z, localPos.x, localPos.y) * 1000` |
| **Machine Front Direction** | N/A | **`-Z`** (Operator stands at `Z = -1.18m`, looks `+Z`) | **`+Z`** (Operator stands at `Z = +1.18m`, looks `-Z`) |
| **Robot Root Placement** | Base origin | `pos = (-0.085, 0.1025, +0.16)`, `rot = Euler(0, 180, 0)` | `pos = (-0.085, 0.1025, -0.16)`, `rot = identity` |
| **Walkthrough Position (`2.4×`)** | N/A | `(0, 0, +0.45)` in VRSetup (`+0.35` default field) | `(0, 0, -0.45)` |

> **Important Note on `g_base` Floor Snap in Unity**: After instantiating all links, `TheDilutionSceneBuilder.BuildMyCobot280Pi()` measures `gBaseVisual` renderer world bounds and adjusts `robotRoot.localPosition.y` by `deltaY = 0.0725f - baseBounds.min.y` so the dark base sits flush on top of `BlueDeck_Center` (`Y = 0.065 + 0.015/2 = 0.0725m`).

## 3.2 myCobot 280 Pi + 6-Linkage Adaptive Gripper Kinematic Chain

Derived directly from `Assets/TheDilution/URDF/mycobot_280_pi/mycobot_280_pi_adaptive_gripper.urdf` and mirrored identically in `TheDilutionSceneBuilder.cs` (L835–943) and `vr-app.js` (L1138–1198):

### Manipulator Chain (Base → Flange)

| # | Joint Name (URDF) | Type | Parent → Child Link | Joint Origin `xyz` (ROS m) | Joint Origin `rpy` (ROS rad) | Visual Mesh | Visual Offset `xyz` / `rpy` (ROS) | Hardware Limit (Controller) | URDF Limit (rad) |
|---|---|---|---|---|---|---|---|---|---|
| 0 | *(root)* | — | `robotRoot` → `g_base` | `0, 0, 0` | `0, 0, 0` | `G_base` | `(0, 0, -0.03)` / `(0, 0, 1.5708)` | Fixed | — |
| 0b | `g_base_to_joint1` | Fixed | `g_base` → `joint1` | `0, 0, 0` | `0, 0, 0` | `joint1_pi` | `(0, 0, 0)` / `(0, 0, 0)` | Fixed | — |
| **J1** | `joint2_to_joint1` | Revolute (`0 0 1`) | `joint1` → `joint2` | `0, 0, 0.13956` | `0, 0, 0` | `joint2` | `(0, 0, -0.06096)` / `(0, 0, -1.5708)` | **±165°** | ±2.9321 (±168°) |
| **J2** | `joint3_to_joint2` | Revolute (`0 0 1`) | `joint2` → `joint3` | `0, 0, -0.001` | `0, 1.5708, -1.5708` | `joint3` | `(0, 0, 0.03256)` / `(0, -1.5708, 0)` | **±135°** | ±2.4434 (±140°) |
| **J3** | `joint4_to_joint3` | Revolute (`0 0 1`) | `joint3` → `joint4` | `-0.1104, 0, 0` | `0, 0, 0` | `joint4` | `(0, 0, 0.03056)` / `(0, -1.5708, 0)` | **±150°** | ±2.6179 (±150°) |
| **J4** | `joint5_to_joint4` | Revolute (`0 0 1`) | `joint4` → `joint5` | `-0.096, 0, 0.06462` | `0, 0, -1.5708` | `joint5` | `(0, -0.001, -0.0345)` / `(0, -1.5708, 1.5708)` | **±145°** | ±2.6179 (±150°) |
| **J5** | `joint6_to_joint5` | Revolute (`0 0 1`) | `joint5` → `joint6` | `0, -0.07318, -0.001` | `1.5708, -1.5708, 0` | `joint6` | `(0, 0, -0.038)` / `(0, 0, 0)` | **±165°** | -2.7052..+2.7925 |
| **J6** | `joint6output_to_joint6` | Revolute (`0 0 1`) | `joint6` → `joint6_flange` | `0, 0.0456, 0` | `-1.5708, 0, 0` | `joint7` | `(0, 0, -0.012)` / `(0, 0, 0)` | **±175°** | ±3.14159 (±180°) |

### Adaptive Parallel Gripper Chain (`joint6_flange` → 6 Mimic Linkages + TCP)

- **Mount**: Fixed joint `joint6output_to_gripper_base` at ROS `xyz=(0, 0, 0.034)`, `rpy=(1.579, 0, 0)`; visual `gripper_base` at `(0, 0, -0.012)`.
- **Master Control Mapping**: Normalized value `value ∈ [0, 100]` (`0 = Closed`, `48–50 = Gripping Vial`, `100 = Open`) linearly interpolates `masterRad = Lerp(-0.70, +0.14, value / 100)` (safe margin inside URDF `[-0.74, +0.15]`).
- **TCP & Carried Vial**: Attached to `gripper_base` at ROS `(0, 0.055, 0)`.

| Linkage Joint Name | Parent → Child | Origin `xyz` (ROS m) | Visual Offset `xyz` (ROS m) | Mimic Multiplier (`* masterRad`) |
|---|---|---|---|---|
| `gripper_controller` (master) | `gripper_base` → `gripper_left3` | `-0.012, 0.005, 0` | `+0.012, +0.0025, -0.012` | **`+1.0`** |
| `gripper_base_to_gripper_left2` | `gripper_base` → `gripper_left2` | `-0.005, 0.027, 0` | `+0.005, -0.0195, -0.012` | **`+1.0`** |
| `gripper_left3_to_gripper_left1` | `gripper_left3` → `gripper_left1` | `-0.027, 0.016, 0` | `+0.039, -0.0133, -0.012` | **`-1.0`** |
| `gripper_base_to_gripper_right3` | `gripper_base` → `gripper_right3` | `+0.012, 0.005, 0` | `-0.012, +0.0025, -0.012` | **`-1.0`** |
| `gripper_base_to_gripper_right2` | `gripper_base` → `gripper_right2` | `+0.005, 0.027, 0` | `-0.005, -0.0195, -0.012` | **`-1.0`** |
| `gripper_right3_to_gripper_right1` | `gripper_right3` → `gripper_right1` | `+0.027, 0.016, 0` | `-0.039, -0.0133, -0.012` | **`+1.0`** |

## 3.3 Mesh Asset Pipelines (Unity OBJ vs WebXR Packed Binary)

1. **Unity Pipeline (`Assets/TheDilution/URDF/Meshes_OBJ/*.obj`)**:
   - Pre-converted metric `.obj` meshes already baked into Unity coordinates (`meshAlign = Quaternion.identity`).
   - Automatically configured on import by `MyCobotModelPostprocessor.cs`: `useFileUnits = true`, `globalScale = 1.0f`, `indexFormat = Auto`, `meshCompression = Medium`, `isReadable = true`, `materialImportMode = None` (for `.obj`), cameras/lights/animations stripped.
   - Materials assigned procedurally: `MyCobot_GBase`, `MyCobot_GripperDark`, `MyCobot_GripperWhite`, and `MyCobot_Link1..7` textured with `joint1.png..joint7.png`.
   - Note: Original Collada `.dae` files (plus `camera_flange.dae`, `pump_box.dae`, `pump_head.dae`) are also archived in `Assets/TheDilution/URDF/mycobot_280_pi/` for future end-effector swaps.
2. **WebXR Pipeline (`WebXR_VR_Simulator/static/vr-assets/meshes/mycobot_pack.bin` + `.json`)**:
   - Single binary blob (**3,654,764 bytes** / 3.49 MiB) containing all 15 meshes (`G_base`, `joint1_pi`, `joint2..7`, `gripper_base`, `gripper_left1..3`, `gripper_right1..3`) with zero runtime OBJ/Collada parser overhead.
   - Each JSON entry provides exact byte offsets and lengths for `Float32Array` (`posOffset/posBytes`, `normOffset/normBytes`, `uvOffset/uvBytes`) and `Uint32Array` (`idxOffset/idxBytes`) sliced directly out of one `ArrayBuffer` into `THREE.BufferGeometry`.
   - Total robot geometry: **82,873 vertices / 252,987 indices (~84,329 triangles)**.

## 3.4 Compounding Dilution State Machine, Waypoints & 24-Step Timeline

### Run States

| State (Unity `RunState` / WebXR `machineMode`) | Behavior | Tower Light (Auto) |
|---|---|---|
| `Standby` / `'STANDBY'` | Default startup state. Arm parked at `P_HOME`, gripper `100` (open), `shelfVial` visible, `deliveredVial` hidden. Waits for authenticated operator Remote `START`. | `GreenSolid` |
| `Running` / `'RUNNING'` | Advances `_stepTime` / `stepElapsed` across 24 steps (~37.6 s total at `1.0x`). Executes single operator-requested batch (NO infinite auto-loop). | `AmberBlink` (during active motion), `GreenSolid` (on `newBatch` / `deliveredVisible`) |
| `Paused` / `'PAUSED'` | Freezes timeline cursor, hides all pour streams, holds current joint targets. Resumes on Remote `START`. | `GreenSolid` (WebXR) / `Idle` -> `GreenSolid` |
| `Completed` / `'COMPLETE'` | Reached at end of Step 24. Arm returns to `P_HOME`, `deliveredVial` remains visible on front deck. Next Remote `START` increments `BatchCount` and starts a fresh vial. | `GreenSolid` |
| **Hazard Override** (`E-Stop` or `RoofInterlockOpen`) | Immediately halts timeline progression, hides pour streams, blocks motion until cleared or Remote `HOME`/Reset pressed. | `RedBlink` |

### 14 IK-Solved Joint Waypoints (Degrees `[J1, J2, J3, J4, J5, J6]`)

Identical across `AutonomousDilutionController.cs` (L67–80) and `vr-app.js` (L1455–1470):

| Pose Key | J1 (°) | J2 (°) | J3 (°) | J4 (°) | J5 (°) | J6 (°) | Purpose |
|---|---:|---:|---:|---:|---:|---:|---|
| `HOME` | `0.0` | `0.0` | `0.0` | `0.0` | `0.0` | `-129.0` | Upright standby home pose |
| `PICKUP_APPROACH` | `43.9` | `-94.8` | `97.1` | `140.0` | `-23.4` | `-37.7` | Approach empty vial on left blue shelf |
| `PICKUP_GRIP` | `11.2` | `-111.1` | `68.2` | `140.0` | `-10.1` | `7.6` | Surround vial on pickup shelf (`(-0.251, 0.253, ±0.027)`) |
| `PICKUP_LIFT` | `20.8` | `-81.5` | `57.5` | `116.8` | `-11.0` | `-1.2` | Clear shelf vertically after gripping (`grip=48`) |
| `TRANSIT_MID` | `75.4` | `-66.4` | `109.6` | `52.7` | `62.5` | `9.5` | Safe center-chamber sweep toward compounding bay |
| `NOZZLE_1_LIFT` | `101.4` | `-90.3` | `66.8` | `95.2` | `47.7` | `-14.2` | Hover above Nozzle 1 / Load Cell 1 (Front) |
| `NOZZLE_1_FILL` | `95.8` | `-112.1` | `71.7` | `115.4` | `54.0` | `-4.2` | Seated under Nozzle 1 (Reagent A, `X=0.132, Z=±0.062`) |
| `NOZZLE_2_LIFT` | `113.5` | `-91.1` | `68.9` | `111.9` | `76.6` | `-0.7` | Hover above Nozzle 2 / Load Cell 2 (Middle) |
| `NOZZLE_2_FILL` | `100.2` | `-111.0` | `67.8` | `130.0` | `97.4` | `8.1` | Seated under Nozzle 2 (Diluent B, `X=0.130, Z=±0.176`) |
| `NOZZLE_3_LIFT` | `135.6` | `-81.7` | `37.2` | `132.3` | `79.3` | `-4.5` | Hover above Nozzle 3 / Load Cell 3 (Back) |
| `NOZZLE_3_FILL` | `125.6` | `-99.5` | `34.2` | `140.0` | `99.5` | `-14.2` | Seated under Nozzle 3 (Buffer C, `X=0.128, Z=±0.282`) |
| `MIX_HOLD` | `52.4` | `-67.4` | `94.0` | `76.9` | `76.9` | `17.7` | Mid-chamber mixing zone (`J6 ±44°`, `J5 ±10°` sinusoidal swirl) |
| `DELIVER_LIFT` | `21.0` | `-86.9` | `55.0` | `107.9` | `49.8` | `-11.5` | Approach front pickup deck |
| `DELIVER_PLACE` | `19.0` | `-108.5` | `59.6` | `128.3` | `49.0` | `-1.4` | Seat finished vial (`(-0.136, 0.266, ±0.083)`) & release |

### Complete 24-Step Batch Timeline (Total Duration: 37.6 s)

| # | Stage | Dur (s) | Pose | Grip | Hold | Pour | Fill % | Color (Hex) | Special Flag / Math |
|---:|---|---:|---|---:|:---:|---:|---|---|---|
| 1 | 1/6 New Vial | 1.5 | `HOME` | 100 | No | — | 0 → 0 | `#38bdf8` | `newBatch`: resets delivered flag |
| 2 | 1/6 Approach | 1.8 | `PICKUP_APPROACH` | 100 | No | — | 0 → 0 | `#38bdf8` | — |
| 3 | 1/6 Engage | 1.3 | `PICKUP_GRIP` | 100 | No | — | 0 → 0 | `#38bdf8` | — |
| 4 | 1/6 Grip | 0.9 | `PICKUP_GRIP` | 48 | **Yes** | — | 0 → 0 | `#38bdf8` | `shelfVial` hidden, `carriedVial` shown |
| 5 | 2/6 Lift | 1.3 | `PICKUP_LIFT` | 48 | Yes | — | 0 → 0 | `#38bdf8` | — |
| 6 | 2/6 Transit | 1.4 | `TRANSIT_MID` | 48 | Yes | — | 0 → 0 | `#38bdf8` | — |
| 7 | 2/6 Align LC1 | 1.3 | `NOZZLE_1_LIFT` | 48 | Yes | — | 0 → 0 | `#38bdf8` | — |
| 8 | 2/6 Seat LC1 | 1.1 | `NOZZLE_1_FILL` | 48 | Yes | — | 0 → 0 | `#38bdf8` | — |
| 9 | 2/6 **Pour Reagent A** | 2.6 | `NOZZLE_1_FILL` | 48 | Yes | **0** | **0 → 30%** | `#38bdf8` | Stream 0 active |
| 10 | 3/6 Lift LC1 | 1.1 | `NOZZLE_1_LIFT` | 48 | Yes | — | 30 → 30 | `#38bdf8` | — |
| 11 | 3/6 Align LC2 | 1.2 | `NOZZLE_2_LIFT` | 48 | Yes | — | 30 → 30 | `#38bdf8` | — |
| 12 | 3/6 Seat LC2 | 1.0 | `NOZZLE_2_FILL` | 48 | Yes | — | 30 → 30 | `#38bdf8` | — |
| 13 | 3/6 **Pour Diluent B** | 2.6 | `NOZZLE_2_FILL` | 48 | Yes | **1** | **30 → 60%** | `#22d3ee` | Stream 1 active |
| 14 | 4/6 Lift LC2 | 1.1 | `NOZZLE_2_LIFT` | 48 | Yes | — | 60 → 60 | `#22d3ee` | — |
| 15 | 4/6 Align LC3 | 1.2 | `NOZZLE_3_LIFT` | 48 | Yes | — | 60 → 60 | `#22d3ee` | — |
| 16 | 4/6 Seat LC3 | 1.0 | `NOZZLE_3_FILL` | 48 | Yes | — | 60 → 60 | `#22d3ee` | — |
| 17 | 4/6 **Pour Buffer C** | 2.6 | `NOZZLE_3_FILL` | 48 | Yes | **2** | **60 → 85%** | `#10b981` | Stream 2 active |
| 18 | 5/6 Mix Pos | 1.4 | `MIX_HOLD` | 48 | Yes | — | 85 → 85 | `#10b981` | — |
| 19 | 5/6 **Mix / Swirl** | 4.4 | `MIX_HOLD` | 48 | Yes | — | 85 → 85 | `#06b6d4` | `J6 += sin(p·8π)·44°`, `J5 += cos(p·4π)·10°` |
| 20 | 6/6 To Delivery | 1.5 | `DELIVER_LIFT` | 48 | Yes | — | 85 → 85 | `#06b6d4` | — |
| 21 | 6/6 Place Vial | 1.3 | `DELIVER_PLACE` | 48 | Yes | — | 85 → 85 | `#06b6d4` | — |
| 22 | 6/6 **Delivered** | 1.0 | `DELIVER_PLACE` | 100 | No | — | 85 → 85 | `#06b6d4` | Lights tray slot `_nextTraySlot` (wraps 1..6, clears 2..6 on rollover) |
| 23 | Complete Retract | 1.4 | `DELIVER_LIFT` | 100 | No | — | 85 → 85 | `#06b6d4` | `deliveredVisible = true` |
| 24 | Batch Ready | 2.2 | `HOME` | 100 | No | — | 85 → 85 | `#06b6d4` | Transitions to `Completed` / `'COMPLETE'` |

---

# PART IV: Complete Codebase & Interface Reference

## 4.1 Unity Core Runtime Scripts (`Assets/TheDilution/Scripts/`)

| File | Namespace & Class | Key Public API & Responsibilities |
|---|---|---|
| `UrdfMath.cs` | `TheDilution.UrdfMath` | Static math utilities: `PosRosToUnity`, `AxisRosToUnity`, `RpyRosToUnity`, `JointAngleRosToUnity`. |
| `MyCobot280PiController.cs` | `TheDilution.MyCobot280PiController` | Exponentially smoothed 6-DOF + 6-mimic-joint gripper kinematics (`jointSmoothSpeed=12`, `gripperSmoothSpeed=10`). Methods: `CaptureZeroRotationsIfUnset()`, `SetTargetAngles(float[], bool immediate)`, `SetGripperValue(float, bool immediate)`, `SetHoldingVial(bool)`, `GetTcpPositionMm()`. |
| `AutonomousDilutionController.cs` | `TheDilution.AutonomousDilutionController` | 24-step compounding state machine (`RunState`: `Standby`, `Running`, `Paused`, `Completed`). Methods: `RemoteStartOrResume()`, `RemotePause()`, `RemoteResetToStandby()`. Properties: `CurrentState`, `BatchCount`, `CurrentStageTitle`, `CurrentStageDetail`, `CurrentFillPct`, `IsRunning`. |
| `TheDilutionMachineController.cs` | `TheDilution.TheDilutionMachineController` | Controls 6-slot tray (`TraySlotVisual[6]`), E-Stop mushroom cap (`Y: 0.032 ↔ 0.021`), roof interlock linear actuator rod (`Z: 0.21 ↔ 0.29`) + LED, and 3 mixing-cup liquid wave ripples. Methods: `SetEmergencyStop(bool)`, `SetRoofInterlock(bool)`, `SetDeliveryPhase(string, float)`, `UpdateSlot(int, bool, bool, string)`, `RefreshAllSlotVisuals()`. |
| `TowerLightController.cs` | `TheDilution.TowerLightController` | Controls Green/Amber/Red stack segments + `statusHaloLight` via `MaterialPropertyBlock`. Modes (`SignalMode`): `Auto`, `Off`, `GreenSolid`, `AmberSolid`, `AmberBlink`, `RedSolid`, `RedBlink`, `AllOn` (blink freq `2.2 Hz`, emission `2.6x`). Automatic priority: `(E-Stop ∨ RoofOpen ∨ ERROR) → RedBlink` > `(Running ∨ PREPARING/PICKING/PLACING/SWEEPING) → AmberBlink` > `(!Connected) → AmberSolid` > `GreenSolid`. |
| `DigitalTwinWebBridge.cs` | `TheDilution.DigitalTwinWebBridge` | Bidirectional JS↔Unity WebGL bridge + Editor HTTP poller (`http://localhost:8000/api/status` every `0.25s`). See Section 4.4 for complete contract. |
| `OrbitCameraController.cs` | `TheDilution.OrbitCameraController` | Smooth damped orbit/pan/zoom camera (`InputSystem` + legacy fallback). 6 presets (`"iso"`/`"reset"`, `"top"`, `"front"`, `"side"`, `"robot"`, `"tray"`), `"dark"`/`"light"` backdrop theme switcher, left-click raycast (<8 px drag threshold) emitting `OnInteractiveObjectClicked(string actionId)`. |
| `DigitalTwinInteractable.cs` | `TheDilution.DigitalTwinInteractable` | Lightweight collider tag holding `public string actionId`. |

## 4.2 Unity VR Subsystem Scripts (`Assets/TheDilution/Scripts/VR/`)

| File | Namespace & Class | Key Public API & Responsibilities |
|---|---|---|
| `MetaQuestVRRigController.cs` | `TheDilution.VR.MetaQuestVRRigController` | OpenXR player rig: sets `TrackingOriginModeFlags.Floor`, auto-detects active `XRDisplaySubsystem` (elevates `cameraOffset` to `1.55m` for Editor desktop preview when no HMD active). Left stick walk (`1.65 m/s`, clamped `X[-5.8,5.8], Z[-5.8,2.2]`), right stick 30° snap-turn around head & eye-height (`[-0.55,+0.75]m`), dual hand lasers (`laserMaxDistance=5.0m`), central `HandleVRInteraction(string actionId)` dispatcher with auth gate, `ToggleScale()`, `ResetPosition()`. |
| `VRJobAuthManager.cs` | `TheDilution.VR.VRJobAuthManager` | 3D laser-clickable Access Terminal. Persists `StaffDatabase` JSON to `Application.persistentDataPath/thedilution_vr_users.json` with 16-byte random salt + SHA-256 PIN hash. Seeds `PHARM-001` / PIN `1234` (`Pharmacist`). Smoothly lerps terminal from locked front position `(0, 1.38, -0.62)` to side-docked `(-1.38, 1.44, 0.35), yaw 36°` upon login. Methods: `HandleTerminalAction(string)`, `SignOut()`, `NotifyAuthRequired()`. Event: `OnAuthStateChanged(bool)`. |
| `VRClinicalAssistantController.cs` | `TheDilution.VR.VRClinicalAssistantController` | Drives imported `BackRock Studios/LowPoly-Doctor` humanoid `Animator` (`applyRootMotion=false`, `Speed=0`, playback speed `1.15x` running / `0.92x` idle) or procedural fallback transforms (`upperBody`, `headTransform`, `rightArmTransform`). Updates floating 3D guidance board reactively from auth/E-Stop/dilution state + 4 clickable `ClinicalTips` (8s display override via `CycleTip()`). |
| `VRRemoteControlController.cs` | `TheDilution.VR.VRRemoteControlController` | 3D tilted wireless remote (`START`, `PAUSE`, `HOME`, `STOP` tactile button depression `-0.009m` for `0.24s` via `PulseStart/Pause/Reset/Estop()`). Auto-lerps between workbench `(0.66, 0.895, -0.34)` and floor pedestal `(1.18, 0.895, -0.85)` when `VRScaleSwitcher.IsWalkthroughMode` toggles. Drives live 3D `TextMesh` OLED status readout. |
| `VRScaleSwitcher.cs` | `TheDilution.VR.VRScaleSwitcher` | Exponentially transitions `machineRoot` scale & position between `1.0x @ (0, 0.88, 0)` (workbench active) and `2.40x @ (0, 0, 0.45)` (workbench hidden), scaling `chamberInteriorLight` (`1.45 * scale`) and `towerHaloLight` (`0.65 * scale`). Methods: `ToggleScaleMode()`, `SetWalkthroughMode(bool)`, `ApplyImmediate(bool)`. |

## 4.3 Unity Editor Automation & Publishing Tools (`Assets/TheDilution/Editor/`)

| Menu Item | C# Entry Point (Headless `-executeMethod` Ready) | What It Does |
|---|---|---|
| `TheDilution → Build Complete Digital Twin Scene` | `TheDilution.Editor.TheDilutionSceneBuilder.BuildSceneBatch` | Builds `Assets/Scenes/TheDilutionDigitalTwin.unity` at `2.40x` scale with cleanroom lab, enclosure, decals, myCobot 280 Pi, `OrbitCameraController`, `DigitalTwinBridge`. |
| `TheDilution → Build & Publish WebGL to Dashboard` | `TheDilution.Editor.TheDilutionWebGLPublisher.BuildAndPublishBatch` | Configures uncompressed WebGL (`TheDilutionTwin`), builds to `DefaultDashboardOutputDir`, writes `twin-manifest.json`. |
| `TheDilution → Build WebGL to Custom Folder...` | `TheDilutionWebGLPublisher.BuildToCustomFolderMenu` | Interactive folder picker for custom WebGL publish path. |
| `TheDilution → VR (Meta Quest) → 1. Build VR Inspection Scene` | `TheDilution.Editor.TheDilutionVRSetup.BuildVRSceneBatch` | Builds `Assets/Scenes/TheDilutionDigitalTwin_VR.unity` at true `1:1` floor-origin scale with expanded medical lab, `Lowpoly_Doctor` (auto-converted to URP + normalized to `1.72m`), 3D Job Auth Terminal, 3D Wireless Remote, `VRScaleSwitcher`, and OpenXR `XR_Origin_MetaQuest`. |
| `TheDilution → VR (Meta Quest) → 2. Configure OpenXR & Meta Quest Settings` | `TheDilutionVRSetup.ConfigureQuestSettings` | Configures Android IL2CPP ARM64, API 29+, Vulkan/GLES3, Linear color space, and auto-assigns `OpenXRLoader` via reflection. |
| `TheDilution → VR (Meta Quest) → 3. Build Meta Quest APK (for MQDH)` | `TheDilutionVRSetup.BuildQuestApk` | Builds `Builds/Quest/TheDilution_VR_Quest.apk` ready for Meta Quest Developer Hub sideloading. |

## 4.4 WebGL JavaScript ↔ Unity Bridge Contract

- **Target GameObject Name**: `DigitalTwinBridge` (exact case-sensitive string).
- **WebGL Keyboard Isolation**: `WebGLInput.captureAllKeyboardInput = false` in `Awake()` so host Dashboard shortcuts (`W/A/S/D`, `Space`, `Esc`) and text inputs continue working.

### Inbound: Dashboard JS → Unity (`unityInstance.SendMessage('DigitalTwinBridge', method, arg)`)

| Method | Expected `arg` Format | Effect |
|---|---|---|
| `ApplyDashboardState` | JSON string matching `DashboardStateDto` (below) | Full snapshot sync of joints, gripper, roof interlock, E-Stop, 6 tray slots, delivery phase, and tower light. |
| `SetJointAngles` | `'{"angles":[j1,j2,j3,j4,j5,j6]}'` **or** CSV `'0,0,0,0,0,-129'` | Fast low-latency joint slider/jog update. |
| `SetGripper` | Float string `'0'`..`'100'` | Updates adaptive gripper target opening. |
| `SetTowerLight` | `'auto' \| 'off' \| 'green' \| 'amber' \| 'amber_blink' \| 'red' \| 'red_blink' \| 'all'` | Switches Tower Light mode (anything except `'auto'` sets `manualOverride = true`). |
| `SetRoofInterlock` | `'OPEN'` or `'CLOSED'` | Moves upper-left linear actuator rod & updates interlock LED. |
| `SetEmergencyStop` | `'true'`/`'1'` or `'false'`/`'0'` | Depresses/releases E-Stop cap; forces `red_blink` when active. |
| `SetCameraPreset` | `'iso' \| 'reset' \| 'top' \| 'front' \| 'side' \| 'robot' \| 'tray'` | Smoothly animates `OrbitCameraController` to preset viewpoint. |
| `SetTheme` | `'dark'` or `'light'` | Updates camera clear color and floor tint. |

**`DashboardStateDto` JSON Contract** (matches FastAPI `GET /api/status`):
```json
{
  "connected": true,
  "simulation_mode": false,
  "angles": [0.0, 0.0, 0.0, 0.0, 0.0, -129.0],
  "gripper_value": 100.0,
  "roof_interlock": "CLOSED",
  "tower_light": "auto",
  "estop_active": false,
  "tray": [
    { "id": 1, "status": "READY", "medicine": "Cefazolin 1g", "led": true }
  ],
  "delivery": {
    "status": "IDLE",
    "current_step_text": "Standby",
    "running": false
  }
}
```

### Outbound: Unity → Dashboard JS (`Assets/Plugins/WebGL/TheDilutionBridge.jslib`)

| JS Global Callback | Arguments | Trigger |
|---|---|---|
| `window.onUnityDigitalTwinReady()` | *(none)* | Fired once in `DigitalTwinWebBridge.Start()` when WebGL scene finishes booting. |
| `window.onUnityDigitalTwinEvent(eventType, payload)` | `("estop", "1")`, `("collect_slot", "1".."6")`, `("tower_light", modeStr)` | Fired when user clicks a 3D `DigitalTwinInteractable` collider inside the WebGL viewport. |

### WebGL Publish Manifest (`twin-manifest.json`)
Generated by `TheDilutionWebGLPublisher.WriteDashboardManifest()` in `<outputDir>/twin-manifest.json` containing `builtAt`, `unityVersion`, `loaderUrl`, `dataUrl`, `frameworkUrl`, `codeUrl`, `productName`, `companyName`, `productVersion`.

## 4.5 Standalone WebXR Server & Client Reference (`WebXR_VR_Simulator/`)

### Server (`run_vr_simulator.py`)
- **CLI Flags**: `--host` (default `0.0.0.0`), `--http-port` (default **`8090`**), `--https-port` (default **`8444`**). Auto-scans `+0..+24` if port is occupied.
- **TLS Auto-Provisioning**: Searches `PATH` and Git for Windows OpenSSL paths to generate a 365-day RSA-2048 self-signed X.509 cert (`certs/cert.pem`, `certs/key.pem`) with SAN `DNS:localhost,IP:127.0.0.1,IP:<LAN_IP>`.
- **Auth Crypto & Persistence**: `PBKDF2-HMAC-SHA256` (100,000 iterations, 16-byte random hex salt, constant-time `hmac.compare_digest`), persisted in `WebXR_VR_Simulator/users.json` (gitignored). Seeds `PHARM-001` (`Dr. Sarah Lin`, `Pharmacist`, PIN `1234`). Job ID regex: `^[A-Z0-9][A-Z0-9_-]{2,23}$`; valid roles: `Pharmacist`, `Doctor`, `Nurse`, `Lab Technician`; PIN length `4–32`.
- **Cache Control**: Sets `Cache-Control: no-cache` on all responses for rapid Quest 3 iteration.

### REST Endpoints (`run_vr_simulator.py`)

| Method | Route | Request Body / Headers | Response |
|---|---|---|---|
| `GET` | `/`, `/vr`, `/vr/` | — | Serves `static/vr.html` |
| `GET` | `/api/auth/me` | `Authorization: Bearer <token>` | `200 {"authenticated": bool, "user": {...}\|null}` |
| `POST` | `/api/auth/register` | `{"job_id", "full_name", "role", "pin"}` | `201 {"success": true, "token", "user"}` / `400` / `409` |
| `POST` | `/api/auth/login` | `{"job_id", "pin"}` | `200 {"success": true, "token", "user"}` / `400` / `401` |
| `POST` | `/api/auth/logout` | `Authorization: Bearer <token>` | `200 {"success": true}` |
| `GET` | `/api/status` | — | `503 {"error": "Standalone VR mode ..."}` (stub for future Dashboard proxy) |
| `POST` | `/api/stop` | — | `200 {"status": "stopped_standalone"}` (triggered on E-Stop click) |

### WebXR Client (`static/vr-app.js` + `static/vr.html`)
- **Features Beyond Current Unity VR**:
  - Live `CanvasTexture` **Top Status Banner** mounted on `TopHousingBox` front face (`768×176` progress bar + fill % + batch #).
  - **5×5 Wrist LED Matrix** on `J5` (green active, cyan standby, red E-Stop).
  - Fully wired **3 Animated Pouring Streams** (`pourStreams[0..2]`, pulsing radius `0.85 + 0.25*sin(28t)`), **Shelf Vial**, **Carried Rising-Liquid Vial**, and **Delivered Vial**.
  - IK-aligned **Dispensing Nozzles directly above Load Cells** (`X ≈ 0.130`, Three.js `Z = [-0.062, -0.176, -0.282]`).
- **Quest 3 WebXR Gamepad Mapping**:
  - Thumbsticks: `axes[2], axes[3]` (fallback `axes[0], axes[1]`).
  - Grip = `buttons[1]` (START/PAUSE), A/X = `buttons[4]` (Scale `1:1 ↔ 2.4×`), B/Y = `buttons[5]` (Reset view), Trigger = `selectstart` event (laser click).

## 4.6 Global `actionId` Interaction Registry

Every clickable 3D object across Unity WebGL, Unity VR, and Three.js WebXR dispatches one of these canonical `actionId` strings:

| `actionId` | Unity WebGL | Unity VR | WebXR | Auth Gated? | Behavior |
|---|:---:|:---:|:---:|:---:|---|
| `auth:mode_login` | — | Yes | *(DOM)* | No | Switch 3D keypad to Login mode |
| `auth:mode_register` | — | Yes | *(DOM)* | No | Switch 3D keypad to Register mode |
| `auth:prefix:<PREFIX>` | — | Yes | *(DOM)* | No | Set prefix (`PHARM-`, `DR-`, `NURSE-`, `TECH-`) |
| `auth:field_id` / `auth:field_pin` | — | Yes | *(DOM)* | No | Focus Job ID digits or PIN buffer |
| `auth:digit:<0-9>` / `auth:clear` | — | Yes | *(DOM)* | No | Append digit / clear active field |
| `auth:demo` / `auth:submit` / `auth:logout` | — | Yes | *(DOM)* | No | Demo login / submit / sign out & reset machine |
| `assistant_guide` | — | Yes | Yes | No (Unity) / Yes (WebXR) | Cycle 4 clinical guidance tips on holo-board |
| `remote_start` | — | Yes | Yes | **Yes** | Start new batch or resume paused batch (clears E-Stop) |
| `remote_pause` | — | Yes | Yes | **Yes** | Pause active compounding batch & hide streams |
| `remote_reset` | — | Yes | Yes | **Yes** | Reset robot to `HOME`, clear E-Stop, enter `Standby` |
| `estop` | Yes | Yes | Yes | **Yes** (VR/WebXR) | Toggle Emergency Stop, halt motion, `RedBlink` Tower Light (+ `POST /api/stop` in WebXR / JS event in WebGL) |
| `tower_cycle` | Yes | Yes | Yes | **Yes** (VR/WebXR) | Cycle industrial Tower Light signal mode |
| `slot:1` .. `slot:6` | Yes | Yes | Yes | **Yes** (VR/WebXR) | WebGL: dispatch `collect_slot`; VR/WebXR: toggle preview vial & slot LED |
| `vr_scale_toggle` | — | *(wired in handler)* | Yes (Controls Card) | **Yes** | Toggle `1:1` benchtop ↔ `2.4×` floor walkthrough scale |

---

# PART V: Enclosure Geometry, Cleanroom Layout, XR Config & Build Cheat Sheet

## 5.1 Physical Machine Metric Coordinate Blueprint

All measurements are **true 1:1 meters** in `TheDilution_DigitalTwin` local space (Unity coordinates shown; **negate `Z`** for Three.js WebXR):

| Subsystem | Dimensions / Bounds (m) | Local Position (Unity `X, Y, Z`) | Notes |
|---|---|---|---|
| **Overall Enclosure** | `0.74 W × 0.58 H × 0.82 D` (L-shaped) | `X[-0.37,+0.37]`, `Y[0,0.58]`, `Z[-0.34,+0.48]` | 2020 T-slot aluminum (`b = 0.022m`) |
| **Upper Main Chamber** | `0.74 W × 0.58 H × 0.56 D` | `Z[-0.08, +0.48]` | Left panels: Clear Acrylic; Back/Right/Roof: White |
| **Front Lower Console** | `0.74 W × 0.22 H × 0.26 D` | `Z[-0.34, -0.08]` | Hosts 6-slot tray, E-Stop, USM front decals |
| **Top Pump Housing Box** | `0.56 × 0.145 × 0.42` | `(0.02, 0.658, +0.21)` | Houses peristaltic pumps & controller electronics |
| **Blue Recessed Robot Bay** | `0.30 × 0.015 × 0.52` | `(-0.08, 0.065, +0.19)` | Top surface `Y = 0.0725m` (~50 cm robot headroom) |
| **Blue Left Electronics Shelf** | `0.14 × 0.018 × 0.52` | `(-0.28, 0.205, +0.19)` | Breadboard, Arduino PCB, blue DHT11 + Pickup Vial |
| **Blue Right Compounding Deck** | `0.30 × 0.018 × 0.46` | `(+0.19, 0.205, +0.22)` | 3 Load Cells (`LC1–LC3`) + 3 Supply/Mixing Cups |
| **myCobot 280 Pi Root** | 1:1 URDF metric | `(-0.085, 0.1025, +0.16)`, `yaw 180°` | Auto-snapped so `G_base.min.y == 0.0725m` |
| **Upper-Left Linear Actuator** | Barrel `0.19m`, Rod `0.15m` | `(-0.315, 0.495, -0.02)` | Rod slides `Z: 0.21` (closed) ↔ `0.29` (open) |
| **Emergency Stop Assembly** | Yellow collar `Ø0.068`, Red cap `Ø0.048` | `(+0.21, 0.226, -0.21)` | Cap `Y: 0.032` (released) ↔ `0.021` (pressed) |
| **6-Slot Smart Pickup Tray** | `0.29 × 0.016 × 0.185` (2 rows × 3 cols) | `(-0.135, 0.226, -0.205)` | Cols `X={-0.092,0,+0.092}`, Rows `Z={+0.042,-0.042}` |
| **Upright Tower Light** | Height `~0.36m` (G bottom, A mid, R top) | `(+0.355, 0.586, -0.03)` | Halo point light at local `Y = 0.30m` |

### VR Cleanroom Room Blueprint (`TheDilutionDigitalTwin_VR.unity`, Floor `Y = 0.00m`)
- **Room Dimensions**: `10.4m W (X ±5.20)` × `3.60m H` × `8.05m D (Z -5.60 to +2.45)`.
- **Stainless 1:1 Workbench**: Top at `Y = 0.88m` (`2.20 × 0.05 × 1.24m`), hides automatically in `2.4×` walkthrough mode.
- **Player Spawn**: `(0, 0, -1.18)` in `1:1` mode, `(0, 0, -2.05)` in `2.4×` mode.
- **VR Job Auth Terminal**: Locked at `(0, 1.38, -0.62)` → Docks to `(-1.38, 1.44, +0.35), yaw 36°`.
- **3D Wireless Remote**: Bench `(0.66, 0.895, -0.34), yaw 18°` → Walkthrough pedestal `(1.18, 0.895, -0.85)`.
- **Clinical Assistant (`Lowpoly_Doctor`, 1.72m)**: `(1.52, 0, -0.28), yaw -125°`.
- **Cleanroom Furnishings**: Class II Biosafety Hood (`X=-4.52, Z=+0.10`), Cold-Chain Pharma Fridge `4.0°C` (`X=-4.58, Z=+1.78`), Biohazard/Sharps/PPE (`X=-4.68..-5.06, Z=-1.45..-2.55`), Clinical Analytical Bench with Centrifuge/Microscope/Balance/EHR PC (`X=+4.52, Z=+0.15`), 4-Tier Supply Rack (`X=+4.62, Z=-2.25`), Procedure Cart & IV Stand (`X=-2.85..-2.12, Z=+1.35..+1.55`), Rear Airlock Doors & Gowning Bench (`Z=-5.50`).

## 5.2 Unity XR / OpenXR / Android PlayerSettings Audit

Verified directly from `Assets/XR/` and `ProjectSettings/ProjectSettings.asset`:

- **XR Plug-in Management Loaders** (`XRGeneralSettingsPerBuildTarget.asset`):
  - `Standalone`: `OpenXRLoader` assigned (`m_InitManagerOnStart: 1`)
  - `Android`: `OpenXRLoader` assigned (`m_InitManagerOnStart: 1`)
  - `WebGL`: No XR loaders (clean separation)
- **Currently Enabled OpenXR Features** (`OpenXR Package Settings.asset`):
  - `MetaQuestFeature Android` (Quest, Quest 2, Quest Pro, Quest 3, Quest 3S enabled)
  - `OpenXRCompositionLayersFeature Android`
  - `OculusTouchControllerProfile Android`
  - ⚠️ **NOTE**: `OculusTouchControllerProfile Standalone` is currently `m_enabled: 0` — enable it in *Project Settings → XR Plug-in Management → OpenXR (Windows tab)* before testing over PC Meta Horizon Link!

## 5.3 Build, Run & Deployment Command Reference

### 1. Run Standalone Wireless Meta Quest 3 WebXR Simulator
```powershell
# Default ports (HTTP 8090 / HTTPS 8444 — avoids FastAPI Dashboard on 8000/8443)
python WebXR_VR_Simulator/run_vr_simulator.py

# Custom ports (e.g., if running without Dashboard on standard 8000/8443)
python WebXR_VR_Simulator/run_vr_simulator.py --http-port 8000 --https-port 8443
```
- **Desktop Preview**: `http://localhost:8090/vr`
- **Meta Quest 3 Browser (same Wi-Fi)**: `https://<YOUR_LAN_IP>:8444/vr` → Tap **Advanced → Proceed** once → Sign in (`PHARM-001` / `1234`) → Tap **ENTER VR (META QUEST 3)**.

### 2. Unity Headless Batchmode Automation (Windows PowerShell)
```powershell
$UNITY = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
$PROJ  = "c:\Users\Makers-USM\Desktop\Unity\TheDilution-VRSimulator\TheDilution-VRSimulator"

# Rebuild Digital Twin (WebGL) Scene
& $UNITY -quit -batchmode -projectPath $PROJ -executeMethod TheDilution.Editor.TheDilutionSceneBuilder.BuildSceneBatch -logFile Logs\build_dt.log

# Rebuild Meta Quest 3 VR Scene
& $UNITY -quit -batchmode -projectPath $PROJ -executeMethod TheDilution.Editor.TheDilutionVRSetup.BuildVRSceneBatch -logFile Logs\build_vr.log

# Build & Publish WebGL Digital Twin to Dashboard
& $UNITY -quit -batchmode -projectPath $PROJ -executeMethod TheDilution.Editor.TheDilutionWebGLPublisher.BuildAndPublishBatch -logFile Logs\build_webgl.log
```

### 3. Sideload Standalone Quest 3 APK via ADB (Alternative to MQDH)
```powershell
# After running Unity menu: TheDilution -> VR (Meta Quest) -> 3. Build Meta Quest APK (for MQDH)
adb devices
adb install -r Builds\Quest\TheDilution_VR_Quest.apk
adb shell am start -n com.usm.cortexmaker.thedilutionvr/com.unity3d.player.UnityPlayerGameActivity
```

## 5.4 Input & Controls Matrix (All 5 Modes)

| Action | Quest 3 OpenXR (Unity VR) | Quest 3 Browser (WebXR) | Unity VR Desktop Fallback | WebXR Desktop Preview | Unity WebGL Digital Twin |
|---|---|---|---|---|---|
| **Move / Walk** | Left Thumbstick | Left Thumbstick | `W/A/S/D` | `W/S` (Zoom), `A/D` (Yaw) | Right/Middle-Drag (Pan) |
| **Turn / Orbit** | Right Stick L/R (30° snap) | Right Stick L/R (30° snap) | Right-Drag / `←` `→` Arrows | Left-Drag (Orbit) / Scroll | Left-Drag (Orbit) / Scroll |
| **Eye Height** | Right Stick U/D | Right Stick U/D | `Q` / `E` | — | — |
| **Remote START / PAUSE** | Grip Button | Grip (`buttons[1]`) | `Space` | `Space` / Top HUD | Dashboard UI |
| **Toggle `1:1 ↔ 2.4×` Scale** | `A` / `X` Button | `A` / `X` (`buttons[4]`) | `V` | `V` / Top HUD / Card Click | Fixed `2.4×` |
| **Reset View / Position** | `B` / `Y` Button | `B` / `Y` (`buttons[5]`) | `R` | `R` / Top HUD | Preset `"reset"` / `"iso"` |
| **3D Laser / Click Interact** | Aim Laser + Trigger | Aim Laser + Trigger | Left-Click | Left-Click | Left-Click (<8px drag) |

---

# PART VI: Technical Debt Audit, Parity Gaps & Continuation Roadmap

## 6.1 Uncommitted Working-Tree Status Summary

As of the latest inspection (above commit `7644c0f`), there are **66 modified files + new untracked assets** representing the **Clinical Workflow v2 Upgrade** (not yet committed):
- **New Unity VR Scripts**: `VRJobAuthManager.cs`, `VRClinicalAssistantController.cs`, `VRRemoteControlController.cs`.
- **New Third-Party Rigged Character**: `Assets/BackRock Studios/LowPoly-Doctor/` (FBX, Prefab, Animator Controller, Idle/Walk/Run clips, PBR textures).
- **New Materials**: `Asst_*`, `Auth_*`, `Lab_*`, `Remote_*` URP materials.
- **Updated Core & WebXR Files**: `AutonomousDilutionController.cs` (switched from infinite loop to operator-triggered single-batch `Standby/Running/Paused/Completed`), `MetaQuestVRRigController.cs` (auth gating + remote/assistant routing), `TheDilutionSceneBuilder.cs`, `TheDilutionVRSetup.cs`, `TheDilutionDigitalTwin_VR.unity`, `WebXR_VR_Simulator/run_vr_simulator.py`, `vr.html`, `vr-app.js`, `.gitignore`.
- **Recommended First Git Action**: Verify `TheDilutionDigitalTwin_VR.unity` in Play Mode, confirm `BackRock Studios` asset licensing is cleared for your repo visibility (or add to `.gitignore` if Asset Store license forbids public redistribution), and commit this milestone cleanly before starting Phase 1 fixes.

## 6.2 Verified Bugs, Discrepancies & Parity Gaps (Action Tracker)

These issues were identified directly from source-code inspection and should be resolved early:

| Priority | ID | Location | Exact Issue | Recommended Fix |
|---|---|---|---|---|
| **P0** | `GAP-01` | `TheDilutionSceneBuilder.cs` (L387–392) | `BuildCompleteMachineInScene()` adds `AutonomousDilutionController` but **never creates or assigns** `shelfVial`, `deliveredVial`, `carriedLiquidColumn`, `carriedLiquidRenderer`, or `pourStreams[0..2]`. Consequently, Unity VR moves the arm without visible pouring streams, rising liquid, or shelf/delivered vials. | Instantiate the clear compounding shelf vial (`(-0.251, 0.253, +0.027)`), delivered vial (`(-0.136, 0.266, -0.083)`), rising liquid column inside `carriedVial`, and 3 nozzle pour streams in `BuildCompleteMachineInScene()`, then wire them to `autoCtrl`. |
| **P0** | `GAP-02` | `TheDilutionSceneBuilder.cs` (L588–620) vs `vr-app.js` (L816–852) | Unity places the 3 dispensing nozzles/tubes over `cupX = 0.265` at `Z = [0.365, 0.230, 0.095]`, whereas the IK-solved waypoints (`P_NOZZLE_1..3_FILL`) position the vial over `X ≈ 0.130`, Unity `Z = [+0.062, +0.176, +0.282]` (matching `vr-app.js`). | Update `TheDilutionSceneBuilder.cs` mixing station so Load Cells & vertical dispensing nozzles sit directly at IK-aligned Unity coords `(0.132, Z=+0.062)`, `(0.130, Z=+0.176)`, `(0.128, Z=+0.282)` and supply cups sit behind at `X = 0.275`. |
| **P1** | `BUG-01` | `WebXR_VR_Simulator/static/vr-app.js` (L1839) & `README.md` (L33–36) | `run_vr_simulator.py` defaults to HTTP `8090` / HTTPS `8444`, but `vr-app.js` line 1839 hardcodes fallback HTTPS redirect to `:8443`, and `README.md` still documents `:8000`/`:8443`. | Expose active HTTPS port via a tiny `/api/config` endpoint (or template inject) so `vr-app.js` redirects to the real bound HTTPS port, and update `README.md`. |
| **P1** | `BUG-02` | `Assets/XR/Settings/OpenXR Package Settings.asset` (L151–153) | `OculusTouchControllerProfile Standalone` has `m_enabled: 0`. PC Meta Horizon Link users will get head tracking without controller bindings until enabled. | Enable `Oculus Touch Controller Profile` under *XR Plug-in Management → OpenXR → Windows/Standalone* tab. |
| **P1** | `BUG-03` | `TheDilutionSceneBuilder.cs` (L1208–1215) | `SetBuildSettingsScene(ScenePath)` replaces `EditorBuildSettings.scenes` with a 1-element array, accidentally removing `TheDilutionDigitalTwin_VR.unity` whenever the Digital Twin scene is rebuilt. | Use additive merge logic (like `TheDilutionVRSetup.EnsureSceneInBuildSettings`) while keeping `TheDilutionDigitalTwin.unity` at index 0. |
| **P1** | `DEBT-01` | `TheDilutionWebGLPublisher.cs` (L15–16) | Hardcoded developer path `C:\Users\Zulhafiz\Desktop\Dashboard to Control\static\unity-twin` breaks portability on other machines (current machine is `Makers-USM`). | Read from `Environment.GetEnvironmentVariable("THEDILUTION_DASHBOARD_DIR")` or `EditorPrefs`, falling back to `Builds/WebGL/unity-twin`. |
| **P2** | `GAP-03` | `TheDilutionVRSetup.cs` vs `vr-app.js` (L905–962, L1180) | Unity VR lacks the 3D live **Top Status Banner** (progress bar + fill %) on `TopHousingBox` and the **5×5 Wrist LED Matrix** on `J5`. | Add a World-Space Canvas / `TextMesh` status header on `TopHousingBox` and an emissive quad on `j5Pivot` driven by `AutonomousDilutionController`. |
| **P2** | `GAP-04` | `VRJobAuthManager.cs` vs `run_vr_simulator.py` | Divergent auth crypto & storage: Unity uses single-pass SHA-256 local JSON; WebXR uses PBKDF2-100k with in-memory sessions lost on server restart. Also `VRClinicalAssistantController` displays `"DR. ASSISTANT"` while WebXR displays `"DR. AINA"`. | Upgrade `VRJobAuthManager` to `Rfc2898DeriveBytes` (PBKDF2-SHA256 100k), add optional REST auth sync to central server, and unify assistant branding. |
| **P3** | `BUG-04` | `TheDilutionVRSetup.cs` (L127) vs `VRScaleSwitcher.cs` (L25) | `VRScaleSwitcher` field default `walkthroughMachinePosition.z = 0.35f`, overridden by builder to `0.45f` (WebXR uses `-0.45`). | Align default value in `VRScaleSwitcher.cs` to `0.45f` so component resets match built scenes. |

## 6.3 Phased System Integration & Development Roadmap

### Phase 1 — Stabilize & Close Unity VR ↔ WebXR Parity (Immediate)
1. Fix `GAP-01` & `GAP-02` (wire pouring streams, rising liquid column, shelf/delivered vials, and IK-aligned nozzles in `TheDilutionSceneBuilder.cs`), then rebuild both Unity scenes.
2. Fix `BUG-01`, `BUG-02`, `BUG-03`, and `DEBT-01` (dynamic HTTPS port redirect, Standalone Oculus Touch profile, non-destructive BuildSettings scene registration, configurable WebGL publish directory).
3. Add 3D Top Status Banner and 5×5 Wrist LED Matrix to Unity VR (`GAP-03`).
4. Commit the stabilized milestone to Git with clean `.gitignore` verification.

### Phase 2 — Unified Real-Time Telemetry & Bidirectional Control Hub
1. Upgrade the FastAPI `"Dashboard to Control"` backend to expose a **WebSocket stream** (`ws://<host>:8000/ws/telemetry` at 20–30 Hz) alongside REST fallbacks, replacing 250 ms HTTP polling.
2. Extend `DashboardStateDto` to **Telemetry Schema v2**:
   ```json
   {
     "schema_version": 2,
     "timestamp_utc": "2026-12-17T07:40:00.000Z",
     "mode": "SHADOW | LIVE_HARDWARE | SIM_STANDALONE",
     "connected": true,
     "robot": { "angles_deg": [0,0,0,0,0,-129], "gripper": 100, "tcp_mm": [0,0,0], "servo_enabled": true },
     "sensors": { "load_cells_g": [0.0, 0.0, 0.0], "temp_c": 21.4, "humidity_pct": 44.0, "differential_pressure_pa": 18.2 },
     "actuators": { "pumps_pwm": [0, 0, 0], "roof_interlock": "CLOSED", "estop_hw": false, "estop_sw": false, "tower_light": "auto" },
     "batch": { "id": "B-0001", "operator_job_id": "PHARM-001", "recipe_id": "STD-3STEP", "state": "STANDBY", "step_index": 0, "fill_pct": 0.0 },
     "tray": [{ "id": 1, "status": "EMPTY", "medicine": null, "led": false }]
   }
   ```
3. Add a lightweight WebSocket client (`NativeWebSocket` or `System.Net.WebSockets.ClientWebSocket`) to Unity VR and native `WebSocket` to `vr-app.js` so Quest 3 headsets can operate either **Offline Standalone** or **Live-Linked** to the physical machine / Dashboard.

### Phase 3 — Physical Hardware-in-the-Loop (HIL) System Integration
1. **myCobot 280 Pi Bridge (Raspberry Pi 4B)**:
   - Run a ROS 2 (`mycobot_ros2` + `rosbridge_websocket`) or Python `pymycobot` service publishing real joint angles (`get_angles()` at 20 Hz) and accepting guarded motion commands (`send_angles(angles, speed)`, `set_gripper_value(val, speed)`).
   - Enforce software joint-limit clamps, velocity scaling, and a 1.5 s dead-man heartbeat watchdog.
2. **Embedded Peripheral Controller (Arduino / ESP32 over USB Serial / MQTT)**:
   - Read 3× HX711 Load Cells (`LC1–LC3`) for **closed-loop gravimetric dosing** (stop peristaltic pump when `mass_g >= target_mass_g` instead of open-loop fixed `2.6 s` timer).
   - Read DHT11 / SHT31 cleanroom temp & humidity; drive 3× peristaltic pumps, roof linear actuator + limit switches, 6× tray slot IR/weight presence sensors & status LEDs, and 24V industrial Tower Light relays.
   - Wire physical E-Stop NC contact to cut actuator/motor power in hardware AND broadcast `estop_hw: true` immediately to Dashboard + VR twins.
3. **Operating Modes**:
   - **Digital Twin Shadow Mode**: Real hardware executes; Unity & Quest 3 mirror live joint/sensor state in real time.
   - **VR Supervised Teleop / Dry-Run Mode**: Authenticated VR operator starts/pauses a recipe in VR → validated on FastAPI backend → dry-run preview in VR → confirmed execution on physical hardware.

### Phase 4 — Clinical GMP Compliance, Multi-Recipe Engine & Unified Auth
1. Consolidate authentication (WebXR + Unity VR + Dashboard) onto a single FastAPI Auth Service backed by SQLite/PostgreSQL with PBKDF2/Argon2id, expiring JWT/Bearer tokens, and Role-Based Access Control (`Pharmacist` / `Doctor` can approve recipes; `Lab Technician` / `Nurse` can run/collect batches).
2. Add a **Data-Driven Recipe Loader** (JSON prescriptions specifying reagent names, target weights in grams for LC1–LC3, mixing swirl duration/RPM, and target tray slot) to replace hardcoded 3-step ratios.
3. Implement immutable **GMP Electronic Batch Records** (operator Job ID, timestamps, actual vs target gravimetric readings, environmental DHT11 logs, E-Stop/interlock events) exportable as CSV/PDF.

### Phase 5 — Automated Verification, Performance & Production Packaging
1. **Unity Test Framework**: Add EditMode tests verifying `UrdfMath` round-trip accuracy (`PosRosToUnity`, `RpyRosToUnity`), `MyCobot280PiController` joint clamping, and `AutonomousDilutionController` E-Stop/Pause state transitions.
2. **Quest 3 Performance Audit**: Profile with RenderDoc / OVR Metrics Tool targeting locked 72/90 FPS (`<11 ms` GPU frame time), bake static cleanroom lightmaps or tune URP shadow cascades, and optionally evaluate Meta OpenXR Passthrough for mixed-reality benchtop overlay alongside the real machine.
3. **CI/CD**: Automate headless Unity scene validation, Python unit tests for `run_vr_simulator.py` auth endpoints, and tagged Quest APK + WebGL release artifacts.
