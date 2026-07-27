# DroneLabXR — Technical Documentation

> **Work Package Deliverable — Serious Game Development**
> Unity 6.3 LTS (6000.3.20f1) · Meta Quest 3S · XR Interaction Toolkit

---

## Table of Contents

- [DroneLabXR — Technical Documentation](#dronelabxr--technical-documentation)
  - [Table of Contents](#table-of-contents)
  - [1. Project Overview](#1-project-overview)
    - [Key Features](#key-features)
  - [2. System Architecture](#2-system-architecture)
    - [Data Flow](#data-flow)
  - [3. Technology Stack](#3-technology-stack)
  - [4. Scene Structure \& Navigation](#4-scene-structure--navigation)
  - [5. Core Systems](#5-core-systems)
    - [5.1 Game Manager](#51-game-manager)
    - [5.2 Drone Controller — Flight Physics](#52-drone-controller--flight-physics)
      - [Input Mapping](#input-mapping)
      - [Physics Parameters](#physics-parameters)
      - [Physics Application (FixedUpdate)](#physics-application-fixedupdate)
    - [5.3 Drone Border Control](#53-drone-border-control)
    - [5.4 Drone Engine Audio](#54-drone-engine-audio)
    - [5.5 Camera Systems](#55-camera-systems)
      - [DroneFollow.cs — Third-Person Camera](#dronefollowcs--third-person-camera)
      - [StreamCamera.cs — Video Streaming Camera](#streamcameracs--video-streaming-camera)
    - [5.6 XR Systems](#56-xr-systems)
      - [WristChatSetup.cs](#wristchatsetupcs)
      - [XRCleanup.cs](#xrcleanupcs)
  - [6. Menu \& UI Systems](#6-menu--ui-systems)
    - [MainMenu.cs](#mainmenucs)
    - [VR Button Systems](#vr-button-systems)
  - [7. Mission Design \& Game Logic](#7-mission-design--game-logic)
    - [7.1 Mission 1 — Basic Flight Training](#71-mission-1--basic-flight-training)
      - [Mission 1 — Basic Flight Training Scripts](#mission-1--basic-flight-training-scripts)
      - [Mission 1 — Basic Flight Training Game Flow](#mission-1--basic-flight-training-game-flow)
      - [Ring Checkpoint Logic](#ring-checkpoint-logic)
      - [Hover Checkpoint Logic](#hover-checkpoint-logic)
      - [Mission 1 — Basic Flight Training Grading Formula](#mission-1--basic-flight-training-grading-formula)
    - [7.2 Mission 2 — Surveillance \& Follow](#72-mission-2--surveillance--follow)
      - [Mission 2 — Surveillance \& Follow Scripts](#mission-2--surveillance--follow-scripts)
      - [Mission 2 — Surveillance \& Follow Game Flow](#mission-2--surveillance--follow-game-flow)
      - [Enemy Drone AI](#enemy-drone-ai)
      - [Tracking Logic](#tracking-logic)
      - [First-Person View](#first-person-view)
      - [Mission 2 — Surveillance \& Follow Grading Formula](#mission-2--surveillance--follow-grading-formula)
    - [7.3 Mission 3 — Autonomous Flight Planning](#73-mission-3--autonomous-flight-planning)
      - [Mission 3 — Autonomous Flight Planning Scripts](#mission-3--autonomous-flight-planning-scripts)
      - [Mission 3 — Autonomous Flight Planning Game Flow](#mission-3--autonomous-flight-planning-game-flow)
      - [Map-to-World Coordinate Conversion](#map-to-world-coordinate-conversion)
      - [Waypoint Placement](#waypoint-placement)
      - [Autonomous Flight Execution](#autonomous-flight-execution)
      - [Live Drone Tracking on Minimap](#live-drone-tracking-on-minimap)
      - [Mission 3 — Autonomous Flight Planning Grading Formula](#mission-3--autonomous-flight-planning-grading-formula)
      - [Mission 3 — Autonomous Flight Planning Telemetry Keys](#mission-3--autonomous-flight-planning-telemetry-keys)
    - [7.4 Mission 4 — Theory \& Regulations Quiz](#74-mission-4--theory--regulations-quiz)
      - [Mission 4 — Theory \& Regulations Quiz Scripts](#mission-4--theory--regulations-quiz-scripts)
      - [Data Structure](#data-structure)
      - [Mission 4 — Theory \& Regulations Quiz Game Flow](#mission-4--theory--regulations-quiz-game-flow)
      - [Mission 4 — Theory \& Regulations Quiz Grading Formula](#mission-4--theory--regulations-quiz-grading-formula)
    - [7.5 Mission 5 — Swarm Operations \& Emergency Management](#75-mission-5--swarm-operations--emergency-management)
      - [Mission 5 — Swarm Operations \& Emergency Management Scripts](#mission-5--swarm-operations--emergency-management-scripts)
      - [Drone State Machine](#drone-state-machine)
      - [Mission 5 — Swarm Operations \& Emergency Management Game Flow](#mission-5--swarm-operations--emergency-management-game-flow)
      - [Sector Assignment](#sector-assignment)
      - [Swarm Pipeline Phases](#swarm-pipeline-phases)
      - [Emergency System](#emergency-system)
      - [UI Feedback States](#ui-feedback-states)
      - [Mission 5 — Swarm Operations \& Emergency Management Grading Formula](#mission-5--swarm-operations--emergency-management-grading-formula)
      - [Mission 5 — Swarm Operations \& Emergency Management Telemetry Keys](#mission-5--swarm-operations--emergency-management-telemetry-keys)
  - [8. Network Architecture](#8-network-architecture)
    - [8.1 Network Configuration](#81-network-configuration)
    - [8.2 Authentication](#82-authentication)
    - [8.3 Session Management](#83-session-management)
      - [Create Session](#create-session)
      - [End Session](#end-session)
    - [8.4 Real-Time Chat](#84-real-time-chat)
      - [Send Message](#send-message)
      - [Receive Message](#receive-message)
    - [8.5 Video Streaming (WebRTC WHIP)](#85-video-streaming-webrtc-whip)
      - [Protocol Flow](#protocol-flow)
  - [9. Learning Analytics — xAPI Statements](#9-learning-analytics--xapi-statements)
    - [Statement Structure](#statement-structure)
    - [Complete xAPI Statement Catalog](#complete-xapi-statement-catalog)
    - [xAPI Verb Reference](#xapi-verb-reference)
  - [10. Telemetry System](#10-telemetry-system)
    - [Configuration](#configuration)
    - [Endpoint](#endpoint)
    - [Telemetry Keys by Provider](#telemetry-keys-by-provider)
      - [AutonomousFlightController (Mission 3)](#autonomousflightcontroller-mission-3)
      - [SwarmManager (Mission 5)](#swarmmanager-mission-5)
  - [11. Grading Summary](#11-grading-summary)
  - [12. Script Reference](#12-script-reference)
    - [Directory Structure](#directory-structure)
    - [API Endpoint Summary](#api-endpoint-summary)
  - [13. Project Setup \& Build Configuration](#13-project-setup--build-configuration)
    - [13.1 Unity Version Requirements](#131-unity-version-requirements)
    - [13.2 Required Packages](#132-required-packages)
    - [13.3 Player Settings (Meta Quest Target)](#133-player-settings-meta-quest-target)
  - [14. Deployment Pipeline (Meta Quest 3S)](#14-deployment-pipeline-meta-quest-3s)
    - [Step 1: One-Time Bridge Setup](#step-1-one-time-bridge-setup)
    - [Step 2: First-Time Connection Check](#step-2-first-time-connection-check)
    - [Step 3: Deployment Script](#step-3-deployment-script)
    - [The Deployment Workflow](#the-deployment-workflow)

## 1. Project Overview

**DroneLabXR** is a Virtual Reality serious game designed for drone pilot training. Built in Unity 6 and targeting the Meta Quest 3S headset, it provides an immersive learning environment where trainees progress through five increasingly complex missions — from basic flight controls to multi-drone swarm coordination.

The game integrates with a backend learning analytics stack to track learner progress through the **Experience API (xAPI)** standard, real-time telemetry streaming, WebRTC-based video streaming, and live instructor chat — enabling educators to observe, grade, and communicate with learners in real-time through a companion web dashboard.

### Key Features

| Feature                      | Description                                                                        |
| ---------------------------- | ---------------------------------------------------------------------------------- |
| **5 Progressive Missions**   | Basic flight → Follow surveillance → Autonomous planning → Theory quiz → Swarm ops |
| **Realistic Flight Physics** | Rigidbody-based drone simulation with throttle, pitch, roll, and yaw               |
| **xAPI Learning Analytics**  | All learning events sent as standardized xAPI statements                           |
| **Real-Time Telemetry**      | Drone position, velocity, battery, and mission state streamed to backend           |
| **WebRTC Video Streaming**   | Live 720p drone camera feed viewable on the instructor dashboard                   |
| **WebSocket Chat**           | Real-time text communication between trainee (VR) and instructor (dashboard)       |
| **Dynamic Grading**          | Per-mission grading algorithms with automatic grade submission                     |
| **VR-Native UI**             | 3D buttons, wrist-mounted chat, virtual keyboard integration                       |

---

## 2. System Architecture

```mermaid
graph TB
    subgraph VR["Meta Quest 3S (Unity)"]
        GM[GameManager]
        DC[DroneController]
        MM[Mission Managers]
        NM[Network Managers]
    end

    subgraph Backend["Backend Server (Node.js)"]
        API[REST API :3000]
        WS[WebSocket :3000]
        LRS[Learning Record Store]
    end

    subgraph Media["MediaMTX"]
        WHIP[WHIP Ingest :8889]
        WHEP[WHEP Playback :8889]
    end

    subgraph Dashboard["Web Dashboard (React)"]
        DASH[Instructor Dashboard :3001]
    end

    NM -->|POST /api/auth/login| API
    NM -->|POST /api/sessions| API
    NM -->|PUT /api/sessions/:id/end| API
    NM -->|POST /api/telemetry| API
    NM -->|POST /data/xAPI/statements| LRS
    NM -->|WebSocket| WS
    NM -->|WHIP SDP| WHIP
    DASH -->|WHEP SDP| WHEP
    DASH -->|REST + WS| API
```

### Data Flow

1. **Login:** Unity client authenticates via REST API → receives JWT token.
2. **Session Start:** Client creates a learning session with the mission ID.
3. **During Mission:** Telemetry, xAPI statements, and video stream are sent continuously.
4. **Chat:** Bidirectional WebSocket messages between trainee and instructor.
5. **Mission End:** Final grade is submitted, session is closed, user returns to menu.

---

## 3. Technology Stack

| Component          | Technology             | Version                     |
| ------------------ | ---------------------- | ---------------------       |
| Game Engine        | Unity                  | 6000.3.20f1 (Unity 6.3 LTS) |
| Target Platform    | Meta Quest 3S          | Android (standalone)        |
| XR Framework       | XR Interaction Toolkit | Latest compatible           |
| Input System       | Unity Input System     | New Input System            |
| XR Utilities       | Unity XR Core Utils    | Latest compatible           |
| Video Streaming    | Unity WebRTC           | WHIP protocol               |
| Backend            | Node.js / Express      | —                           |
| Media Server       | MediaMTX               | WHIP/WHEP                   |
| Dashboard          | React                  | Port 3001                   |
| Analytics Standard | Experience API (xAPI)  | 1.0.3                       |

---

## 4. Scene Structure & Navigation

The game consists of 7 scenes with the following navigation flow:

```mermaid
graph LR
    Login["Login Scene"] -->|Successful Auth| Menu["Menu Scene"]
    Menu -->|Mission 1| M1["Mission1 Scene"]
    Menu -->|Mission 2| M2["Mission2 Scene"]
    Menu -->|Mission 3| M3["Mission3 Scene"]
    Menu -->|Mission 4| M4["Mission4 Scene"]
    Menu -->|Mission 5| M5["Mission5 Scene"]
    M1 -->|Grade Submit| Menu
    M2 -->|Grade Submit| Menu
    M3 -->|Grade Submit| Menu
    M4 -->|Grade Submit| Menu
    M5 -->|Grade Submit| Menu
    Menu -->|Logout| Login
```

| Scene      | Purpose                                                    |
| ---------- | ---------------------------------------------------------- |
| `Login`    | User authentication screen with VR keyboard                |
| `Menu`     | Mission selection hub — 5 mission buttons + welcome text   |
| `Mission1` | Basic flight training — ring & hover checkpoints           |
| `Mission2` | Surveillance — follow enemy drone within range             |
| `Mission3` | Autonomous flight — plan waypoints on minimap table        |
| `Mission4` | Theory quiz — multiple-choice drone regulations            |
| `Mission5` | Swarm coordination — 3-drone sector assignment + emergency |

---

## 5. Core Systems

### 5.1 Game Manager

**Script:** `GameManager.cs` · **Pattern:** Per-Scene Singleton

The GameManager is instantiated once per mission scene. It manages scoring, time-based grading, and scene navigation. It does **not** use `DontDestroyOnLoad` — each mission scene creates its own instance.

| Method                          | Description                                                                       |
| -----------------------------   | -------------------------------------------------------------------------------   |
| `AddPoint()`                    | Increments `currentScore`; triggers `LevelComplete()` when `maxScore` is reached  |
| `CalculateGrade()`              | Computes final grade using score ratio and time penalty (see Mission 1 grading)   |
| `LevelComplete()`               | Calculates grade, displays results, submits via `SessionManager`                  |
| `GoToMainMenu(CallbackContext)` | Aborts the mission, calculates partial grade, and returns to menu                 |

```csharp
// Singleton enforcement (per-scene, no DontDestroyOnLoad)
void Awake() {
    if (instance == null) instance = this;
    else Destroy(gameObject);
}
```

---

### 5.2 Drone Controller — Flight Physics

**Script:** `DroneController.cs`

The drone uses Unity's Rigidbody physics engine with a tilt-based flight model. All forces are applied in `FixedUpdate` for deterministic physics. Smooth transitions use `Mathf.SmoothDamp` for responsive yet stable flight.

> [!NOTE]
> `DroneController` does **not** implement `ITelemetryProvider`. It has no battery simulation and no telemetry reporting.

#### Input Mapping

| Action             | VR Controller (Meta Quest) | Gamepad             |
| ------------------ | -------------------------- | ------------------- |
| Throttle Up/Down   | Left Stick ↑/↓             | Left Stick ↑/↓      |
| Yaw Left/Right     | Left Stick ←/→             | Left Stick ←/→      |
| Pitch Forward/Back | Right Stick ↑/↓            | Right Stick ↑/↓     |
| Roll Left/Right    | Right Stick ←/→            | Right Stick ←/→     |
| Toggle Input Mode  | —                          | Select / `G` key    |

Input mode can be toggled at runtime between VR controllers and Gamepad via the `G` key or the gamepad Select button.

#### Physics Parameters

| Parameter                  | Default | Description                                    |
| -------------------------- | ------- | ---------------------------------------------- |
| `maxThrust`                | 20.0    | Maximum upward thrust (m/s²)                   |
| `hoverThrust`              | 9.81    | Thrust to counteract gravity (m/s²)            |
| `thrustResponseTime`       | 0.1     | SmoothDamp time for thrust transitions (s)     |
| `maxTiltAngle`             | 45.0    | Maximum pitch/roll angle (degrees)             |
| `tiltResponseTime`         | 0.05    | SmoothDamp time for tilt transitions (s)       |
| `lateralForceMultiplier`   | 30.0    | Force multiplier for tilt-based movement       |
| `yawSpeed`                 | 90.0    | Yaw rotation speed (degrees/s)                 |
| `yawResponseTime`          | 0.25    | SmoothDamp time for yaw transitions (s)        |
| `linearDragCoefficient`    | 1.0     | Linear drag applied each physics step          |
| `angularDragCoefficient`   | 3.0     | Angular drag applied each physics step         |
| `inputDeadzone`            | 0.2     | Minimum stick input to register                |

#### Physics Application (FixedUpdate)

The flight model runs five steps each `FixedUpdate`:

``` text
1. ApplyThrust()        → Vertical lift with tilt compensation (cos correction)
                          rb.AddForce(up * thrust * tiltCompensation, Acceleration)
2. ApplyTiltForces()    → Lateral movement from pitch/roll tilt angles
                          rb.AddRelativeForce(forward * pitchForce, Acceleration)
                          rb.AddRelativeForce(right * rollForce, Acceleration)
3. ApplyRotation()      → Yaw via SmoothDamp (no torque, direct rotation)
4. ApplyDrag()          → Linear: -velocity * linearDragCoefficient
                          Angular: -angularVelocity * angularDragCoefficient
5. UpdateVisualRotation() → Slerp to target Euler(pitch, yaw, roll)
```

**Tilt Compensation:** When the drone tilts, the vertical component of thrust decreases. The code divides thrust by `cos(pitch) × cos(roll)` (clamped to 0.5 minimum) to maintain constant altitude during lateral movement.

**Speed Limiting:** There is no hard velocity clamp (`maxSpeed`). Instead, `linearDragCoefficient` provides natural speed limiting through opposing drag forces.

---

### 5.3 Drone Border Control

**Script:** `DroneBorderControl.cs`

Prevents the drone from flying out of the mission area using invisible boundaries.

| Parameter     | Default       | Description                       |
| ------------- | ------------- | --------------------------------- |
| `minBounds`   | (-50, 0, -50) | Minimum XYZ boundary              |
| `maxBounds`   | (50, 50, 50)  | Maximum XYZ boundary              |
| `bounceForce` | 5.0           | Inward push force on boundary hit |

**Logic:** Each `FixedUpdate`, if the drone exceeds any axis bound, its position is clamped, velocity on that axis is zeroed, and a bounce force pushes it back inward.

> [!NOTE]
> Mission 2 uses `DroneBorderControlMission2.cs` with larger bounds: (-100, 0, -100) to (100, 50, 100).

---

### 5.4 Drone Engine Audio

**Script:** `DroneEngineAudio.cs`

Dynamically adjusts the engine audio pitch based on throttle level:

``` csharp
throttlePercent = throttle / maxThrottle
audioSource.pitch = Lerp(minPitch, maxPitch, throttlePercent)
```

| Parameter  | Default |
| ---------- | ------- |
| `minPitch` | 0.4     |
| `maxPitch` | 1.5     |

Audio plays when throttle > 0 and stops when throttle returns to 0.

---

### 5.5 Camera Systems

Two camera scripts exist under `Assets/Scripts/Cameras/`:

#### DroneFollow.cs — Third-Person Camera

Follows the drone with smooth interpolation for the player's view.

``` csharp
desiredPosition = target.position + target.rotation × offset
camera.position = Lerp(camera.position, desiredPosition, smoothSpeed)
camera.LookAt(target)
```

| Parameter     | Default    |
| ------------- | ---------- |
| `offset`      | (0, 2, -5) |
| `smoothSpeed` | 0.125      |

#### StreamCamera.cs — Video Streaming Camera

Follows the drone for the live video stream sent to the dashboard.

``` csharp
targetPos = drone.position + drone.rotation × cameraOffset
camera.position = Lerp(camera.position, targetPos, followSpeed × deltaTime)
camera.LookAt(drone.position)
```

| Parameter      | Default    |
| -------------- | ---------- |
| `cameraOffset` | (0, 3, -6) |
| `followSpeed`  | 5.0        |

---

### 5.6 XR Systems

#### WristChatSetup.cs

Attaches the chat UI canvas to the player's left wrist in VR for hands-free communication.

| Parameter        | Description                |
| ---------------- | -------------------------- |
| `chatCanvas`     | The Canvas to attach       |
| `leftHandAnchor` | The VR left hand transform |
| `positionOffset` | Offset from the wrist      |
| `rotationOffset` | Rotation adjustment        |

#### XRCleanup.cs

Cleans up XR tracking components (`TrackedPoseDriver`, `XRController`) when transitioning between scenes to prevent ghost input from the previous scene.

---

## 6. Menu & UI Systems

### MainMenu.cs

Displays a welcome message and 5 mission selection buttons.

**Flow:**

1. Reads username from `PlayerPrefs` → displays "Welcome, \<username\>!"
2. On mission button click:
   - Sends xAPI `initialized` statement for the selected mission.
   - Creates a new learning session via `SessionManager`.
   - Loads the mission scene via `GameManager.LoadMission()`.
3. Logout button → clears `PlayerPrefs`, returns to Login scene.

### VR Button Systems

| Script              | Type               | Features                                                                              |
| ------------------- | ------------------ | ------------------------------------------------------------------------------------- |
| `FancyButton.cs`    | Simple 3D button   | Uses `XRSimpleInteractable`, fires `onActivate` UnityEvent on select                  |
| `Fancy3DButtons.cs` | Advanced 3D button | Material swap (normal/highlight/pressed), click sound, physical press depth animation |

---

## 7. Mission Design & Game Logic

### 7.1 Mission 1 — Basic Flight Training

> **Objective:** Learn basic drone controls by flying through ring checkpoints and hovering at designated points.

#### Mission 1 — Basic Flight Training Scripts

- `RingCheckpoint.cs` — Pass-through ring gates
- `HoverCheckpoint.cs` — Precision hover zones

#### Mission 1 — Basic Flight Training Game Flow

```mermaid
graph TD
    START[Mission Start] --> FLY[Fly to Ring Checkpoint]
    FLY -->|Drone enters trigger| PASS[Checkpoint Passed ✓]
    PASS --> EFFECT[Particle Effect + Sound]
    EFFECT --> XAPI1["xAPI: progressed"]
    XAPI1 --> CHECK{All Checkpoints Done?}
    CHECK -->|No| FLY
    CHECK -->|Yes| GRADE[Calculate Grade]
    GRADE --> END[Submit Grade → Menu]
```

#### Ring Checkpoint Logic

- Each ring has a trigger collider.
- On `OnTriggerEnter` with the drone: marks as passed, plays particle effect + audio.
- Sends xAPI `progressed` statement.
- Static counters track `passedCheckpoints / totalCheckpoints`.

#### Hover Checkpoint Logic

- Drone must remain inside the trigger zone for `requiredHoverTime` (default: 3 seconds).
- Position tolerance of `0.5m` — if the drone drifts further, the timer resets.
- On success: particle effect + xAPI `progressed` statement.

#### Mission 1 — Basic Flight Training Grading Formula

$$\text{Base Grade} = \frac{\text{currentScore}}{\text{maxScore}} \times 100$$

$$\text{Time Penalty} = \max(0,\; \text{timeTaken} - \text{targetTime}) \times \text{penaltyPerSecondOver}$$

$$\text{Final Grade} = \text{clamp}(\text{Base Grade} - \text{Time Penalty},\; 0,\; 100)$$

| Parameter              | Default | Description                                   |
| ---------------------- | ------- | --------------------------------------------- |
| `targetTimeInSeconds`  | 60      | Seconds allowed before time penalty applies   |
| `penaltyPerSecondOver` | 0.5     | Grade points deducted per second over target  |

---

### 7.2 Mission 2 — Surveillance & Follow

> **Objective:** Follow an enemy drone along its patrol route, keeping it within a maximum follow distance for as long as possible.

#### Mission 2 — Surveillance & Follow Scripts

- `EnemyDroneWayPoint.cs` — Enemy drone AI pathing
- `FollowMissionManager.cs` — Tracking logic and grading
- `VRDroneFPV.cs` — First-person-view camera feed
- `DroneBorderControlMission2.cs` — Extended boundaries

#### Mission 2 — Surveillance & Follow Game Flow

```mermaid
graph TD
    START[Mission Start] --> PATROL[Enemy Drone Patrols Waypoints]
    PATROL --> FOLLOW[Player Follows Enemy]
    FOLLOW --> DIST{Distance < maxFollowDistance?}
    DIST -->|Yes| TRACK[isTracking = true, timeTracking++]
    DIST -->|No| LOST[isTracking = false]
    TRACK --> TIMER{Time Elapsed >= Duration?}
    LOST --> TIMER
    TIMER -->|No| FOLLOW
    TIMER -->|Yes| GRADE[Calculate Grade]
    GRADE --> XAPI["xAPI: completed"]
    XAPI --> END[Submit Grade → Menu]
```

#### Enemy Drone AI

- Follows a waypoint path using `MoveTowards` at configurable `speed`.
- Pauses for `waitTime` seconds at each waypoint.
- Loops when `loop = true`.

#### Tracking Logic

Each frame in `Update`:

- Distance = `Vector3.Distance(playerDrone, enemyDrone)`.
- If distance ≤ `maxFollowDistance` (default: **20m**): player is in range.
- If distance > `maxFollowDistance`: an `outOfRangeGracePeriod` (3s) timer starts. If the timer expires, the mission fails and restarts.
- When the enemy drone completes its route and the player stays in range for `missionSuccessHoldTime` (2s), the mission succeeds.

#### First-Person View

`VRDroneFPV` renders the drone's camera to a `RenderTexture` displayed on a VR panel, simulating an FPV feed.

#### Mission 2 — Surveillance & Follow Grading Formula

$$\text{Final Grade} = \text{clamp}(\text{baseGrade} + \text{timeBonus},\; 0,\; 100)$$

Where:

- **baseGrade** (default: **80**): Guaranteed grade just for completing the mission.
- **timeBonus** (max: **20**): Bonus points for finishing quickly.
  - Finish under `parTimeSeconds` (60s) → full bonus (20 points).
  - Finish between `parTimeSeconds` and `maxTimeSeconds` (120s) → linearly scaled bonus.
  - Finish after `maxTimeSeconds` → no bonus.

| Parameter        | Default | Description                                 |
| ---------------- | ------- | ------------------------------------------  |
| `baseGrade`      | 80      | Guaranteed grade for completing the mission |
| `maxTimeBonus`   | 20      | Maximum bonus points for speed              |
| `parTimeSeconds` | 60      | Finish under this time for full bonus       |
| `maxTimeSeconds` | 120     | Finish after this time for zero bonus       |

> [!NOTE]
> `FollowMissionManager` does **not** implement `ITelemetryProvider`. There are no telemetry keys emitted by this class.

---

### 7.3 Mission 3 — Autonomous Flight Planning

> **Objective:** Plan an autonomous flight path by placing waypoints on a physical minimap table, then execute the flight. The drone must pass through designated target zones.

#### Mission 3 — Autonomous Flight Planning Scripts

- `MapPlanner.cs` — VR waypoint placement on minimap
- `AutonomousFlightController.cs` — Autonomous flight execution and grading

#### Mission 3 — Autonomous Flight Planning Game Flow

```mermaid
graph TD
    START[Mission Start] --> PLAN[Place Waypoints on Minimap Table]
    PLAN -->|VR Controller Raycast + Trigger| PLACE[Waypoint Placed on Map]
    PLACE --> REAL[Corresponding Real-World Waypoint Created]
    REAL --> XAPI1["xAPI: interacted (waypoint)"]
    XAPI1 --> MORE{More Waypoints?}
    MORE -->|Yes| PLAN
    MORE -->|No, Launch| FLY[Execute Autonomous Flight]
    FLY --> XAPI2["xAPI: interacted (launch)"]
    XAPI2 --> VISIT[Drone Flies Waypoint Path]
    VISIT --> GRADE[Calculate Grade]
    GRADE --> XAPI3["xAPI: completed"]
    XAPI3 --> END[Submit Grade → Menu]
```

#### Map-to-World Coordinate Conversion

The minimap table maps 2D positions to 3D world coordinates:

``` csharp
realWorldPos = realWorldOrigin.position + Vector3(
    mapLocalPos.x × mapScale.x,
    flightAltitude,
    mapLocalPos.z × mapScale.z
)
```

#### Waypoint Placement

- VR controller raycast hits the map surface.
- On trigger press: spawns a mini-marker on the map + a real-world waypoint.
- Adds the real waypoint to the `AutonomousFlightController.flightPath`.
- Updates the `LineRenderer` path visualization.

#### Autonomous Flight Execution

1. Manual `DroneController` is disabled.
2. Rigidbody gravity is disabled.
3. Drone flies to each waypoint using `MoveTowards` at `flightSpeed` (5 m/s).
4. Optional 360° scan at each waypoint if `scanTimePerWaypoint > 0`.
5. After visiting all waypoints → mission complete.

#### Live Drone Tracking on Minimap

The `liveDroneMarker` updates every `LateUpdate` to show the drone's real-time position on the minimap table, with rotation locked flat for the top-down view.

#### Mission 3 — Autonomous Flight Planning Grading Formula

$$\text{Grade} = 100 - \text{Zone Penalty} - \text{Inefficiency Penalty} - \text{Time Penalty}$$

Where:

- **Zone Miss Penalty:** Each missed target zone deducts $\frac{100}{\text{Total Zones}}$ points.
- **Inefficiency Penalty:** If waypoints exceed zone count, deduct 5 points per extra waypoint.
- **Time Penalty:** Deducts a point for every second over the `targetTimeSeconds`.
- Final score clamped to 0–100.

#### Mission 3 — Autonomous Flight Planning Telemetry Keys

| Key                   | Type   | Description                                      |
| --------------------- | ------ | ------------------------------------------------ |
| `waypoints_added`     | int    | Number of waypoints currently in the flight plan |
| `distance_from_final` | string | Distance to the last target zone or waypoint (m) |

---

### 7.4 Mission 4 — Theory & Regulations Quiz

> **Objective:** Answer multiple-choice questions about drone regulations and theory.

#### Mission 4 — Theory & Regulations Quiz Scripts

- `QuizDataModel.cs` — ScriptableObject data structure
- `QuizManager.cs` — Quiz flow controller

#### Data Structure

```csharp
[System.Serializable]
public class QuizQuestion {
    public string questionText;
    public string[] answers;       // 4 options
    public int correctAnswerIndex; // 0-3
}
```

Questions are stored in a `QuizDataModel` ScriptableObject asset (`Assets/ScriptableObjects/QuizData.asset`).

#### Mission 4 — Theory & Regulations Quiz Game Flow

```mermaid
graph TD
    START[Mission Start] --> SHUFFLE[Shuffle Question Order]
    SHUFFLE --> DISPLAY[Display Question + 4 Answers]
    DISPLAY --> SELECT[Player Selects Answer]
    SELECT --> CHECK{Correct?}
    CHECK -->|Yes| CORRECT[Green Feedback, correctAnswers++]
    CHECK -->|No| WRONG[Red Feedback, Show Correct Answer]
    CORRECT --> XAPI["xAPI: answered (question N)"]
    WRONG --> XAPI
    XAPI --> WAIT[2 Second Delay]
    WAIT --> NEXT{More Questions?}
    NEXT -->|Yes| DISPLAY
    NEXT -->|No| GRADE[Calculate Grade]
    GRADE --> XAPI2["xAPI: completed"]
    XAPI2 --> END[Submit Grade → Menu]
```

#### Mission 4 — Theory & Regulations Quiz Grading Formula

$$\text{Grade} = \frac{\text{Correct Answers}}{\text{Total Questions}} \times 100$$

---

### 7.5 Mission 5 — Swarm Operations & Emergency Management

> **Objective:** Coordinate a 3-drone swarm by assigning each drone to a sector, launching the swarm, and handling a critical battery emergency on Drone 2.

#### Mission 5 — Swarm Operations & Emergency Management Scripts

- `SwarmManager.cs` — Swarm coordination, emergency system, and grading
- `SwarmUIController.cs` — VR UI for sector assignment and emergency response

#### Drone State Machine

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> FlyingToSector: Launch
    FlyingToSector --> ReachedSector: Arrived
    ReachedSector --> Scanning: Begin Scan
    Scanning --> ScanComplete: 360° Done
    ScanComplete --> ReturningToHover: Return
    ReturningToHover --> ReachedHover: Above Base
    ReachedHover --> Landing: Descend
    Landing --> Landed: Touchdown
    Landed --> [*]
    
    FlyingToSector --> EmergencyRTL: Battery Fail
    ReachedSector --> EmergencyRTL: Battery Fail
    Scanning --> EmergencyRTL: Battery Fail
    ScanComplete --> EmergencyRTL: Battery Fail
    ReturningToHover --> EmergencyRTL: Battery Fail
    EmergencyRTL --> Landed: Emergency Land
```

#### Mission 5 — Swarm Operations & Emergency Management Game Flow

```mermaid
graph TD
    START[Mission Start] --> ASSIGN[Assign Sectors A/B/C to Drones 1/2/3]
    ASSIGN -->|Mutually Exclusive| CHECK{All 3 Assigned?}
    CHECK -->|No| ASSIGN
    CHECK -->|Yes| LAUNCH[Launch Swarm Button Enabled]
    LAUNCH --> FLY[Phase 1: All Drones Fly to Sectors at y=12.5]
    FLY --> SCAN[Phase 2: All Drones 360° Scan]
    SCAN --> RETURN[Phase 3: Return to Hover Point]
    RETURN --> LAND[Phase 4: Land at Base]
    
    LAUNCH -->|After 5s| EMERGENCY[EMERGENCY: Drone 2 Battery Critical!]
    EMERGENCY --> WARN[Red Warning Overlay + RTL Button]
    WARN --> REACT{Player Recalls Drone 2?}
    REACT -->|Yes, In Time| RTL[Drone 2 Detaches, Independent RTL]
    RTL --> XAPI1["xAPI: interacted (resolved)"]
    REACT -->|No, Timeout| CRASH[Drone 2 Falls from Sky]
    CRASH --> XAPI2["xAPI: failed (ignored)"]
    CRASH --> FAIL[MISSION FAILED! Grade = 0%]
    FAIL -->|5 Second Delay| MENU[Return to Menu]
    
    LAND --> SUCCESS[MISSION SUCCESS!]
    SUCCESS -->|5 Second Delay| MENU2[Return to Menu]
```

#### Sector Assignment

- 3 drones × 3 sectors (A, B, C) — each sector can only be assigned to one drone.
- **Mutually Exclusive:** If Drone 1 has Sector A and you assign Sector A to Drone 2, it is automatically stripped from Drone 1.
- UI buttons highlight green when selected.

#### Swarm Pipeline Phases

| Phase              | Description                                  | Flight Altitude |
| ------------------ | -------------------------------------------- | --------------- |
| 1. Fly to Sector   | All drones ascend and fly to assigned sector | y = 12.5m       |
| 2. 360° Scan       | All drones rotate 360° at their sector       | y = 12.5m       |
| 3. Return to Hover | All drones fly back above their launch pad   | y = 12.5m       |
| 4. Land            | All drones descend to their initial position | Ground          |

All phases are **synchronized** — the pipeline waits for all active drones to complete each phase before advancing.

#### Emergency System

| Parameter               | Default     | Description                     |
| ----------------------- | ----------- | ------------------------------- |
| `emergencyDroneIndex`   | 1 (Drone 2) | Which drone has the emergency   |
| `timeUntilEmergency`    | 5 seconds   | Delay before emergency triggers |
| `emergencyReactionTime` | 10 seconds  | Time window to respond          |

**Success Path:** Player presses "Return to Launch" button within the reaction window → Drone 2 detaches from the swarm pipeline and performs an independent RTL sequence → lands safely.

**Failure Path:** Timer expires without player action → Drone 2's coroutines are stopped, gravity is enabled → drone physically falls to the ground → Mission Failed screen → grade = 0%.

#### UI Feedback States

| State            | Overlay Color     | Message                                                             |
| ---------------- | ----------------- | ------------------------------------------------------------------- |
| Emergency Active | Red (0.3 alpha)   | "CRITICAL EMERGENCY! Drone 2 Battery Failure. Recall Drone 2 Fast!" |
| Mission Success  | Green (0.2 alpha) | "MISSION SUCCESS! Swarm operations completed safely."               |
| Mission Failed   | Red (0.4 alpha)   | "MISSION FAILED! Drone 2 crashed due to battery depletion."         |

#### Mission 5 — Swarm Operations & Emergency Management Grading Formula

The final grade starts at 100% and deducts points based on the player's emergency reaction:

$$\text{Grade} = 100 - \text{Time Penalty} - \text{Crash Penalty}$$

Where:

- **Time Penalty (Success):** If the emergency is successfully resolved, a penalty is applied based on the reaction time (scaled from 0 to 15 points max).
  $$\text{Time Penalty} = \left( \frac{\text{Actual Reaction Time}}{\text{Max Reaction Time (10s)}} \right) \times 15$$
- **Crash Penalty (Failure):** If the player completely ignores the emergency and the drone crashes, a flat **35% penalty** is applied (meaning the final grade for the mission drops to 65%).

#### Mission 5 — Swarm Operations & Emergency Management Telemetry Keys

| Key                   | Description                                       |
| --------------------- | ------------------------------------------------- |
| `drone_1_state`       | Current state of Drone 1 (e.g., "FlyingToSector") |
| `drone_2_state`       | Current state of Drone 2                          |
| `drone_3_state`       | Current state of Drone 3                          |
| `drone_1_sector`      | Assigned sector index (-1 if unassigned)          |
| `drone_2_sector`      | Assigned sector index                             |
| `drone_3_sector`      | Assigned sector index                             |
| `emergency_triggered` | Whether the emergency has fired                   |
| `emergency_resolved`  | Whether the emergency was resolved                |

---

## 8. Network Architecture

### 8.1 Network Configuration

**Script:** `NetworkConfig.cs` — Static configuration class.

| Setting         | Default                 | Description                                      |
| --------------- | ----------------------- | ------------------------------------------------ |
| `HOST`          | `100.117.150.82`        | Base IP for API, Chat, Telemetry, and xAPI       |
| `MEDIAMTX_HOST` | `100.65.201.0`          | Dedicated IP for the MediaMTX WebRTC server      |
| `ApiUrl`        | `http://HOST:8000`      | Computed base REST API URL                       |
| `ChatUrl`       | `http://HOST:5000`      | Computed Chat URL                                |
| `xApiUrl`       | `http://HOST:8000/...`  | Computed xAPI LRS endpoint                       |
| `RtmpPublishUrl`| `rtmp://MEDIAMTX_HOST...`| Computed MediaMTX RTMP URL                       |
| `HlsPlaybackUrl`| `http://MEDIAMTX_HOST...`| Computed MediaMTX HLS URL                        |

### 8.2 Authentication

**Script:** `LoginManager.cs`

|                 | Details                                                                                                  |
| --------------- | -------------------------------------------------------------------------------------------------------- |
| **Endpoint**    | `POST {BASE_URL}/api/auth/login`                                                                         |
| **Request**     | `{ "username": "...", "password": "..." }`                                                               |
| **Response**    | `{ "token": "...", "user": { "id": "...", "username": "...", "role": "..." } }`                          |
| **Storage**     | JWT token → `PlayerPrefs["auth_token"]`, user data → `PlayerPrefs["user_id"]`, `PlayerPrefs["username"]` |
| **VR Keyboard** | `VRKeyboardFix.cs` forces Meta Quest system keyboard to appear for TMP_InputField                        |

### 8.3 Session Management

**Script:** `SessionManager.cs`

#### Create Session

|              | Details                                                   |
| ------------ | --------------------------------------------------------- |
| **Endpoint** | `POST {BASE_URL}/api/sessions`                            |
| **Headers**  | `Authorization: Bearer <token>`                           |
| **Request**  | `{ "userId": "<user_id>", "missionId": <missionNumber> }` |
| **Response** | `{ "session": { "_id": "..." } }`                         |

#### End Session

|                 | Details                                       |
| --------------- | --------------------------------------------- |
| **Endpoint**    | `PUT {BASE_URL}/api/sessions/{sessionId}/end` |
| **Headers**     | `Authorization: Bearer <token>`               |
| **Request**     | `{ "grade": <finalGrade> }`                   |
| **Post-Action** | Loads `"Menu"` scene                          |

### 8.4 Real-Time Chat

**Script:** `ChatManager.cs`

| Protocol         | Endpoint                              |
| ---------------- | ------------------------------------- |
| **WebSocket**    | `ws://{HOST}:3000/ws/chat`            |
| **HTTP History** | `GET {BASE_URL}/api/chat/{sessionId}` |

#### Send Message

```json
{
  "type": "chat",
  "sessionId": "<currentSessionId>",
  "sender": "<username>",
  "message": "<text>"
}
```

#### Receive Message

```json
{
  "type": "chat",
  "sender": "<sender>",
  "message": "<text>",
  "timestamp": "<ISO8601>"
}
```

The chat UI is mounted on the player's left wrist in VR via `WristChatSetup.cs`.

### 8.5 Video Streaming (WebRTC WHIP)

**Script:** `VideoStreamManager.cs`

| Setting             | Default              | Description                                          |
| ------------------- | -------------------- | ---------------------------------------------------- |
| `streamResolution`  | `Res720p`            | Target stream resolution (720p or 4K)                |
| `targetBitrateMbps` | 2                    | WebRTC target bitrate (Mbps) for bandwidth control   |
| `targetFPS`         | 30                   | Target framerate to reduce load on Tailscale relays  |
| `streamName`        | `"{RoomKey}"`        | Dynamic per-session WebRTC key                       |

> [!TIP]
> **Stream Camera Stabilization:** `VideoStreamManager.cs` automatically detects if the `StreamCamera` is a child of the drone in the scene. If so, it dynamically unparents it and attaches `DroneFollow.cs` at runtime. This prevents the camera from inheriting the drone's wild pitch/roll, ensuring the stream stays perfectly level and centered.

#### Protocol Flow

```mermaid
sequenceDiagram
    participant Unity as Unity (VR)
    participant MTX as MediaMTX
    participant Dash as Dashboard

    Unity->>Unity: Create RenderTexture (720p)
    Unity->>Unity: Create RTCPeerConnection
    Unity->>Unity: Add Video Track from RenderTexture
    Unity->>Unity: Create SDP Offer
    Unity->>MTX: POST /{streamName}/whip (SDP Offer)
    MTX-->>Unity: 201 Created (SDP Answer)
    Unity->>Unity: Set Remote Description
    Note over Unity,MTX: Live WebRTC stream active

    Dash->>MTX: POST /{streamName}/whep (SDP Offer)
    MTX-->>Dash: 201 Created (SDP Answer)
    Note over MTX,Dash: Dashboard receives live feed
```

---

## 9. Learning Analytics — xAPI Statements

All learning events are sent as **xAPI 1.0.3** statements to the Learning Record Store.

**Script:** `xAPIManager.cs` · **Auth:** HTTP Basic (`LRS_AUTH_USER:LRS_AUTH_PASS`) · **Endpoint:** `POST {LRS_ENDPOINT}`

### Statement Structure

```json
{
  "actor": {
    "mbox": "mailto:<username>@dronelab.xr",
    "name": "<username>",
    "objectType": "Agent"
  },
  "verb": {
    "id": "<verbId>",
    "display": { "en-US": "<verbDisplay>" }
  },
  "object": {
    "id": "<activityId>",
    "definition": {
      "name": { "en-US": "<activityName>" },
      "type": "http://adlnet.gov/expapi/activities/simulation"
    },
    "objectType": "Activity"
  }
}
```

### Complete xAPI Statement Catalog

| Mission | Trigger                   | Verb          | Activity ID                      | Activity Name              |
| ------- | ------------------------- | ------------- | -------------------------------- | -------------------------- |
| Menu    | Mission selected          | `initialized` | `.../mission-<N>`                | Mission \<N\> Selected     |
| All     | Mission scene loaded      | `launched`    | `.../mission-<N>`                | Mission \<N\> Started      |
| 1       | Ring checkpoint passed    | `progressed`  | `.../mission-1/checkpoint`       | Ring Checkpoint Passed     |
| 1       | Hover checkpoint passed   | `progressed`  | `.../mission-1/hover-checkpoint` | Hover Checkpoint Passed    |
| 2       | Mission time elapsed      | `completed`   | `.../mission-2`                  | Mission 2 Completed        |
| 3       | Waypoint placed on map    | `interacted`  | `.../mission-3/waypoint`         | Waypoint Placed            |
| 3       | Flight plan launched      | `interacted`  | `.../mission-3/launch`           | Autonomous Flight Launched |
| 3       | Flight plan finished      | `completed`   | `.../mission-3`                  | Mission 3 Completed        |
| 4       | Question answered         | `answered`    | `.../mission-4/question-<N>`     | Quiz Question \<N\>        |
| 4       | Quiz finished             | `completed`   | `.../mission-4`                  | Mission 4 Completed        |
| 5       | Battery emergency fires   | `experienced` | `.../emergency`                  | Swarm Emergency Triggered  |
| 5       | Emergency resolved (RTL)  | `interacted`  | `.../emergency`                  | Swarm Emergency Resolved   |
| 5       | Emergency ignored (crash) | `failed`      | `.../emergency`                  | Swarm Emergency Ignored    |

> [!NOTE]
> All Activity IDs are prefixed with `http://<HOST>/activities/drone-serious-game/`.

### xAPI Verb Reference

| Verb ID                                      | Display     | ADL Standard |
| -------------------------------------------- | ----------- | ------------ |
| `http://adlnet.gov/expapi/verbs/initialized` | initialized | ✓            |
| `http://adlnet.gov/expapi/verbs/launched`    | launched    | ✓            |
| `http://adlnet.gov/expapi/verbs/progressed`  | progressed  | ✓            |
| `http://adlnet.gov/expapi/verbs/interacted`  | interacted  | ✓            |
| `http://adlnet.gov/expapi/verbs/completed`   | completed   | ✓            |
| `http://adlnet.gov/expapi/verbs/answered`    | answered    | ✓            |
| `http://adlnet.gov/expapi/verbs/experienced` | experienced | ✓            |
| `http://adlnet.gov/expapi/verbs/failed`      | failed      | ✓            |

---

## 10. Telemetry System

**Script:** `TelemetryManager.cs` · **Interface:** `ITelemetryProvider`

The telemetry system periodically polls all `ITelemetryProvider` components in the scene and sends their combined data to the backend.

### Configuration

| Parameter      | Default    | Description                   |
| -------------- | ---------- | ----------------------------- |
| `sendInterval` | 1.0 second | Time between telemetry pushes |

### Endpoint

|              | Details                         |
| ------------ | ------------------------------- |
| **Endpoint** | `POST {BASE_URL}/api/telemetry` |
| **Headers**  | `Authorization: Bearer <token>` |
| **Payload**  | See below                       |

```json
{
  "sessionId": "<currentSessionId>",
  "missionId": 1,
  "timestamp": "2026-07-16T12:00:00.000Z",
  "data": {
    "position_x": "12.5",
    "position_y": "8.3",
    "position_z": "-4.1",
    "waypoints_added": "3",
    "distance_from_final": "12.50"
  }
}
```

### Telemetry Keys by Provider

> [!NOTE]
>
> 1) `DroneController` does **not** implement `ITelemetryProvider` and emits no telemetry keys.
> 2) `FollowMissionManager` does **not** implement `ITelemetryProvider` and emits no telemetry keys.

#### AutonomousFlightController (Mission 3)

| Key                   | Type   | Description                                      |
| --------------------- | ------ | ------------------------------------------------ |
| `waypoints_added`     | int    | Number of waypoints currently in the flight plan |
| `distance_from_final` | string | Distance to the last target zone or waypoint (m) |

#### SwarmManager (Mission 5)

| Key                   | Type   | Description                          |
| --------------------- | ------ | ------------------------------------ |
| `drone_1_state`       | string | Drone 1 state (e.g., "Scanning")     |
| `drone_2_state`       | string | Drone 2 state                        |
| `drone_3_state`       | string | Drone 3 state                        |
| `drone_1_sector`      | string | Drone 1 assigned sector (-1 if none) |
| `drone_2_sector`      | string | Drone 2 assigned sector              |
| `drone_3_sector`      | string | Drone 3 assigned sector              |
| `emergency_triggered` | string | "true" / "false"                     |
| `emergency_resolved`  | string | "true" / "false"                     |

---

## 11. Grading Summary

| Mission       | Formula                                                                           | Max Grade |
| ------------- | --------------------------------------------------------------------------------- | --------- |
| **Mission 1** | $(\text{Score}/\text{MaxScore}) \times 100 - \text{SecondsOver} \times 0.5$       | 100%      |
| **Mission 2** | $\text{baseGrade (80)} + \text{timeBonus (0–20)}$                                 | 100%      |
| **Mission 3** | $100 - \text{Zone Misses} \times \frac{100}{N} - \text{Extra Waypoints} \times 5$ | 100%      |
| **Mission 4** | $\frac{\text{Correct Answers}}{\text{Total Questions}} \times 100$                | 100%      |
| **Mission 5** | $100 - \text{TimePenalty (0–15)}$ if resolved; $100 - 35 = 65\%$ if crashed       | 100%      |

All grades are submitted via `SessionManager.EndSessionAndSubmitGrade(grade)` and stored in the backend learning session record.

---

## 12. Script Reference

### Directory Structure

``` text
Assets/Scripts/
├── Cameras/
│   ├── DroneFollow.cs              # Third-person follow camera
│   └── StreamCamera.cs             # Video streaming camera
├── Core/
│   ├── DroneBorderControl.cs       # Flight boundary enforcement
│   ├── DroneController.cs          # Flight physics & input
│   ├── DroneEngineAudio.cs         # Engine sound effects
│   └── GameManager.cs              # Singleton scene manager
├── Menu/
│   ├── Fancy3DButtons.cs           # Advanced VR 3D button
│   ├── FancyButton.cs              # Simple VR button
│   └── MainMenu.cs                 # Mission selection screen
├── Mission1/
│   ├── HoverCheckpoint.cs          # Precision hover zone
│   └── RingCheckpoint.cs           # Pass-through gate
├── Mission2/
│   ├── DroneBorderControlMission2.cs  # Extended boundaries
│   ├── EnemyDroneWayPoint.cs       # Enemy drone AI pathing
│   ├── FollowMissionManager.cs     # Tracking + grading
│   └── VRDroneFPV.cs               # First-person view feed
├── Mission3/
│   ├── AutonomousFlightController.cs  # Flight execution + grading
│   └── MapPlanner.cs               # Minimap waypoint placement
├── Mission4/
│   ├── QuizDataModel.cs            # ScriptableObject data model
│   └── QuizManager.cs              # Quiz flow controller
├── Mission5/
│   ├── SwarmManager.cs             # Swarm pipeline + emergency
│   └── SwarmUIController.cs        # Swarm VR UI controller
├── Network/
│   ├── NetworkConfig.cs            # Static network settings
│   ├── Login/
│   │   ├── LoginManager.cs         # Authentication
│   │   ├── SessionManager.cs       # Session lifecycle
│   │   └── VRKeyboardFix.cs        # Quest keyboard fix
│   └── PerMission/
│       ├── ChatManager.cs          # WebSocket chat
│       ├── ITelemetryProvider.cs    # Telemetry interface
│       ├── TelemetryManager.cs     # Telemetry collection + send
│       ├── VideoStreamManager.cs   # WebRTC WHIP streaming
│       └── xAPIManager.cs          # xAPI statement sender
└── XR/
    ├── WristChatSetup.cs           # Wrist-mounted chat canvas
    └── XRCleanup.cs                # XR component cleanup
```

### API Endpoint Summary

| Endpoint                 | Method    | Purpose                           | Auth       |
| ------------------------ | --------- | --------------------------------- | ---------- |
| `/api/auth/login`        | POST      | User login                        | None       |
| `/api/sessions`          | POST      | Create learning session           | Bearer JWT |
| `/api/sessions/:id/end`  | PUT       | End session + submit grade        | Bearer JWT |
| `/api/telemetry`         | POST      | Submit telemetry data             | Bearer JWT |
| `/api/chat/:sessionId`   | GET       | Get chat history                  | Bearer JWT |
| `/data/xAPI/statements`  | POST      | Submit xAPI statement             | Basic Auth |
| `/{streamName}/whip`     | POST      | WebRTC video ingest (port 8889)   | None       |
| `/{streamName}/whep`     | POST      | WebRTC video playback (port 8889) | None       |
| `ws://host:3000/ws/chat` | WebSocket | Real-time chat                    | —          |

---

## 13. Project Setup & Build Configuration

To build this project from source, you must configure the Unity Editor and project settings correctly for the Meta Quest 3S.

### 13.1 Unity Version Requirements

- **Unity Version:** Unity 6.3 LTS (6000.3.20f1)
- **Required Module:** Android Build Support (including OpenJDK, Android SDK & NDK Tools)

### 13.2 Required Packages

Ensure the following packages are installed via the Package Manager:

- **XR Interaction Toolkit (3.3.1):** Core framework for VR interactions.
- **OpenXR Plugin (1.17.0):** The XR runtime for Meta Quest.
- **Unity WebRTC (3.0.0):** Required for the live video streaming system.
- **Socket.IO for Unity:** Required for the real-time chat system.

### 13.3 Player Settings (Meta Quest Target)

In `Edit > Project Settings > Player > Android Tab`:

- **Scripting Backend:** IL2CPP
- **Target Architecture:** ARM64 (disable ARMv7)
- **Minimum API Level:** Android 10.0 (API Level 29)
- **Target API Level:** Automatic (highest installed)

In `Edit > Project Settings > XR Plug-in Management`:

- Under the **Android tab**, check **OpenXR**.
- Under **OpenXR > Interaction Profiles**, add the **Oculus Touch Controller Profile**.

---

## 14. Deployment Pipeline (Meta Quest 3S)

To deploy the game rapidly without running Unity on the deployment server, the project uses the ORO Testbed as an ADB Deployment Bridge. This provides a custom, remote CI/CD pipeline for VR development.

### Step 1: One-Time Bridge Setup

Run this script on the ORO Testbed to install Android Debug Bridge (ADB) and grant USB permissions. Log out and back into the SSH session afterward for permissions to take effect.

``` bash
#!/bin/bash
echo "=========================================="
echo "Setting up ADB Deployment Bridge"
echo "=========================================="

echo "Installing ADB..."
sudo apt update
sudo apt install -y android-tools-adb android-tools-fastboot

echo "Granting USB permissions..."
sudo usermod -aG plugdev $USER

echo "Setup Complete! Re-login for USB permissions to apply."
```

### Step 2: First-Time Connection Check

1. Connect the Meta Quest 3S to the ORO Testbed via USB-C.
2. Put the headset on (wake it up).
3. In the SSH terminal, run `adb devices`.
4. In the headset, accept the prompt: **"Allow USB Debugging from this computer? (Always allow)"**.
5. The terminal should list `device` next to the serial number.

### Step 3: Deployment Script

Save this script as `push_to_quest.sh` on the ORO Testbed (`chmod +x push_to_quest.sh`):

``` bash
#!/bin/bash

# --- CONFIGURATION ---
APK_NAME="Mission3.apk" 
PACKAGE_NAME="gr.uop.DroneLabXR" 
ACTIVITY_NAME="com.unity3d.player.UnityPlayerActivity"
# ---------------------

echo "Pushing $APK_NAME to Meta Quest..."

if [ ! -f "$APK_NAME" ]; then
    echo "ERROR: Cannot find $APK_NAME! Did you SFTP it?"
    exit 1
fi

adb install -r "$APK_NAME"
if [ $? -ne 0 ]; then
    echo "ERROR: Installation failed."
    exit 1
fi

echo "Launching game in headset..."
adb shell am start -n "$PACKAGE_NAME/$ACTIVITY_NAME"
echo "SUCCESS! Put your headset on."
```

### The Deployment Workflow

1. **On your Laptop:** Hit "Build" in Unity to generate the `.apk`.
2. **On your Laptop:** Run `sftp user@oro-testbed` and `put Mission3.apk`.
3. **On your Laptop:** SSH into the ORO Testbed and execute `./push_to_quest.sh`.

---

> **Document Version:** 1.0
> **Last Updated:** July 2026
> **Engine:** Unity 6.3 LTS (6000.3.20f1)
> **Target Platform:** Meta Quest 3S (Android)
