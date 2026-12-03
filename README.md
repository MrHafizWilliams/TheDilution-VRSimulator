# TheDilution-VRSimulator

**3D Digital Twin & Meta Quest 3 VR Simulator** for **The Dilution** — an automated pharmaceutical compounding and medicine delivery system powered by an **Elephant Robotics myCobot 280 Pi** robotic arm and parallel **Adaptive Gripper** inside an **ISO Class 5 Pharmaceutical Cleanroom**.

This repository contains **both**:
1. **Unity 6.6 (`6000.6.11f1`) Digital Twin & OpenXR VR Project** (repository root: `Assets/`, `Packages/`, `ProjectSettings/`)
2. **Standalone Wireless Meta Quest 3 WebXR VR Simulator** (`WebXR_VR_Simulator/`) — runs directly inside the Meta Quest 3 built-in browser over Wi-Fi with zero USB cable, no Meta Horizon Link GPU requirement, and no third-party Python dependencies.

---

## Key Features

- **Official myCobot 280 Pi + 6-Linkage Adaptive Gripper**: Built from Elephant Robotics ROS 2 URDF meshes with exact metric ROS-to-Unity coordinate conversion and articulated 6-DOF kinematics.
- **Autonomous 6-Stage Compounding Dilution Cycle**:
  1. Collects empty medicine vial from the pickup shelf
  2. Dispenses liquid under Nozzle 1, Nozzle 2, and Nozzle 3 with real-time pouring streams and rising color-blending liquid
  3. Performs mid-air wrist-swirl (`J6`) dilution mixing
  4. Places the compounded medicine vial onto the delivery table and cycles automatically
- **Full Enclosure & Cleanroom Detail**: Vertically aligned 3-cup / load-cell bay, 6-slot smart pickup tray, E-Stop mushroom button, upper-left linear actuator, upright Red/Amber/Green status Tower Light, USM signage decals, and ISO-5 cleanroom workbench/lab.
- **Interactive VR Scale Toggle (`1:1 ↔ 2.4×`)**: Inspect at realistic `1:1` benchtop scale or switch to `2.4×` walkthrough scale to lean right inside the compounding chamber.

---

## Quick Start 1: Wireless Meta Quest 3 WebXR VR Simulator

Run the standalone VR simulator on your PC and enter VR wirelessly from your **Meta Quest 3 Built-in Browser** (PC and Quest 3 on the same Wi-Fi):

```bash
python WebXR_VR_Simulator/run_vr_simulator.py
```

1. On first run, the launcher automatically generates a local self-signed HTTPS certificate in `WebXR_VR_Simulator/certs/` (gitignored) using OpenSSL (included with Git for Windows, macOS, and Linux).
2. Open the printed **Meta Quest 3 VR** URL (`https://<YOUR_LAN_IP>:8443/vr`) inside the **Meta Quest 3 Browser**.
   - On the first visit, tap **Advanced → Proceed** once to accept the local self-signed certificate.
   - Tap **ENTER VR (META QUEST 3)**.
3. You can also preview directly on your PC browser at `http://localhost:8000/vr`.

### Controls

| Input | Meta Quest 3 Controller | Desktop Preview |
|---|---|---|
| Walk / Orbit | **Left Thumbstick** (Walk & Lean Inside) | **Left-Drag** (Orbit) / **Scroll** (Zoom) / **WASD** |
| Turn / Height | **Right Thumbstick** (30° Snap Turn & Eye Height) | — |
| Play / Pause Auto Dilution | **Grip** button | **Space** |
| Scale `1:1 ↔ 2.4×` | **A / X** button | **V** |
| Reset Position | **B / Y** button | **R** |
| Interact (E-Stop / Tray / Tower) | Point laser + **Trigger** | Top HUD buttons |

---

## Quick Start 2: Unity 6.6 Digital Twin & OpenXR VR Project

### Requirements
- **Unity `6000.6.11f1`** (Unity 6.6) with **Universal Render Pipeline (URP)**
- Included XR packages (`Packages/manifest.json`):
  - `com.unity.xr.management` `4.7.0`
  - `com.unity.xr.openxr` `1.18.0`
  - `com.unity.xr.meta-openxr` `2.6.1`

### Opening & Building Scenes
1. Open the repository root folder directly in **Unity Hub** using Unity `6000.6.11f1`.
2. Available scenes in `Assets/Scenes/`:
   - `TheDilutionDigitalTwin.unity` — WebGL / Desktop Digital Twin cleanroom scene
   - `TheDilutionDigitalTwin_VR.unity` — OpenXR Meta Quest 3 VR scene (`1:1` benchtop + `2.4×` scale switcher)
3. Editor automation tools are available under Unity's top menu bar (`The Dilution` menu):
   - Rebuild the Digital Twin or VR scene from scratch (`TheDilutionSceneBuilder`, `TheDilutionVRSetup`)
   - Export WebGL Digital Twin (`TheDilutionWebGLPublisher`) or configure Android IL2CPP ARM64 OpenXR APK build for Quest 3

---

## Repository Layout

```text
.
├── Assets/
│   ├── Plugins/WebGL/             # Bidirectional JS <-> Unity WebGL bridge (.jslib)
│   ├── Scenes/                    # Digital Twin & OpenXR VR Unity scenes
│   └── TheDilution/
│       ├── Editor/                # Scene builder, VR setup & WebGL publisher tools
│       ├── Scripts/               # Kinematics, autonomous dilution, VR rig, WebGL bridge
│       ├── Textures/              # USM signage decals & ISO-5 cleanroom graphics
│       └── URDF/                  # Official myCobot 280 Pi & Adaptive Gripper meshes/URDF
├── Packages/                      # Unity package manifest & lockfile (URP + OpenXR)
├── ProjectSettings/               # Unity project, input & XR settings
└── WebXR_VR_Simulator/
    ├── run_vr_simulator.py        # Zero-dependency HTTPS/HTTP launcher for Quest 3 WebXR
    └── static/                    # vr.html, vr-app.js, Three.js & packed 3D robot meshes
```
