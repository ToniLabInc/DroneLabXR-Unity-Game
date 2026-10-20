# DroneLabXR — Technical Documentation

> **Work Package Deliverable — Serious Game Development**
> Unity 6.3 LTS (6000.3.25f1) · Meta Quest 3S · XR Interaction Toolkit (3.3.1)

---

## Table of Contents

- [1. Project Overview](#1-project-overview)
  - [Key Features](#key-features)
- [2. System Architecture](#2-system-architecture)
  - [Data Flow](#data-flow)
- [3. Technology Stack](#3-technology-stack)
- [4. Scene Structure and Navigation](#4-scene-structure-and-navigation)
  - [4.1 Professional Scene Hierarchy Architecture & Tooling](#41-professional-scene-hierarchy-architecture--tooling)
- [5. Core Systems](#5-core-systems)
  - [5.1 Mission Base & Game Manager](#51-mission-base--game-manager)
  - [5.2 Drone Controller - Flight Physics](#52-drone-controller---flight-physics)
    - [Input Processing and VR Flight Controls](#input-processing-and-vr-flight-controls)
    - [Physics Parameters](#physics-parameters)
    - [Physics Application (FixedUpdate)](#physics-application-fixedupdate)
    - [Flight Arming and Pre-Flight Lockdown](#flight-arming-and-pre-flight-lockdown)
    - [Collision Detection and Tactile Haptics](#collision-detection-and-tactile-haptics)
  - [5.3 Drone Border Control](#53-drone-border-control)
  - [5.4 Drone Audio Systems](#54-drone-audio-systems)
    - [DroneEngineAudio.cs - 3D Engine Acoustics](#droneengineaudiocs---3d-engine-acoustics)
    - [DroneWindAudio.cs - Procedural Aerodynamic Wind Rush](#dronewindaudiocs---procedural-aerodynamic-wind-rush)
  - [5.5 Camera Systems](#55-camera-systems)
    - [DroneFollow.cs - Third-Person Stream Camera](#dronefollowcs---third-person-stream-camera)
    - [StreamCamera - Live Stream Camera (VideoStreamManager)](#streamcamera---live-stream-camera-videostreammanager)
  - [5.6 VR and XR Subsystems](#56-vr-and-xr-subsystems)
    - [VRFlightHUD.cs - Diegetic VR FPV Flight Goggles OSD](#vrflighthudcs---diegetic-vr-fpv-flight-goggles-osd)
    - [VRComfortVignette.cs - Dynamic Peripheral Comfort Tunneling](#vrcomfortvignettecs---dynamic-peripheral-comfort-tunneling)
    - [VRMissionBriefing.cs - Universal VR Pre-Flight Briefing](#vrmissionbriefingcs---universal-vr-pre-flight-briefing)
    - [VRHapticFeedback.cs - Universal Tactile Feedback](#vrhapticfeedbackcs---universal-tactile-feedback)
    - [VRScreenFader.cs - Persistent VR Screen Fader](#vrscreenfadercs---persistent-vr-screen-fader)
    - [XRPerformanceOptimizer.cs - Quest 3S Performance Optimizer](#xrperformanceoptimizercs---quest-3s-performance-optimizer)
    - [WristChatSetup.cs - Wrist-Mounted Communications](#wristchatsetupcs---wrist-mounted-communications)
    - [XRCleanup.cs - Scene Transition Cleanup](#xrcleanupcs---scene-transition-cleanup)
- [6. Menu and UI Systems](#6-menu-and-ui-systems)
  - [MainMenu.cs - Mission Selection Hub](#mainmenucs---mission-selection-hub)
  - [VRLoginManager.cs and AuthManager.cs - Authentication UI](#vrloginmanagercs-and-authmanagercs---authentication-ui)
  - [Tactile 3D Button Systems](#tactile-3d-button-systems)
- [7. Mission Design and Game Logic](#7-mission-design-and-game-logic)
  - [7.1 Mission 1 - Basic Flight Training](#71-mission-1---basic-flight-training)
    - [Mission 1 Scripts](#mission-1-scripts)
    - [Sky Beacon Navigation System](#sky-beacon-navigation-system)
    - [Ring Checkpoint Logic](#ring-checkpoint-logic)
    - [Hover Checkpoint Logic](#hover-checkpoint-logic)
    - [Mission 1 Grading Formula](#mission-1-grading-formula)
  - [7.2 Mission 2 - Surveillance and Follow](#72-mission-2---surveillance-and-follow)
    - [Mission 2 Scripts](#mission-2-scripts)
    - [Advanced VR Comfort and Cockpit Flight Camera (VRDroneFPV.cs)](#advanced-vr-comfort-and-cockpit-flight-camera-vrdronefpvcs)
    - [Enemy Drone AI Pathing](#enemy-drone-ai-pathing)
    - [Target Proximity Tracking and In-Place Reset](#target-proximity-tracking-and-in-place-reset)
    - [Mission 2 Grading Formula](#mission-2-grading-formula)
  - [7.3 Mission 3 - Autonomous Flight Planning](#73-mission-3---autonomous-flight-planning)
    - [Mission 3 Scripts](#mission-3-scripts)
    - [Minimap Table and Coordinate Transformation](#minimap-table-and-coordinate-transformation)
    - [Grid Snapping and Ghost Marker Placement](#grid-snapping-and-ghost-marker-placement)
    - [Autonomous Flight Execution](#autonomous-flight-execution)
    - [Mission 3 Grading Formula](#mission-3-grading-formula)
    - [Mission 3 Telemetry Keys](#mission-3-telemetry-keys)
  - [7.4 Mission 4 - Theory and Regulations Quiz](#74-mission-4---theory-and-regulations-quiz)
    - [Mission 4 Scripts](#mission-4-scripts)
    - [Data Model and Quiz Flow](#data-model-and-quiz-flow)
    - [Answer Validation, Feedback and Review Window](#answer-validation-feedback-and-review-window)
    - [Mission 4 Grading Formula](#mission-4-grading-formula)
  - [7.5 Mission 5 - Swarm Operations and Emergency Management](#75-mission-5---swarm-operations-and-emergency-management)
    - [Mission 5 Scripts](#mission-5-scripts)
    - [Swarm Drone State Machine](#swarm-drone-state-machine)
    - [Sector Assignment and Synchronized 4-Phase Pipeline](#sector-assignment-and-synchronized-4-phase-pipeline)
    - [Critical Battery Emergency System](#critical-battery-emergency-system)
    - [Mission 5 Grading Formula](#mission-5-grading-formula)
    - [Mission 5 Telemetry Keys](#mission-5-telemetry-keys)
- [8. Network Architecture](#8-network-architecture)
  - [8.1 Network Subsystem Singletons & Service Locator](#81-network-subsystem-singletons--service-locator)
  - [8.2 Network Configuration](#82-network-configuration)
  - [8.3 Authentication (AuthManager.cs)](#83-authentication-authmanagercs)
  - [8.4 Session Management (SessionManager.cs)](#84-session-management-sessionmanagercs)
    - [Create Learning Session](#create-learning-session)
    - [End Session and Submit Grade](#end-session-and-submit-grade)
  - [8.5 Real-Time Chat (ChatManager.cs)](#85-real-time-chat-chatmanagercs)
  - [8.6 Video Streaming via WebRTC WHIP (VideoStreamManager.cs)](#86-video-streaming-via-webrtc-whip-videostreammanagercs)
- [9. Learning Analytics - xAPI Statements](#9-learning-analytics---xapi-statements)
  - [Statement Structure](#statement-structure)
  - [Complete xAPI Statement Catalog](#complete-xapi-statement-catalog)
  - [xAPI Verb Reference](#xapi-verb-reference)
- [10. Telemetry System](#10-telemetry-system)
  - [WebSocket Connection and Protocol](#websocket-connection-and-protocol)
  - [Sub-Millisecond Background RTT Ping/Pong Loop (KPI1)](#sub-millisecond-background-rtt-pingpong-loop-kpi1)
  - [Telemetry Frame Structure (1 Hz)](#telemetry-frame-structure-1-hz)
  - [Telemetry Keys by Mission Provider](#telemetry-keys-by-mission-provider)
    - [AutonomousFlightController (Mission 3)](#autonomousflightcontroller-mission-3)
    - [SwarmManager (Mission 5)](#swarmmanager-mission-5)
- [11. Grading Summary](#11-grading-summary)
- [12. Script Reference](#12-script-reference)
  - [Directory Structure](#directory-structure)
  - [API Endpoint and Service Port Reference](#api-endpoint-and-service-port-reference)
- [13. Project Setup and Build Configuration](#13-project-setup-and-build-configuration)
  - [13.1 Unity Version Requirements](#131-unity-version-requirements)
  - [13.2 Required Packages](#132-required-packages)
  - [13.3 Player Settings (Meta Quest Target)](#133-player-settings-meta-quest-target)
  - [13.4 Mobile VR Optimization & Standards (Meta Quest 3S)](#134-mobile-vr-optimization--standards-meta-quest-3s)
- [14. Deployment Pipeline (Meta Quest 3S)](#14-deployment-pipeline-meta-quest-3s)
  - [Step 1: One-Time Bridge Setup](#step-1-one-time-bridge-setup)
  - [Step 2: First-Time Connection Check](#step-2-first-time-connection-check)
  - [Step 3: Deployment Script](#step-3-deployment-script)
  - [The Deployment Workflow](#the-deployment-workflow)

---

## 1. Project Overview

**DroneLabXR** is an enterprise-grade Virtual Reality serious game engineered for professional unmanned aerial vehicle (UAV) flight training. Built on Unity 6 and targeted specifically for the standalone Meta Quest 3S headset, the simulation immerses trainees across five progressive curriculum modules — ranging from fundamental manual flight aerodynamics to autonomous mission planning, theoretical aviation regulations, and multi-UAV swarm emergency coordination.

The simulation interfaces directly with a dedicated backend learning analytics infrastructure (`dlxrapitest` configured via `NetworkConfig.HOST`, default `100.111.91.101`). Learning events are recorded as standardized **Experience API (xAPI 1.0.3)** statements, flight telemetry is streamed via low-latency WebSockets with sub-millisecond round-trip time (RTT) tracking, first-person video is broadcasted via WebRTC WHIP, and bidirectional text communications operate through Socket.IO — providing instructors with live observation, telemetry analysis, and remote grading through a companion web dashboard.

### Key Features

| Feature | Technical Implementation | Pedagogical Purpose |
| :--- | :--- | :--- |
| **5 Progressive Missions** | Basic Flight → Pursuit Surveillance → Autonomous Planning → Regulations Quiz → Swarm Coordination | Step-by-step pilot certification curriculum |
| **Realistic Flight Physics** | Rigidbody physics with tilt force vectors, aerodynamic drag, and cosine tilt compensation | Authentic multirotor flight dynamics training |
| **VR Pre-Flight Briefing** | Universal holographic briefing card (`VRMissionBriefing.cs`) anchored in 3D space with pre-flight simulation freeze | Clarifies mission objectives, controls, and grading before flight |
| **Comfort \& Anti-Nausea** | Horizon stabilization, dynamic FOV vignette tunneling, visual rest reticle, and persistent screen fader | Eliminates VR simulator sickness during rapid flight maneuvers |
| **Tactile Haptic Feedback** | Universal OpenXR haptics (`VRHapticFeedback.cs`) for clicks, checkpoints, collisions, warnings, and alerts | Tactile physical reinforcement for pilot situational awareness |
| **xAPI Learning Analytics** | Automatic xAPI 1.0.3 statement emission to the FastAPI LRS endpoint (`:18000/xapi/statements`) | Standardized learning analytics and competency tracking |
| **Real-Time Telemetry** | Low-overhead WebSocket telemetry at 1 Hz with background RTT ping-pong monitoring | Real-time flight telemetry logging and KPI tracking |
| **WebRTC Video Streaming** | Hardware-optimized 720p 30fps WHIP stream to MediaMTX (`:18889`) with UDP media transport | Real-time cockpit observation on instructor dashboard |
| **Socket.IO Real-Time Chat** | Bidirectional Socket.IO v4 communication (`:15000`) displayed on a wrist-mounted HUD | Hands-free trainee-to-instructor mission communication |
| **Automated Dynamic Grading** | Per-mission mathematical grading algorithms submitted directly via REST (`PATCH /api/sessions/{id}`) | Objective scoring based on precision, tracking, and response time |

---

## 2. System Architecture

```mermaid
graph TB
    subgraph VR["Meta Quest 3S Standalone Client (Unity 6.3)"]
        GM[GameManager]
        DC[DroneController]
        MB[VRMissionBriefing]
        HF[VRHapticFeedback]
        SF[VRScreenFader]
        PO[XRPerformanceOptimizer]
        MM[Mission 1-5 Managers]
        
        subgraph NetClient["Network Client Subsystems"]
            AUTH[AuthManager & VRLoginManager]
            SESS[SessionManager]
            TEL[TelemetryManager]
            VSM[VideoStreamManager]
            CHAT[ChatManager]
            XAPI[xAPIManager]
        end
    end

    subgraph Server["Dedicated Backend Host (NetworkConfig.HOST: 100.111.91.101)"]
        API["FastAPI REST & Sessions (:18000)"]
        WS_TEL["WebSocket Telemetry & RTT Ping (:18000)"]
        LRS["xAPI Statement Sink (:18000)"]
        SIO["Socket.IO v4 Chat Server (:15000)"]
        MTX["MediaMTX WebRTC Server (:18889, UDP :18189)"]
        MOODLE["Moodle LMS Portal (:18080)"]
    end

    subgraph Web["Instructor Station"]
        DASH["React Instructor Dashboard (:3001)"]
    end

    AUTH -->|POST /auth/login| API
    SESS -->|POST /api/sessions| API
    SESS -->|PATCH /api/sessions/:id| API
    TEL -->|ws://...:18000/ws/telemetry| WS_TEL
    XAPI -->|POST /xapi/statements| LRS
    CHAT -->|Socket.IO v4| SIO
    VSM -->|POST /{roomKey}/whip| MTX
    
    DASH -->|REST API & Telemetry| API
    DASH -->|WHEP Video Playback| MTX
    DASH -->|Chat Comms| SIO
```

### Data Flow

1. **Authentication:** Trainee authenticates via `AuthManager` / `VRLoginManager` (`POST :18000/auth/login`) using Moodle student credentials, receiving a Bearer JWT token, user ID, display name, and learner email.
2. **Session Creation:** Upon entering any mission scene, `SessionManager` dispatches `POST :18000/api/sessions` with device telemetry metadata (`Quest 3S`, app version `1.4.0`), receiving a session UUID. A synchronized room key is established: `RoomKey = "session_" + SessionId`.
3. **Pre-Flight Briefing:** `VRMissionBriefing` automatically instantiates, freezing drone flight and enemy navigation, and displaying a holographic briefing card. The mission timer remains paused until the user confirms readiness.
4. **Active Flight Simulation:**
   - **Telemetry:** `TelemetryManager` maintains a background WebSocket connection, responding instantly to server ping probes (KPI1) and streaming 1 Hz drone spatial frames.
   - **Video Streaming:** `VideoStreamManager` negotiates a WebRTC WHIP session with MediaMTX, broadcasting stabilized 720p 30fps video over UDP.
   - **Communications:** `ChatManager` joins the session room over Socket.IO v4, routing instructor messages to the trainee's wrist display with haptic pulses.
   - **Learning Analytics:** `xAPIManager` dispatches standardized statements to the LRS on every milestone.
5. **Session Completion & Teardown:** Upon mission completion or abort, `GameManager` or the mission manager calculates the final score. `SessionManager` sends `PATCH :18000/api/sessions/{id}` with the grade and outcome (`completed`, `failed`, or `aborted`), cleans up network streams, and triggers `VRScreenFader` to fade to black before returning to the main menu.

---

## 3. Technology Stack

| Component | Technology | Version / Specification | Role in Architecture |
| :--- | :--- | :--- | :--- |
| **Game Engine** | Unity | 6000.3.25f1 (Unity 6.3 LTS) | Core simulation engine and rendering pipeline |
| **Target Hardware** | Meta Quest 3S | Snapdragon XR2 Gen 2, Android ARM64 | Standalone head-mounted display deployment target |
| **Render Pipeline** | Universal RP (URP) | 17.0.3 (Mobile RP Asset) | Single-pass instanced mobile forward rendering |
| **XR Framework** | XR Interaction Toolkit | 3.3.1 | VR controller tracking, interactables, and input bindings |
| **XR Runtime** | OpenXR Plugin | 1.17.0 (Oculus Touch Controller Profile) | Standardized hardware abstraction layer |
| **Input System** | Unity Input System | 1.13.1 | Action-based VR controller input handling (OpenXR Touch) |
| **Video Streaming** | Unity WebRTC | 3.0.0 (WHIP protocol) | Hardware-accelerated H.264 camera stream publishing |
| **Media Server** | MediaMTX | v1.x (Port 18889, Media UDP 18189) | Real-time WebRTC WHIP ingestion and WHEP dashboard relay |
| **Chat Protocol** | Socket.IO Client for Unity | EngineIO v4, WebSocket transport | Bidirectional wrist-mounted text communications (Port 15000) |
| **Backend Services** | FastAPI / Python | Port 18000 | REST API, session management, telemetry WS, and xAPI sink |
| **LMS Integration** | Moodle | Port 18080 | Student credentials and course tracking |
| **Web Dashboard** | React | Port 3001 | Instructor monitoring interface for live video and telemetry |
| **Analytics Standard** | Experience API (xAPI) | 1.0.3 (ADL conformance) | Standardized learning activity statements |

---

## 4. Scene Structure and Navigation

The game consists of 7 scenes arranged in a hub-and-spoke architecture:

```mermaid
graph LR
    Login["Login Scene"] -->|Authentication Success| Menu["Menu Scene"]
    Menu -->|Mission 1 Button| M1["Mission1 Scene"]
    Menu -->|Mission 2 Button| M2["Mission2 Scene"]
    Menu -->|Mission 3 Button| M3["Mission3 Scene"]
    Menu -->|Mission 4 Button| M4["Mission4 Scene"]
    Menu -->|Mission 5 Button| M5["Mission5 Scene"]
    
    M1 -->|Complete / Abort (Fade)| Menu
    M2 -->|Complete / Abort (Fade)| Menu
    M3 -->|Complete / Abort (Fade)| Menu
    M4 -->|Complete / Abort (Fade)| Menu
    M5 -->|Complete / Abort (Fade)| Menu
    
    Menu -->|B Button / Logout| Login
```

| Scene Name | Primary Script | Core Mechanics | Pedagogical Objective |
| :--- | :--- | :--- | :--- |
| `Login` | `VRLoginManager.cs` | 1-button dev login, Quest OS virtual keyboard, server configuration | Trainee authentication and JWT credential acquisition |
| `Menu` | `MainMenu.cs` | 3D tactile buttons, screen fader transitions, VR B-button exit | Mission curriculum selection and orientation |
| `Mission1` | `GameManager.cs` | Sky beacons, ring gates (`RingCheckpoint`), hover zones (`HoverCheckpoint`) | Throttle, pitch, roll, and hover altitude mastery |
| `Mission2` | `FollowMissionManager.cs` | Target tracking, FPV cockpit camera (`VRDroneFPV`), in-place reset | Surveillance flight and high-speed target pursuit |
| `Mission3` | `MapPlanner.cs` | Minimap table raycasting, grid snapping, autonomous flight execution | Waypoint planning and autonomous mission execution |
| `Mission4` | `QuizManager.cs` | 3D multiple-choice quiz interface, haptic audio feedback | EASA/FAA drone regulations and aerodynamic theory |
| `Mission5` | `SwarmManager.cs` | 3-drone sector assignment, synchronized pipeline, battery emergency | Multi-UAV coordination and emergency protocol execution |

### 4.1 Professional Scene Hierarchy Architecture & Tooling

To ensure strict engineering discipline, zero scene drift, and rapid level editing across development environments, all 7 project scenes conform to a standardized 6-category root hierarchy:

```
Scene Root
├── --- [MANAGEMENT] ---       (Network managers, EventSystems, Scene Transitioners, GameManager)
├── --- [LIGHTING & FX] ---     (Directional lights, Reflection Probes, Skyboxes, Post-Processing Volumes)
├── --- [ENVIRONMENT] ---       (City models, buildings, static obstacles, ground planes, boundaries)
├── --- [GAMEPLAY] ---          (Rings, checkpoints, waypoints, enemy drone AI, minimap table)
├── --- [PLAYER & ACTORS] ---   (XR Origin / VR Rig, DroneParentVR, physical drone entity)
└── --- [UI & CAMERAS] ---      (WorldSpace Canvases, StreamCamera, MiniMapCamera, Wrist Chat)
```

#### Hierarchy Architectural Principles
1. **Identity Parent Transforms:** Every category folder header is created as an empty GameObject with an absolute identity transform:
   $$\text{Position} = (0, 0, 0),\quad \text{Rotation} = (0, 0, 0),\quad \text{Scale} = (1, 1, 1)$$
   This ensures that nested child GameObjects maintain clean local coordinates identical to their true world positions, preventing nested scale distortions or unintended translation offsets.
2. **Preservation of World Space Coordinates:** Grouping GameObjects under parent folders uses `transform.SetParent(parent, worldPositionStays: true)`. This guarantees zero spatial shift or rotation jitter for placed environment assets, beacons, and spawn points.
3. **Automated Static Batching & Occlusion Culling:** Moving objects into `--- [ENVIRONMENT] ---` automatically flags static meshes with `StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic`. This merges static draw calls on the Meta Quest 3S's tiled mobile GPU and precomputes occlusion cells without requiring manual inspector tagging.

#### SceneHierarchyOrganizer Editor Tool
Located in the Unity Editor menu bar under **Tools > DroneLabXR**:
- **Organize Active Scene Hierarchy (`Tools > DroneLabXR > Organize Active Scene Hierarchy`):** Scans the open scene, creates any missing category headers with identity transforms, categorizes all root GameObjects into their target folders using keyword and component analysis, marks static geometry, and preserves complete Editor Undo history (`Undo.RegisterCreatedObjectUndo`, `Undo.SetTransformParent`).
- **Batch Organize All Scenes (`Tools > DroneLabXR > Organize All Scenes (Batch)`):** Sequentially opens, categorizes, validates, static-batches, and saves all 7 project scenes (`Login`, `Menu`, `Mission1` through `Mission5`) in a single automated pass.
- **Optimize Environment Static Batching (`Tools > DroneLabXR > Optimize Environment Static Batching (Active Scene)`):** Traverses all descendants of `--- [ENVIRONMENT] ---` and ensures `BatchingStatic` and `OccludeeStatic` are applied to all non-rigidbody mesh renderers.

---

## 5. Core Systems

### 5.1 Mission Base & Game Manager

#### MissionBase.cs — Unified Mission Lifecycle Pattern

**Script:** `MissionBase.cs` · **Pattern:** Template Method Pattern · **Interface:** `ITelemetryProvider`

All 5 curriculum missions inherit from `MissionBase`, enforcing an invariant execution structure across training modules while allowing concrete mission classes to override specific primitive hooks (`OnMissionStarted`, `CalculateFinalGrade`, `CalculateAbortGrade`, `OnMissionFinished`, `OnMissionAborted`):

```mermaid
graph TD
    INIT[Scene Loaded / Awake] --> ENFORCE_FPS[Lock 90 FPS Refresh on Quest 3S]
    ENFORCE_FPS --> START[StartMission: Record missionStartTime & Publish Event]
    START --> RUN[Mission Execution & VR Headset Polling]
    RUN -->|Right Controller B Button| ABORT[ExitMission: CalculateAbortGrade]
    RUN -->|Objectives Reached / Complete| FINISH[FinishMission: CalculateFinalGrade]
    ABORT --> SUBMIT[SubmitGradeAndExit via ServiceLocator]
    FINISH --> SUBMIT
    SUBMIT --> FADE[VRScreenFader FadeOut & Return to Menu]
```

- **Universal VR Abort System:** Constantly monitors Right-Hand VR Controller 'B' button (via pre-allocated buffer). Dismisses the session and safely returns to the Main Menu with partial credit without stalling the headset.
- **Service Locator Integration:** Dispatches grades through `ServiceLocator.TryGet<ISessionService>()` (or `SessionManager`), decoupling mission logic from backend networking.
- **Inherited Concrete Modules:**
  - Mission 1: `GameManager.cs` (`: MissionBase`)
  - Mission 2: `FollowMissionManager.cs` (`: MissionBase`)
  - Mission 3: `AutonomousFlightController.cs` (`: MissionBase`)
  - Mission 4: `QuizManager.cs` (`: MissionBase`)
  - Mission 5: `SwarmManager.cs` (`: MissionBase`)

#### GameManager.cs — Mission 1 Coordinator

**Script:** `GameManager.cs` · **Inherits:** `MissionBase` · **Pattern:** Per-Scene Singleton

Manages scoring, ring/hover checkpoints, and time penalties for Mission 1 (Basic Flight Training):

| Field / Method | Type / Signature | Description |
| :--- | :--- | :--- |
| `currentScore` | `int` | Number of objectives or checkpoints cleared |
| `maxScore` | `int` (default: 10) | Target objective count required for mission completion |
| `targetTimeInSeconds` | `float` (default: 60.0) | Standard completion time before time penalties apply |
| `penaltyPerSecondOver` | `float` (default: 0.5) | Grade points deducted per second spent beyond target time |
| `StartMissionTimer()` | `void` | Resets `missionStartTime` to the exact moment the briefing card is dismissed |
| `AddPoint()` | `void` | Increments score, updating HUD and calling `FinishMission()` when complete |
| `CalculateFinalGrade()` | `float` | Overrides `MissionBase` hook using score ratio and linear time penalties |

```csharp
// Exact Mission 1 grading calculation in GameManager.cs
protected override float CalculateFinalGrade()
{
    float timeTaken = Time.time - missionStartTime;
    float baseGrade = ((float)currentScore / maxScore) * 100f;
    float secondsOver = Mathf.Max(0f, timeTaken - targetTimeInSeconds);
    float timePenalty = secondsOver * penaltyPerSecondOver;
    return Mathf.Clamp(baseGrade - timePenalty, 0f, 100f);
}
```

---

### 5.2 Drone Controller - Flight Physics

**Script:** `DroneController.cs`

`DroneController` implements a full 6-DOF multirotor flight model driven by Unity's `Rigidbody` physics engine. All aerodynamic forces and torques are evaluated inside `FixedUpdate` to ensure deterministic behavior regardless of display framerate.

#### Input Processing and VR Flight Controls

Flight controls are exclusively driven by Meta Quest Touch controllers via OpenXR and the Strategy pattern (`VRTouchFlightInputStrategy`):

- **Left Controller Thumbstick:** Controls vertical climb/descent (Throttle) and yaw rotation. Proportional micro-haptic rumble provides tactile motor throttle feedback on the left controller.
- **Right Controller Thumbstick:** Controls cyclic pitch (forward/back) and lateral bank/strafe (roll).
- **Hardware Fallback:** If `InputActionReference` bindings are unassigned, direct OpenXR hardware feature polling (`UnityEngine.XR.CommonUsages.primary2DAxis`) acts as an immediate fallback.
- **Input Deadband:** An adjustable deadzone (default $0.20$) filters out analog thumbstick drift.

| Flight Channel | VR Controller Input (OpenXR Touch) | Aerodynamic Effect |
| :--- | :--- | :--- |
| **Throttle** | Left Thumbstick ▲ / ▼ | Vertical lift force along drone local Y-axis |
| **Yaw** | Left Thumbstick ◄ / ► | Angular rotation around world Y-axis |
| **Pitch** | Right Thumbstick ▲ / ▼ | Forward / backward tilt and lateral translation |
| **Roll** | Right Thumbstick ◄ / ► | Left / right bank tilt and lateral strafing |

#### Physics Parameters

| Parameter | Default | Units | Aerodynamic Role |
| :--- | :--- | :--- | :--- |
| `mass` | 1.0 | kg | Rigidbody inertial mass |
| `hoverThrust` | 9.81 | $\text{m/s}^2$ | Upward acceleration required to counteract Earth gravity ($1g$) |
| `maxThrust` | 20.0 | $\text{m/s}^2$ | Peak vertical thrust output at 100% throttle stick deflection |
| `thrustResponseTime` | 0.10 | s | `SmoothDamp` transition latency for motor spool-up |
| `maxTiltAngle` | 45.0 | degrees | Maximum flight controller pitch and roll angle limit |
| `tiltResponseTime` | 0.05 | s | `SmoothDamp` latency for attitude changes |
| `lateralForceMultiplier` | 30.0 | $\text{N}$ | Aerodynamic translation force generated by pitch/roll tilt |
| `yawSpeed` | 90.0 | $\text{deg/s}$ | Maximum yaw rate |
| `yawResponseTime` | 0.25 | s | `SmoothDamp` damping time for yaw rotation |
| `linearDragCoefficient` | 1.0 | — | Aerodynamic air resistance damping linear velocity |
| `angularDragCoefficient` | 3.0 | — | Aerodynamic air resistance damping rotational velocity |
| `inputDeadzone` | 0.20 | — | Central stick deadband to prevent analog drift |

#### Physics Application (FixedUpdate)

Every physics step executes five sequential stages:

1. **`ApplyThrust()`:** Evaluates target motor thrust via `Mathf.SmoothDamp`. To eliminate altitude drop when tilting into high-speed lateral flight, **cosine tilt compensation** divides target thrust by the cosine of the tilt angles:
   $$\text{tiltCompensation} = \frac{1}{\max(\cos(\theta_{\text{pitch}}) \times \cos(\theta_{\text{roll}}),\; 0.5)}$$
   $$\vec{F}_{\text{thrust}} = \vec{\text{up}} \times \text{currentThrust} \times \text{tiltCompensation}$$
2. **`ApplyTiltForces()`:** Calculates lateral aerodynamic translation forces from current pitch and roll deviations:
   $$\vec{F}_{\text{pitch}} = \vec{\text{forward}} \times \left( \frac{\theta_{\text{pitch}}}{\theta_{\text{max}}} \times \text{lateralForceMultiplier} \right)$$
   $$\vec{F}_{\text{roll}} = \vec{\text{right}} \times \left( -\frac{\theta_{\text{roll}}}{\theta_{\text{max}}} \times \text{lateralForceMultiplier} \right)$$
3. **`ApplyRotation()`:** Smoothly damps heading toward `targetYaw` without erratic torque spikes.
4. **`ApplyDrag()`:** Simulates atmospheric drag forces directly opposing velocity and angular velocity:
   $$\vec{F}_{\text{drag}} = -\vec{v} \times \text{linearDragCoefficient}$$
   $$\vec{\tau}_{\text{drag}} = -\vec{\omega} \times \text{angularDragCoefficient}$$
5. **`UpdateVisualRotation()`:** Interpolates the drone model's physical rotation to matching tilt angles via `Quaternion.Slerp`.

#### Flight Arming and Pre-Flight Lockdown

`DroneController` exposes `isFlightEnabled` and `SetFlightEnabled(bool enabled)`:
- When set to `false` during the pre-flight briefing, all stick inputs are ignored, thrust is locked to `hoverThrust`, and linear/angular velocities are zeroed out.
- When confirmed by the trainee, flight is instantly armed.

#### Collision Detection and Tactile Haptics

`OnCollisionEnter` evaluates impact force against obstacles:
```csharp
float impactForce = collision.relativeVelocity.magnitude;
float hapticStrength = Mathf.Clamp01(impactForce / 6f);
if (hapticStrength > 0.08f)
{
    VRHapticFeedback.TriggerBoth(hapticStrength, 0.10f);
}
```

---

### 5.3 Drone Border Control

**Script:** `DroneBorderControl.cs`

Constrains drone operations within safe geofenced training boundaries.

| Parameter | Default | Description |
| :--- | :--- | :--- |
| `minBounds` | $(-50, 0, -50)$ | Minimum allowable XYZ coordinates |
| `maxBounds` | $(50, 50, 50)$ | Maximum allowable XYZ coordinates |
| `bounceForce` | 5.0 | Inward impulse force applied upon perimeter contact |

**Geofence Enforcement:** Every `FixedUpdate`, if any axis coordinate exceeds limits, position is clamped, velocity along that axis is arrested, and an inward impulse force pushes the aircraft back toward the center of the training volume.

---

### 5.4 Drone Audio Systems

#### DroneEngineAudio.cs — 3D Engine Acoustics

**Script:** `DroneEngineAudio.cs`

Features a sophisticated dual-blended acoustic motor model configured for full 3D spatialization in VR:

$$\text{engineLoad} = \frac{\text{throttleFactor} \times 0.65 + \text{speedFactor} \times 0.35}{1.0}$$

- **Throttle Weight (0.65):** Reads `DroneController.MotorLoadRatio`, producing instant high-frequency propeller whine the moment the pilot punches the throttle stick.
- **Velocity Weight (0.35):** Scales with physical airspeed (`rb.linearVelocity.magnitude / 18.0`), sustaining high-speed flyby acoustics.
- **Pitch & Volume Interpolation:** Pitch smoothly shifts between `idlePitch` (0.75) and `maxPitch` (1.95) at `pitchSmoothSpeed` (8.0). Volume shifts between `minVolume` (0.35) and `maxVolume` (0.85) at `volumeSmoothSpeed` (6.0).
- **VR 3D Spatial Audio:** `spatialBlend = 1.0` (100% 3D spatialized), `spatialize = true`, Logarithmic rolloff ($1.5\text{m}$ min, $50\text{m}$ max distance), and realistic Doppler shift (`dopplerLevel = 1.0`). Loops continuously with realistic idle motor humming.

#### DroneWindAudio.cs — Procedural Aerodynamic Wind Rush

**Script:** `DroneWindAudio.cs`

Synthesizes dynamic aerodynamic airflow and slipstream audio that scales seamlessly with forward flight velocity:
- **Procedural DSP Mode (`OnAudioFilterRead`):** In the absence of an external audio file, generates real-time filtered white noise processed through a sweeping resonant biquad lowpass filter. Requires **zero MB** of external audio asset memory.
- **Cutoff Sweep:** Sweeps dynamically from a deep gentle breeze ($180\text{ Hz}$) up to a high-speed slipstream roar ($2200\text{ Hz}$) based on airspeed ($1.5\text{ m/s}$ to $16.0\text{ m/s}$).
- **VR Presence & Doppler:** Configured with `spatialBlend = 0.75` and `dopplerLevel = 0.5` to provide realistic acoustic head orientation in VR without overpowering flight engine hum.

---

### 5.5 Camera Systems

#### DroneFollow.cs - Third-Person Stream Camera

Attached to the dedicated stream camera (`StreamCamera`), providing stable, non-rotating third-person tracking for the WebRTC broadcast feed:

$$\vec{P}_{\text{target}} = \vec{P}_{\text{drone}} + \vec{O}_{\text{worldOffset}}$$
$$\vec{P}_{\text{cam}} = \text{Lerp}(\vec{P}_{\text{cam}}, \vec{P}_{\text{target}}, \text{followSpeed} \times \Delta t)$$

- **Rotation Locking (`lockRotation = true`):** The camera orientation is strictly locked to prevent disorienting camera spinning and orbiting when the drone pitches, rolls, or yaws.
- **Initial Yaw Alignment (`alignWithInitialDroneYaw = true`):** Aligns the camera's fixed world offset and view angle with the starting heading of the drone at mission launch, keeping the drone centered and framed.
- **Hierarchy Decoupling:** Automatically detaches from any parent GameObject in `Awake()` so physics collisions and drone rotational torque never induce jitter in the stream view.
- **Default Parameters:**
  - `localOffset`: $(0, 1.5, -5)$
  - `followSpeed`: $5.0$
  - `lockRotation`: `true`

#### StreamCamera - Live Stream Camera (VideoStreamManager)

A dedicated camera GameObject (`StreamCamera`) present in the training scenes used by `VideoStreamManager`:
- Automatically unparented from the drone at runtime and assigned `DroneFollow.cs` to prevent drone banking from tilting the broadcast feed.
- Stripped of expensive mobile rendering overhead (`allowHDR = false`, `allowMSAA = false`, shadow casters disabled) to preserve 90 FPS rendering on the Quest 3S.

---

### 5.6 VR and XR Subsystems

#### VRFlightHUD.cs — Diegetic VR FPV Flight Goggles OSD

**Script:** `VRFlightHUD.cs` · **Input:** Toggle via VR Left Controller `'Y'` button (Secondary Button) · **Active Scenes:** Manual Piloting Only (`Mission1`, `Mission2`)

Provides an authentic first-person flight instruments on-screen display (OSD) modeled after commercial DJI and Betaflight FPV goggles:
- **Mission-Specific Deployment:** The pilot FPV HUD is **automatically enabled exclusively in manual piloting missions (`Mission1` and `Mission2`)**. In `Mission3` (Autonomous Flight Planning), `Mission4` (Aviation Quiz), and `Mission5` (Swarm Operations), manual flight is locked out and the pilot HUD is suppressed/removed, preserving complete visual clarity for holographic map interaction and UI consoles.
- **Dynamic In-Flight Toggle:** During manual flight training (`Mission1` and `Mission2`), trainees can show or hide the FPV HUD at will by pressing the VR Left Controller `'Y'` button (Secondary Button).
- **Artificial Horizon & Pitch Ladder:** Real-time roll stabilization with a pitch ladder (`+15°` / `-15°`) showing immediate craft attitude.
- **Flight Speedometer:** Displays real-time airspeed in both $\text{m/s}$ and $\text{km/h}$ derived from Rigidbody velocity.
- **Ground Radar Altitude (AGL):** Employs downward raycasting to calculate true Above Ground Level height alongside absolute MSL altitude.
- **360° Digital Compass Tape:** Displays cardinal direction (`N`, `NE`, `E`, etc.) and heading in degrees ($000^\circ - 359^\circ$).
- **Throttle & Motor Load:** Instantaneous display of throttle stick input ($0 - 100\%$) and motor thrust load ratio.
- **Flight Status & Mode:** Displays active control strategy (`VR TOUCH`) and arming safety status (`ARMED` / `DISARMED`).
- **Zero-GC Pre-allocated Rendering:** Generates a lightweight WorldSpace Canvas attached directly to the VR camera. Utilizes reusable `StringBuilder` buffers to achieve **0 bytes** of heap allocation per frame.

#### VRComfortVignette.cs — Dynamic Peripheral Comfort Tunneling

**Script:** `VRComfortVignette.cs` · **Active Scenes:** Manual Piloting Only (`Mission1`, `Mission2`)

An anti-simulator-sickness system providing real-time field-of-view tunneling during rapid flight maneuvers (active exclusively during manual piloting in `Mission1` and `Mission2`):
- **Physiological Basis:** Constricts peripheral optical flow during high angular yaw rates ($> 0.4\text{ rad/s}$) and linear acceleration ($> 2.5\text{ m/s}$), preventing vestibular visual conflict while maintaining foveal clarity.
- **Procedural Radial Vignette:** Generates a procedural radial gradient texture ($256 \times 256$) at runtime with smoothstep edge falloff, requiring zero external texture assets.
- **Smooth Easing:** Interpolates alpha transparency using exponential smoothing to eliminate abrupt visual popping.

#### VRMissionBriefing.cs - Universal VR Pre-Flight Briefing

An automated, self-contained pre-flight orientation system that initializes in all mission scenes via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.

```mermaid
graph TD
    LOAD[Scene Loaded] --> AUTO[VRMissionBriefing Auto-Instantiates]
    AUTO --> FREEZE[Freeze Simulation: Disarm Player Flight & Pause AI]
    FREEZE --> CARD[Spawn Holographic Card 1.35m in Front of Headset]
    CARD --> ANCHOR[Anchor to XR Rig Transform with Zero Head Judder]
    ANCHOR --> WAIT{Player Confirms Ready?}
    WAIT -->|VR Trigger / Primary Button A| CONFIRM[ConfirmReadyAndLaunch]
    CONFIRM --> ARM[Arm Flight Controls, Unpause AI, Start Mission Timer]
    ARM --> HAPTIC[Haptic Success Pulse & Audio Chime]
    HAPTIC --> FADE[Fade Out Canvas & Destroy Briefing Object]
```

- **Spatial Rig Anchoring:** Spawns precisely $1.35\text{m}$ in front of the headset at eye-level ($\Delta y = -0.05\text{m}$) and parents directly to the XR Rig root transform. Normal head rotation does **not** move the card, eliminating visual swimming, ghosting, and VR motion sickness. If the trainee turns away by more than $60^\circ$ or moves beyond bounds, it smoothly re-centers.
- **Mission Content Generation:** Automatically parses active scene name and constructs a multi-section holographic card displaying mission badge, title, tactical objectives, VR controller controls scheme, and grading rules.
- **Simulation Interlock:**
  - Calls `DroneController.SetFlightEnabled(false)` to prevent premature takeoff.
  - Calls `EnemyDroneWaypoint.SetPaused(true)` in Mission 2.
  - Calls `GameManager.StartMissionTimer()` upon launch so briefing reading time never penalizes the student's grade.
- **Input Confirmation:** Listens for VR controller trigger pull or primary button (A) on Meta Quest Touch controllers.

#### VRHapticFeedback.cs - Universal Tactile Feedback

Static haptic engine providing tactile feedback across Meta Quest Touch controllers:

| Method | Target Hand | Amplitude | Duration | Semantic Usage |
| :--- | :--- | :--- | :--- | :--- |
| `Click()` | Right (configurable) | 0.25 | 0.03s | UI button press, toggle, waypoint placement |
| `Success()` | Both Hands | 0.65 | 0.12s | Checkpoint cleared, quiz answer correct, mission success |
| `Warning()` | Right (configurable) | 0.45 | 0.10s | Out-of-range alert, wrong answer, geofence approach |
| `Emergency()` | Both Hands | 0.95 | 0.25s | Drone crash, battery failure alarm, mission fail |
| `WristNotification()` | Left Hand | 0.35 | 0.08s | Instructor text message arrival on wrist HUD |
| `TriggerBoth(a, d)` | Both Hands | $0.0 - 1.0$ | variable | Custom impact collision rumble |

#### VRScreenFader.cs - Persistent VR Screen Fader

Universal comfort screen fader persisting across all scenes (`DontDestroyOnLoad`). Auto-bootstrapped via `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`.
- **Level Load Veil:** On every scene transition, initializes with alpha 1.0 (black screen), waits `stabilizeDelay = 0.4s` for shaders to warm and tracking to stabilize, then fades in over `0.8s`.
- **Public API:**
  - `VRScreenFader.FadeOut(float duration = 0.4f, Action onComplete = null)`
  - `VRScreenFader.FadeIn(float duration = 0.8f, Action onComplete = null)`
  - `VRScreenFader.FadeOutAndLoadScene(string sceneName, float duration = 0.4f)`

#### XRPerformanceOptimizer.cs - Quest 3S Performance Optimizer

Automated hardware optimization component running in the background:
- **Display Refresh Rate:** Enforces `Application.targetFrameRate = 90` and `Screen.sleepTimeout = SleepTimeout.NeverSleep`.
- **Camera Culling:** Clamps maximum camera far clipping plane to $200\text{m}$. Small city props (benches, signs, lights, fences, trash cans) are culled beyond $55\text{m}$ via `layerCullDistances["CityProps"]`.
- **Atmospheric Sky Fog:** Linear fog configured between $60\text{m}$ and $195\text{m}$ to smoothly blend geometry into the sky before the $200\text{m}$ clip plane.
- **Shadow Optimization:** Clamps real-time URP shadows to $32\text{m}$ to reduce draw calls.

#### WristChatSetup.cs - Wrist-Mounted Communications

Anchors the trainee's chat HUD canvas to the left VR controller hierarchy (`leftHandAnchor`), applying local positional and rotational offsets so trainees can view messages by glancing at their wrist.

#### XRCleanup.cs - Scene Transition Cleanup

Cleans up obsolete tracking components (`TrackedPoseDriver`, `XRController`) during scene unloads to prevent ghost inputs from corrupting subsequent training scenarios.

---

## 6. Menu and UI Systems

### MainMenu.cs - Mission Selection Hub

Manages trainee navigation across all curriculum modules.
- **Tactile Scene Loading:** Mission buttons load targets via `VRScreenFader.FadeOutAndLoadScene("MissionX", 0.4f)` accompanied by `VRHapticFeedback.Click()`.
- **VR Controller Shortcuts:**
  - VR Right Controller 'B' button exits the simulation.

### VRLoginManager.cs and AuthManager.cs - Authentication UI

Provides standalone headset authentication and instructor bypass:
- **1-Button Quick Login:** Pre-fills `defaultUsername = "student1"` and `defaultPassword = "Xr7-903bf3878e32d26c"` if inputs are left blank, enabling rapid lab testing.
- **Server Configuration:** Pre-fills `serverIpInput` with `NetworkConfig.HOST` (`100.111.91.101`).
- **Input Detection:** Right Controller 'A' button attempts login; Left Controller 'X'/'Y' enters offline guest mode; Right Controller 'B' button exits application.

### Tactile 3D Button Systems

| Script | Interaction Model | Features |
| :--- | :--- | :--- |
| `FancyButton.cs` | `XRSimpleInteractable` | Lightweight 3D VR interactable button firing `onActivate` events |
| `Fancy3DButtons.cs` | Direct Raycast / Physical Press | Dynamic material swapping (Normal, Hover, Pressed), physical spring depth depression, and audio chime |

---

## 7. Mission Design and Game Logic

### 7.1 Mission 1 - Basic Flight Training

> **Objective:** Master basic throttle, pitch, roll, and hover altitude control by navigating through aerial ring checkpoints and maintaining precision hovers.

#### Mission 1 Scripts

- `RingCheckpoint.cs`: Aerial pass-through gates with sky beacons.
- `HoverCheckpoint.cs`: Precision hover zones with AABB bounds checking.
- `GameManager.cs`: Score tracking, time penalty grading, and session completion.

#### Sky Beacon Navigation System

Both checkpoint types feature high-visibility procedural **Sky Beacons** (`beaconHeight = 40m`):
- Constructed from a lightweight 2-vertex `LineRenderer` with unlit URP materials.
- Reaches vertically into the sky (cyan for rings, amber for hover zones), subtly pulsing (`pulseBeacon = true`) to catch the trainee's peripheral vision and guide flight navigation.
- Automatically extinguishes when the objective is cleared.

#### Ring Checkpoint Logic

- Detection via `OnTriggerEnter` matching the `"Player"` tag.
- Switches ring material color to vibrant green, plays audio chime, triggers `VRHapticFeedback.Success()`, and sends an xAPI `progressed` statement.
- Supports chained sequence progression (`nextCheckpoint.SetActive(true)`).

#### Hover Checkpoint Logic

- **AABB Geometry Bounds Check:** Instead of relying on trigger physics which can experience jitter in VR, `HoverCheckpoint.cs` calculates the complete visible drone bounding box (`TryGetDroneBounds`) and evaluates `myCollider.bounds.Intersects(droneBounds)`.
- **Hover Hold:** Trainee must maintain position within the zone for `requiredHoverTime = 3.0s`. If the aircraft drifts outside, the timer resets to zero.
- Displays a 3D world-space countdown timer (`Hovering: X.Xs`). Upon success, displays `<color=green>SUCCESS!</color>`, triggers `VRHapticFeedback.Success()`, and activates the next objective.

#### Mission 1 Grading Formula

$$\text{Base Grade} = \left( \frac{\text{currentScore}}{\text{maxScore}} \right) \times 100$$
$$\text{Time Penalty} = \max(0,\; \text{timeTaken} - \text{targetTimeInSeconds}) \times \text{penaltyPerSecondOver}$$
$$\text{Final Grade} = \text{clamp}(\text{Base Grade} - \text{Time Penalty},\; 0,\; 100)$$

| Parameter | Default Value | Description |
| :--- | :--- | :--- |
| `maxScore` | 10 | Total checkpoints required |
| `targetTimeInSeconds` | 60.0 s | Target completion time (timer starts when briefing closes) |
| `penaltyPerSecondOver` | 0.5 pts/s | Grade reduction per second over target time |

---

### 7.2 Mission 2 - Surveillance and Follow

> **Objective:** Shadow a hostile reconnaissance drone through an urban district, maintaining proximity tracking within 20 meters without colliding with structures.

#### Mission 2 Scripts

- `FollowMissionManager.cs`: Tracking state machine, in-place reset, and scoring.
- `EnemyDroneWayPoint.cs`: Hostile drone waypoint pathing and velocity control.
- `VRDroneFPV.cs`: Anti-nausea cockpit FPV camera and comfort system.
- `DroneBorderControl.cs`: Extended urban boundary enforcement.

#### Advanced VR Comfort and Cockpit Flight Camera (VRDroneFPV.cs)

`VRDroneFPV` eliminates VR motion sickness through five integrated systems:
1. **Horizon Stabilization:** Pitch and roll are completely stripped from the camera rig base. The VR horizon stays perfectly level with the trainee's vestibular inner ear:
   $$\mathbf{R}_{\text{rig}} = \text{Quaternion.Euler}(0,\; \text{droneYaw},\; 0)$$
2. **Dual Perspective Modes:** Trainees toggle in real-time between **Cockpit FPV** (1:1 lock at drone canopy $+0.3\text{m}$ height, zero latency) and **3rd-Person Chase View** ($2.8\text{m}$ distance, $1.2\text{m}$ height, where the drone acts as a visual rest frame) via Left Controller Primary Button ('X') or Right Grip.
3. **Dynamic Comfort Tunneling (Vignette):** Automatically constricts peripheral vision during high linear speed ($> 2.5\text{ m/s}$) or rapid yaw turning ($> 23^\circ/\text{s}$), eliminating peripheral optical flow.
4. **Visual Rest Frame Reticle:** A stationary central HUD reticle provides an internal anchor point for the brain.
5. **Drone Mesh Culling:** Automatically hides player drone body geometry in FPV mode to prevent camera clipping, re-enabling it in 3rd-person chase mode.

#### Enemy Drone AI Pathing

- Traverses predefined city waypoints via `Vector3.MoveTowards` at configurable speed.
- Pauses for `waitTime` seconds at patrol nodes.
- Exposes `SetPaused(bool paused)` to freeze navigation during pre-flight briefing.

#### Target Proximity Tracking and In-Place Reset

- Evaluates distance $d = \|\vec{P}_{\text{player}} - \vec{P}_{\text{enemy}}\|$. In-range threshold is **$20.0\text{m}$**.
- **HUD Proximity Status:**
  - $d \le 20\text{m}$: `● FOLLOWING — {distance:F1}m` (White)
  - $d > 20\text{m}$: `[!] TARGET LOST — return in {remaining:F1}s` (Red) with `VRHapticFeedback.Warning()`
  - Enemy route complete: `[OK] HOLD POSITION…` (Green)
- **In-Place Reset (`ResetInPlace()`):** If the trainee remains out of range past `outOfRangeGracePeriod` ($3.0\text{s}$) or crashes, the mission resets the player and enemy drone to initial spawn points with `VRHapticFeedback.Emergency()` **without reloading the scene**, avoiding disorienting VR load hitches.

#### Mission 2 Grading Formula

$$\text{Final Grade} = \text{clamp}(\text{baseGrade} + \text{timeBonus},\; 0,\; 100)$$

$$\text{timeBonus} = \begin{cases} 
\text{maxTimeBonus} & \text{if } t \le \text{parTimeSeconds} \\
\text{maxTimeBonus} \times \left(1 - \frac{t - \text{parTimeSeconds}}{\text{maxTimeSeconds} - \text{parTimeSeconds}}\right) & \text{if } \text{parTimeSeconds} < t < \text{maxTimeSeconds} \\
0 & \text{if } t \ge \text{maxTimeSeconds}
\end{cases}$$

| Parameter | Default Value | Description |
| :--- | :--- | :--- |
| `baseGrade` | 80.0 pts | Base grade awarded for completing the patrol route |
| `maxTimeBonus` | 20.0 pts | Maximum bonus awarded for speed |
| `parTimeSeconds` | 60.0 s | Target time for maximum speed bonus |
| `maxTimeSeconds` | 120.0 s | Upper threshold beyond which speed bonus is zero |
| `maxFollowDistance` | 20.0 m | Maximum allowable distance before grace period activates |
| `outOfRangeGracePeriod` | 3.0 s | Allowable duration out of range before reset |

---

### 7.3 Mission 3 - Autonomous Flight Planning

> **Objective:** Plan an autonomous flight route by placing 3D waypoints onto a physical tactical minimap table, then launch the drone to execute the autonomous survey.

#### Mission 3 Scripts

- `MapPlanner.cs`: VR minimap table interaction, raycasting, and coordinate scaling.
- `AutonomousFlightController.cs`: Autonomous flight execution, scan cycles, and grading.

#### Minimap Table and Coordinate Transformation

The interactive table scales local minimap coordinates into 3D world space:

$$\vec{P}_{\text{world}} = \vec{P}_{\text{realWorldCenter}} + \left( (\vec{P}_{\text{miniPoint}} - \vec{P}_{\text{miniMapCenter}}) \times \text{scaleMultiplier} \right)$$
$$\vec{P}_{\text{world}}.y = \text{flightAltitude}$$

- `scaleMultiplier`: $50.0$
- `flightAltitude`: $10.0\text{m}$

#### Grid Snapping and Ghost Marker Placement

- Controller raycast against the table surface calculates grid-snapped coordinates ($\text{gridSize} = 0.05\text{m}$).
- A ghost marker smoothly interpolates (`Vector3.Lerp` at $15\text{s}^{-1}$) to the snapped position, eliminating visual jitter at grid boundaries.
- Pressing trigger instantiates a mini map pin, spawns a corresponding real-world waypoint, updates the `LineRenderer` flight trajectory, and pulses `VRHapticFeedback.Click()`.

#### Autonomous Flight Execution

1. **Strict Autonomous Control Lockdown:** In Mission 3, manual thumbstick flight controls on `DroneController` are locked out immediately upon scene initialization (`SetFlightEnabled(false)` and `enabled = false`). Direct stick input is strictly disabled; the drone maneuvers exclusively according to the waypoints planned on the tactical holographic table.
2. **Autonomous Trajectory Traversal:** When flight execution begins, the drone ascends to cruise altitude and navigates sequentially through each plotted waypoint coordinate via `Vector3.MoveTowards` at `flightSpeed` ($5.0\text{ m/s}$).
3. **Sensor Scans:** Executes a $360^\circ$ yaw scan at designated inspection points if `scanTimePerWaypoint > 0`, accompanied by haptic clicks on the VR controllers.
4. **Finish Line Arrival & Mission Completion:** The autonomous flight route concludes at the mission destination / finish line (`realFinalZone` / `FinishLine` trigger). Upon the drone entering the trigger volume or reaching the terminal waypoint coordinate:
   - `CompleteMissionSuccess()` is triggered automatically.
   - Physical velocities are clamped to zero (`rb.linearVelocity = Vector3.zero`, `rb.angularVelocity = Vector3.zero`), and gravity remains disabled (`rb.useGravity = false`), ensuring the drone achieves a rock-solid, stable stationary hover at the finish line without falling.
   - Manual piloting controls remain completely disarmed.
   - The trainee receives haptic success pulses (`VRHapticFeedback.Success()`).
   - Mission status is submitted via `FinishMission("completed")`, calculating the final grade and initiating the comfort screen fade back to the main menu.

#### Mission 3 Grading Formula

$$\text{Grade} = 100 - \text{Zone Miss Penalty} - \text{Inefficiency Penalty} - \text{Time Penalty}$$

- **Zone Miss Penalty:** Missed survey zones deduct $\frac{100}{N_{\text{zones}}}$ points each.
- **Inefficiency Penalty:** 5 points deducted per redundant waypoint exceeding target zone count.
- **Time Penalty:** 1 point deducted per second over `targetTimeSeconds`.

#### Mission 3 Telemetry Keys

| Key | Type | Description |
| :--- | :--- | :--- |
| `waypoints_added` | `int` | Number of waypoints currently plotted in the flight plan |
| `distance_from_final` | `string` | Distance remaining to the final destination waypoint (m) |

---

### 7.4 Mission 4 - Theory and Regulations Quiz

> **Objective:** Demonstrate theoretical knowledge of civil aviation regulations, airspace categories, and drone aerodynamics through an interactive 3D VR quiz interface.

#### Mission 4 Scripts

- `QuizDataModel.cs`: ScriptableObject data structure for questions and answers.
- `QuizManager.cs`: Question shuffling, answer verification, audio/haptic feedback, and grading.

#### Data Model and Quiz Flow

Questions are stored within `QuizDataModel` ScriptableObject assets (`Assets/Resources/QuizPack/QuizBank.json`):
```csharp
[System.Serializable]
public class QuestionData
{
    public string question_text;
    public string option_a;
    public string option_b;
    public string option_c;
    public string option_d;
    public string correct_answer; // "A", "B", "C", or "D"
}
```

#### Answer Validation, Feedback and Review Window

- Trainees select answers via the VR laser pointer and trigger click.
- **Correct Answer:** Selected button turns green, plays chime, triggers `VRHapticFeedback.Success()`, and increments score.
- **Incorrect Answer:** Selected button turns red, plays buzzer, triggers `VRHapticFeedback.Warning()`, and highlights the correct option in green.
- **Review Delay:** Enforces a 3.0-second delay (`NextQuestionRoutine`) allowing trainees to review the explanation before presenting the next question.

#### Mission 4 Grading Formula

$$\text{Grade} = \left( \frac{\text{Correct Answers}}{\text{Total Questions}} \right) \times 100$$

---

### 7.5 Mission 5 - Swarm Operations and Emergency Management

> **Objective:** Coordinate a multi-UAV swarm across 3 mission sectors, monitor synchronized survey sweeps, and execute emergency return-to-launch (RTL) protocols during a sudden battery failure on Drone 2.

#### Mission 5 Scripts

- `SwarmManager.cs`: Swarm pipeline synchronization, emergency timer, and scoring.
- `SwarmUIController.cs`: VR tactical sector assignment console and emergency recall button.

#### Swarm Drone State Machine

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> FlyingToSector: Launch Swarm
    FlyingToSector --> ReachedSector: Arrive
    ReachedSector --> Scanning: Begin 360° Sweep
    Scanning --> ScanComplete: Sweep Done
    ScanComplete --> ReturningToHover: Return Flight
    ReturningToHover --> ReachedHover: Above Base
    ReachedHover --> Landing: Descent
    Landing --> Landed: Touchdown
    Landed --> [*]

    FlyingToSector --> EmergencyRTL: Battery Alarm (RTL Pressed)
    Scanning --> EmergencyRTL: Battery Alarm (RTL Pressed)
    EmergencyRTL --> Landed: Independent Safe Landing
    
    FlyingToSector --> Crashed: Alarm Ignored (Timeout)
    Scanning --> Crashed: Alarm Ignored (Timeout)
    Crashed --> [*]
```

#### Sector Assignment and Synchronized 4-Phase Pipeline

- **Mutually Exclusive Assignment:** 3 Drones $\times$ 3 Sectors (A, B, C). Selecting Sector A for Drone 2 automatically strips Sector A from Drone 1.
- **Synchronized Execution:**
  - **Phase 1 (Fly to Sector):** All drones ascend to altitude ($y = 12.5\text{m}$) and navigate to sectors.
  - **Phase 2 (360° Scan):** Synchronized visual sweep at assigned coordinates.
  - **Phase 3 (Return to Hover):** Return flight back over individual launch pads.
  - **Phase 4 (Land):** Controlled vertical descent to touchdown.

#### Critical Battery Emergency System

- **Trigger:** At $t = 5.0\text{s}$ post-launch, Drone 2 experiences an unexpected battery depletion.
- **Alert State:** Red flashing HUD overlay, audio siren, and heavy vibration pulses (`VRHapticFeedback.Emergency()`).
- **Response Window:** $10.0\text{s}$ reaction window (`emergencyReactionTime`).
- **Success Path:** Trainee triggers "Return to Launch (RTL)":
  - Drone 2 detaches from the swarm pipeline, executes independent RTL, and lands safely.
  - Triggers `VRHapticFeedback.Success()`, emits xAPI `interacted` statement, and applies a scaled time penalty ($0 - 15\%$).
- **Failure Path:** Timer expires without trainee intervention:
  - Drone 2's flight coroutines are aborted, gravity is engaged, and the drone crashes physically to the ground.
  - Triggers `VRHapticFeedback.Emergency()`, emits xAPI `failed` statement, applies a flat **35% crash penalty** (final grade: 65%), and ends the mission.

#### Mission 5 Grading Formula

$$\text{Grade} = 100 - \text{Time Penalty} - \text{Crash Penalty}$$

$$\text{Time Penalty (Success)} = \left( \frac{\text{Actual Reaction Time}}{10.0\text{s}} \right) \times 15$$
$$\text{Crash Penalty (Failure)} = 35.0\text{ pts (if ignored)}$$

#### Mission 5 Telemetry Keys

| Key | Type | Description |
| :--- | :--- | :--- |
| `drone_1_state` | `string` | State of Drone 1 (e.g. `"FlyingToSector"`, `"Scanning"`, `"Landed"`) |
| `drone_2_state` | `string` | State of Drone 2 (e.g. `"EmergencyRTL"`, `"Landed"`) |
| `drone_3_state` | `string` | State of Drone 3 |
| `drone_1_sector` | `string` | Assigned sector index ($0, 1, 2$, or $-1$ if none) |
| `drone_2_sector` | `string` | Assigned sector index |
| `drone_3_sector` | `string` | Assigned sector index |
| `emergency_triggered`| `string` | `"true"` or `"false"` |
| `emergency_resolved` | `string` | `"true"` or `"false"` |

---

## 8. Network Architecture

### 8.1 Network Subsystem Singletons & Service Locator

All 5 network managers implement strongly-typed **Singletons** (`public static T Instance { get; private set; }`) with Unity lifecycle validation (`Awake` / `OnDestroy` guards), while simultaneously registering with the decoupled `ServiceLocator` (`Assets/Scripts/Core/Services/ServiceLocator.cs`):

| Subsystem | Singleton Accessor | Service Locator Interface | Scope / Persistence |
| :--- | :--- | :--- | :--- |
| **Authentication** | `AuthManager.Instance` | `IAuthService` | Global / Session Persistent (`DontDestroyOnLoad`) |
| **Session Control** | `SessionManager.Instance` | `ISessionService` | Per-Mission Training Session Lifecycle |
| **Video Streaming** | `VideoStreamManager.Instance` | `VideoStreamManager` | Active WebRTC WHIP / MediaMTX Stream |
| **Flight Telemetry**| `TelemetryManager.Instance` | `TelemetryManager` | High-Rate WebSocket Telemetry Dispatcher |
| **Wrist Chat** | `ChatManager.Instance` | `ChatManager` | Socket.IO v4 Trainee-Instructor Comms |

---

### 8.2 Network Configuration

**Script:** `NetworkConfig.cs` — Centralized static configuration for the backend host. All services (FastAPI REST API, WebSocket Telemetry, Socket.IO Chat, MediaMTX WebRTC WHIP video, and Moodle) operate on this single unified host IP:

| Parameter | Configuration Value | Protocol | Service Description |
| :--- | :--- | :--- | :--- |
| `HOST` | `100.111.91.101` | IP / Hostname | Primary server address (`dlxrapitest` on Tailscale VPN / LAN) |
| `MEDIAMTX_HOST` | Aliased to `HOST` | IP / Hostname | Aliased to `HOST` for backward compatibility; all video ingestion routes to `HOST` |
| `API_PORT` | `18000` | HTTP / REST | FastAPI backend for Authentication, Sessions, and xAPI |
| `TELEMETRY_PORT` | `18000` | WebSocket | High-frequency telemetry ingestion & RTT ping tracking |
| `CHAT_PORT` | `15000` | Socket.IO v4 | WebSocket text chat for instructor-trainee comms |
| `MEDIAMTX_WEBRTC_PORT` | `18889` | HTTP (WHIP/WHEP) | WebRTC signaling port (Media flows over UDP `18189`) |
| `MOODLE_HTTP_PORT` | `18080` / `80` | HTTP | Moodle student portal (Port 80 redirected to 18080 via systemd) |
| `XAPI_ACTIVITY_BASE` | `http://dronelabxr/activities/drone-serious-game` | URI | Constant xAPI activity IRI (independent of server IP) |

> [!NOTE]
> **Moodle HTTP Port 80 Redirect Service:**
> To provide direct web browser access for trainees and instructors without requiring manual `:18080` port entry, the server runs a persistent systemd service (`dronelabxr-port80-redirect.service`) that automatically forwards standard HTTP port 80 to Moodle's Docker container port 18080. Users can connect to Moodle at either `http://100.111.91.101/` or `http://100.111.91.101:18080/`.

---

### 8.3 Authentication (AuthManager.cs)

| Attribute | Specification |
| :--- | :--- |
| **Endpoint** | `POST http://{HOST}:18000/auth/login` |
| **Headers** | `Content-Type: application/json` |
| **Payload** | `{ "username": "student1", "password": "..." }` |
| **Response** | `{ "access_token": "...", "token": "...", "user": { "id": "...", "email": "...", "display_name": "...", "username": "...", "role": "..." } }` |
| **Storage** | `AuthManager.AccessToken`, `AuthManager.UserId`, `AuthManager.LearnerEmail`, `AuthManager.DisplayName` |
| **Timeout & Guard** | 10-second timeout, `isLoggingIn` flag to prevent double-click race conditions |

---

### 8.4 Session Management (SessionManager.cs)

#### Create Learning Session

Executed upon mission scene start (`SessionManager` automatically resolves `currentMissionId` from the active scene name, ensuring `Mission1` always transmits `mission_id: 1`):

| Attribute | Specification |
| :--- | :--- |
| **Endpoint** | `POST http://{HOST}:18000/api/sessions` |
| **Headers** | `Content-Type: application/json`, `Authorization: Bearer <AccessToken>` |
| **Payload** | `{ "mission_id": 1, "client_info": { "app_version": "1.4.0", "device": "Quest 3S" }, "learner_id": "<email>", "user_id": "<user_id>" }` |
| **Response** | `{ "id": "<session_uuid>" }` |
| **Derived Keys** | `SessionId = response.id`, `RoomKey = "session_" + SessionId` |

#### End Session and Submit Grade

Executed upon mission finish, failure, restart, or abort:

| Attribute | Specification |
| :--- | :--- |
| **Endpoint** | `PATCH http://{HOST}:18000/api/sessions/{SessionId}` |
| **Headers** | `Content-Type: application/json`, `Authorization: Bearer <AccessToken>` |
| **Payload** | `{ "completed": true, "outcome": "completed", "score": 92.5 }` |
| **Outcomes** | `"completed"` (goal achieved), `"failed"` (crashed/failed), `"aborted"` (restarted/exited) |
| **Lifecycle Guard** | `EndSessionAndSubmitGrade` accepts an optional `Action onComplete` callback, guaranteeing the HTTP PATCH request concludes before scene reloads/transitions execute. An `OnDestroy()` safety net issues an immediate synchronous emergency abort if a scene unload ever occurs while a session is still active. |
| **Teardown** | Calls `StopStreaming()`, `StopTelemetry()`, `StopChat()`; invokes `onComplete` callback or triggers `VRScreenFader` to fade to Menu |

---

### 8.5 Real-Time Chat (ChatManager.cs)

Operates via **Socket.IO v4** (`EngineIO.V4`) over WebSocket transport:

| Attribute | Specification |
| :--- | :--- |
| **Endpoint** | `http://{HOST}:15000` |
| **Handshake Auth** | `options.Auth = { "token": AuthManager.AccessToken }` |
| **Room Join** | `await client.EmitAsync("join", { "room": RoomKey, "token": AccessToken })` |
| **Incoming Event** | `client.On("message", ...)` parses `msg`, `text`, or `message` fields |
| **Thread Safety** | Enqueues messages to a `ConcurrentQueue<string>`; dequeued inside `Update()` |
| **Display Buffer** | Caps visible history to the latest 20 lines on the wrist HUD display |
| **Haptic Pulse** | Triggers `VRHapticFeedback.WristNotification()` on message arrival |
| **Outbound Event** | `client.EmitAsync("message", { "room": RoomKey, "message": text, "sender": username })` |

---

### 8.6 Video Streaming via WebRTC WHIP (VideoStreamManager.cs)

Publishes real-time drone video to MediaMTX running on the unified host using the **WebRTC-HTTP Ingestion Protocol (WHIP)**:

| Attribute | Specification |
| :--- | :--- |
| **Ingest Endpoint** | `POST http://{HOST}:18889/{RoomKey}/whip` |
| **Headers** | `Content-Type: application/sdp` |
| **Media Transport** | RTP over UDP port `18189` |
| **Resolution** | `Res720p` ($1280 \times 720$) or `Res540p` ($960 \times 540$) |
| **Bitrate Control** | Clamped to $1.5\text{ Mbps}$ (min $0.75\text{ Mbps}$) to prevent bufferbloat and latency |
| **Framerate** | Fixed $30\text{ FPS}$ |
| **Camera Stabilization** | Dynamically unparents `StreamCamera` from the drone body and attaches `DroneFollow.cs` |
| **Session Teardown** | Captures WHIP `Location` header; sends HTTP `DELETE` to terminate active peer connection |

```mermaid
sequenceDiagram
    participant Unity as Unity (Quest 3S)
    participant MTX as MediaMTX (:18889)
    participant Dash as Web Dashboard (:3001)

    Unity->>Unity: Create RenderTexture (720p, 30fps)
    Unity->>Unity: Initialize RTCPeerConnection & VideoStreamTrack
    Unity->>Unity: Generate SDP Offer (Vanilla ICE candidates)
    Unity->>MTX: POST /{roomKey}/whip (application/sdp)
    MTX-->>Unity: 201 Created (SDP Answer + Location Header)
    Unity->>Unity: SetRemoteDescription(SDP Answer)
    Note over Unity,MTX: Live Video RTP active over UDP 18189
    
    Dash->>MTX: POST /{roomKey}/whep (SDP Offer)
    MTX-->>Dash: 201 Created (SDP Answer)
    Note over MTX,Dash: Instructor receives live feed
```

---

## 9. Learning Analytics - xAPI Statements

All training events emit **xAPI 1.0.3** statements to the FastAPI LRS sink:

| Attribute | Specification |
| :--- | :--- |
| **Endpoint** | `POST http://{HOST}:18000/xapi/statements` |
| **Headers** | `Content-Type: application/json`, `Authorization: Bearer <AccessToken>` |
| **Retry Policy** | 10-second timeout; automatic retry after 2 seconds upon connection failure |

### Statement Structure

```json
{
  "session_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "statement": {
    "actor": {
      "mbox": "mailto:student1@student.com",
      "name": "Student One",
      "objectType": "Agent"
    },
    "verb": {
      "id": "http://adlnet.gov/expapi/verbs/progressed",
      "display": { "en-US": "progressed" }
    },
    "object": {
      "id": "http://dronelabxr/activities/drone-serious-game/mission-1/checkpoint",
      "definition": {
        "name": { "en-US": "Ring Checkpoint Passed" }
      },
      "objectType": "Activity"
    }
  }
}
```

### Complete xAPI Statement Catalog

| Module | Event Trigger | Verb ID | Activity ID Suffix | Activity Display Name |
| :--- | :--- | :--- | :--- | :--- |
| **Menu** | Mission selected | `initialized` | `/mission-{N}` | Mission {N} Selected |
| **All** | Scene loaded | `launched` | `/mission-{N}` | Mission {N} Started |
| **Mission 1** | Ring gate passed | `progressed` | `/mission-1/checkpoint` | Ring Checkpoint Passed |
| **Mission 1** | Hover zone passed | `progressed` | `/mission-1/hover-checkpoint` | Hover Checkpoint Passed |
| **Mission 2** | Pursuit finished | `completed` | `/mission-2` | Mission 2 Completed |
| **Mission 3** | Waypoint placed | `interacted` | `/mission-3/waypoint` | Added Waypoint |
| **Mission 3** | Flight launched | `interacted` | `/mission-3/launch` | Autonomous Flight Launched |
| **Mission 3** | Flight finished | `completed` | `/mission-3` | Mission 3 Completed |
| **Mission 4** | Question answered | `answered` | `/mission-4/question-{N}` | Quiz Question {N} |
| **Mission 4** | Quiz completed | `completed` | `/mission-4` | Mission 4 Completed |
| **Mission 5** | Battery alarm fires | `experienced` | `/emergency` | Swarm Emergency Triggered |
| **Mission 5** | Emergency RTL recall | `interacted` | `/emergency` | Swarm Emergency Resolved |
| **Mission 5** | Emergency ignored (crash) | `failed` | `/emergency` | Swarm Emergency Ignored |

### xAPI Verb Reference

All verbs adhere strictly to the ADL standard:
- `http://adlnet.gov/expapi/verbs/initialized`
- `http://adlnet.gov/expapi/verbs/launched`
- `http://adlnet.gov/expapi/verbs/progressed`
- `http://adlnet.gov/expapi/verbs/interacted`
- `http://adlnet.gov/expapi/verbs/completed`
- `http://adlnet.gov/expapi/verbs/answered`
- `http://adlnet.gov/expapi/verbs/experienced`
- `http://adlnet.gov/expapi/verbs/failed`

---

## 10. Telemetry System

**Script:** `TelemetryManager.cs` · **Interface:** `ITelemetryProvider`

### WebSocket Connection and Protocol

Telemetry streams over dedicated WebSockets using native .NET `ClientWebSocket`:
- **Endpoint:** `ws://{HOST}:18000/ws/telemetry?session_id={SessionId}&token={AccessToken}`
- Connects asynchronously on session initialization, terminating cleanly on mission end.

### Sub-Millisecond Background RTT Ping/Pong Loop (KPI1)

To accurately measure network latency (KPI1) without frame-timing distortions:
- A dedicated background task (`ReceiveLoop`) runs on a separate worker thread.
- Upon receiving a server ping:
  ```json
  { "type": "ping", "seq": 42, "server_time": "..." }
  ```
- Immediately transmits a pong response directly from the background socket buffer without passing through Unity's main thread:
  ```json
  { "type": "pong", "seq": 42 }
  ```

### Telemetry Frame Structure (1 Hz)

Every second, `SendTelemetryFrame` calculates genuine rendering performance and spatial coordinates:

```json
{
  "session_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "client_ts": "2026-10-08T11:45:00.000Z",
  "pos_x": 12.500,
  "pos_y": 8.300,
  "pos_z": -4.100,
  "rot_x": 0.0000,
  "rot_y": 0.7071,
  "rot_z": 0.0000,
  "rot_w": 0.7071,
  "frame_rate": 89.9,
  "battery_level": 95,
  "mtp_ms": 18.2,
  "mtp_source": "xr_meta_performance_metrics",
  "event_type": "status",
  "event_data": {
    "waypoints_added": "3",
    "distance_from_final": "12.50",
    "motion_to_photon": "18.2",
    "mtp_source": "xr_meta_performance_metrics"
  }
}
```

- `frame_rate`: Calculated honestly from actual frames rendered divided by elapsed real time.
- `battery_level`: Hardware battery percentage from `SystemInfo.batteryLevel`.
- `mtp_ms`: Motion-to-photon latency in milliseconds queried from OpenXR `XR_META_performance_metrics` / `XRDisplaySubsystem` (KPI3, target $\le$ 25ms).
- `mtp_source`: Origin label for the latency measurement (`"xr_meta_performance_metrics"` or `"xr_display_timing"`).
- `event_data`: Serialized key-value dictionary provided by any active `ITelemetryProvider`, plus legacy fallback telemetry keys.

### Telemetry Keys by Mission Provider

#### AutonomousFlightController (Mission 3)

| Key | Type | Description |
| :--- | :--- | :--- |
| `waypoints_added` | `int` | Number of waypoints currently plotted in the flight plan |
| `distance_from_final` | `string` | Distance remaining to the final destination waypoint (m) |

#### SwarmManager (Mission 5)

| Key | Type | Description |
| :--- | :--- | :--- |
| `drone_1_state` | `string` | Operational state of Drone 1 |
| `drone_2_state` | `string` | Operational state of Drone 2 |
| `drone_3_state` | `string` | Operational state of Drone 3 |
| `drone_1_sector` | `string` | Assigned sector for Drone 1 |
| `drone_2_sector` | `string` | Assigned sector for Drone 2 |
| `drone_3_sector` | `string` | Assigned sector for Drone 3 |
| `emergency_triggered` | `string` | `"true"` or `"false"` |
| `emergency_resolved` | `string` | `"true"` or `"false"` |

---

## 11. Grading Summary

| Mission | Mathematical Grading Formula | Parameters | Max Score |
| :--- | :--- | :--- | :--- |
| **Mission 1** | $\text{clamp}\left(\frac{\text{Score}}{\text{MaxScore}} \times 100 - \max(0, t - 60) \times 0.5,\; 0,\; 100\right)$ | $\text{MaxScore} = 10$, $\text{Target} = 60\text{s}$, $\text{Penalty} = 0.5\text{ pts/s}$ | 100% |
| **Mission 2** | $\text{clamp}(80 + \text{TimeBonus},\; 0,\; 100)$ | $\text{Base} = 80\text{ pts}$, $\text{MaxBonus} = 20\text{ pts}$, $\text{Par} = 60\text{s}$, $\text{Max} = 120\text{s}$ | 100% |
| **Mission 3** | $\text{clamp}\left(100 - \frac{100 \times \text{Misses}}{N} - 5 \times \text{ExtraWaypoints} - \text{OverTime},\; 0,\; 100\right)$ | $N = \text{Zones}$, $5\text{ pts/extra WP}$, $1\text{ pt/sec over}$ | 100% |
| **Mission 4** | $\left( \frac{\text{Correct Answers}}{\text{Total Questions}} \right) \times 100$ | Standard percentage score | 100% |
| **Mission 5** | $100 - \left( \frac{t_{\text{react}}}{10.0\text{s}} \times 15 \right)$ (Resolved) $\quad\|\quad$ $100 - 35 = 65\%$ (Crash) | $15\text{ pts max time penalty}$; $35\text{ pts flat crash penalty}$ | 100% |

All grades are submitted via `SessionManager.EndSessionAndSubmitGrade(score, outcome)` and committed to the backend database.

---

## 12. Script Reference

### Directory Structure

```text
Assets/Scripts/
├── Cameras/
│   └── DroneFollow.cs              # Third-person smooth follow camera
├── Core/
│   ├── DroneBorderControl.cs       # 3D boundary collision geofencing
│   ├── DroneController.cs          # 6-DOF aerodynamic flight physics & VR Touch input
│   ├── DroneEngineAudio.cs         # Dual-blended motor load & VR 3D spatial audio
│   ├── DroneWindAudio.cs           # Procedural DSP aerodynamic wind rush synthesizer
│   ├── FlightInput/
│   │   ├── IFlightInputStrategy.cs # Strategy interface for flight input
│   │   └── VRTouchFlightInputStrategy.cs # OpenXR Touch controller flight input strategy
│   ├── GameManager.cs              # Per-scene singleton score & time grading manager
│   ├── MissionBase.cs              # Template Method lifecycle pattern for missions
│   ├── MissionEventBus.cs          # Decoupled static event broker
│   └── Services/                   # Service locator and core interfaces
├── Editor/
│   ├── SpriteProcessor.cs          # Editor sprite asset post-processor
│   └── URPMaterialFixer.cs         # URP shader material repair utility
├── Menu/
│   ├── Fancy3DButtons.cs           # Advanced tactile 3D button with depth spring animation
│   ├── FancyButton.cs              # Simple XR interactable button
│   └── MainMenu.cs                 # Curriculum hub selection screen with screen fader
├── Mission1/
│   ├── HoverCheckpoint.cs          # Precision hover zone with AABB bounds checking & sky beacon
│   └── RingCheckpoint.cs           # Aerial pass-through ring gate with sky beacon
├── Mission2/
│   ├── EnemyDroneWayPoint.cs       # Hostile drone AI pathing & waypoint speed control
│   ├── FollowMissionManager.cs     # Surveillance state machine, in-place reset & grading
│   └── VRDroneFPV.cs               # Anti-nausea FPV cockpit camera, horizon leveling & vignette
├── Mission3/
│   ├── AutonomousFlightController.cs # Autonomous navigation execution, scan routines & telemetry
│   └── MapPlanner.cs               # Minimap table raycast plotting & grid snapping
├── Mission4/
│   ├── QuizDataModel.cs            # ScriptableObject data structure for quiz questions
│   └── QuizManager.cs              # Quiz flow controller, answer validation & review timer
├── Mission5/
│   ├── SwarmManager.cs             # 3-drone swarm pipeline, battery emergency & grading
│   └── SwarmUIController.cs        # Tactical sector console & emergency RTL recall button
├── Network/
│   ├── Login/
│   │   ├── AuthManager.cs          # REST login authentication & JWT token management
│   │   ├── NetworkConfig.cs        # Centralized server IP, ports, and endpoint URLs
│   │   └── VRLoginManager.cs       # Standalone VR login screen with 1-button dev bypass
│   └── PerMission/
│       ├── ChatManager.cs          # Socket.IO v4 real-time text communications
│       ├── ITelemetryProvider.cs   # Interface for mission-specific telemetry dictionaries
│       ├── SessionManager.cs       # Session lifecycle (POST create / PATCH grade submit)
│       ├── TelemetryManager.cs     # WebSocket telemetry streaming & background RTT ping-pong
│       ├── VideoStreamManager.cs   # WebRTC WHIP H.264 video streaming to MediaMTX
│       └── xAPIManager.cs          # Experience API (xAPI 1.0.3) statement dispatcher
├── Editor/
│   └── SceneHierarchyOrganizer.cs  # Standard 6-category hierarchy batch organizer & static batching tool
└── XR/
    ├── VRHapticFeedback.cs         # Universal static tactile feedback API for Meta Quest
    ├── VRMissionBriefing.cs        # Universal holographic pre-flight briefing & simulation freeze
    ├── VRScreenFader.cs            # Persistent comfort screen fader (fade to black)
    ├── WristChatSetup.cs           # Left-wrist chat HUD canvas anchoring
    ├── XRCleanup.cs                # Scene transition tracking cleanup
    └── XRPerformanceOptimizer.cs   # Quest 3S 90 FPS lock, shadow clamp & city prop distance culling
```

### API Endpoint and Service Port Reference

All services operate on the unified server host (`NetworkConfig.HOST`, default `100.111.91.101`):

| Endpoint URL / Path | Port | Protocol | Method / Event | Function | Authorization |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `http://HOST:18000/auth/login` | 18000 | HTTP | POST | User authentication | None |
| `http://HOST:18000/api/sessions` | 18000 | HTTP | POST | Create training session | Bearer JWT |
| `http://HOST:18000/api/sessions/{id}` | 18000 | HTTP | PATCH | End session & submit grade | Bearer JWT |
| `http://HOST:18000/xapi/statements` | 18000 | HTTP | POST | Emit xAPI 1.0.3 statement | Bearer JWT |
| `ws://HOST:18000/ws/telemetry` | 18000 | WebSocket | Duplex | 1 Hz telemetry stream & RTT ping | Token query param |
| `http://HOST:15000` | 15000 | Socket.IO v4 | WebSocket | Join room & chat messaging | Handshake token |
| `http://HOST:18889/{roomKey}/whip` | 18889 | HTTP | POST | WebRTC WHIP video ingest | None |
| `http://HOST:18889/{roomKey}/whep` | 18889 | HTTP | POST | WebRTC WHEP video playback | None |
| `rtp://HOST:18189` | 18189 | UDP | RTP | Raw WebRTC media stream | Negotiated SDP |
| `http://HOST:18080` (or `http://HOST:80`) | 18080 / 80 | HTTP | Web | Moodle student portal (Port 80 redirected via systemd) | LMS session |
| `http://HOST:3001` | 3001 | HTTP | Web | Instructor monitoring dashboard | Dashboard login |

---

## 13. Project Setup and Build Configuration

### 13.1 Unity Version Requirements

- **Unity Version:** Unity 6.3 LTS (`6000.3.25f1`)
- **Target Platform:** Android (Meta Quest 3S)
- **Required Modules:** Android Build Support, Android SDK & NDK Tools, OpenJDK

### 13.2 Required Packages

- **XR Interaction Toolkit (3.3.1):** Core VR interaction framework.
- **OpenXR Plugin (1.17.0):** OpenXR runtime for Meta Quest.
- **Unity WebRTC (3.0.0):** Hardware-accelerated video streaming.
- **SocketIOClient (EngineIO v4):** Real-time text communications.
- **Unity Input System (1.13.1):** Action-based VR controller input.
- **Universal RP (17.0.3):** Mobile-optimized render pipeline.

### 13.3 Player Settings (Meta Quest Target)

In `ProjectSettings/ProjectSettings.asset` and Player Settings:
- **Scripting Backend:** IL2CPP
- **Target Architecture:** ARM64 (disable ARMv7)
- **Target Frame Rate:** 90 FPS
- **Texture Compression:** ASTC
- **XR Plug-in Management:** OpenXR enabled under Android tab with **Oculus Touch Controller Profile** active.

### 13.4 Mobile VR Optimization & Standards (Meta Quest 3S)

To sustain a rock-solid **90 FPS** refresh rate without thermal throttling or frame drops on the Snapdragon XR2 Gen 2 mobile chipset, DroneLabXR implements the following architectural rendering and scene rules:

1. **SSAO (Screen Space Ambient Occlusion) Removal:**
   - In Universal Render Pipeline (URP), Screen Space Ambient Occlusion imposes substantial multi-pass fragment shader overhead that triggers severe fill-rate bottlenecks on tile-based deferred renderers (TBDR).
   - SSAO has been completely removed from renderer assets (`Assets/Settings/PC_Renderer.asset` and mobile pipelines), fulfilling Meta Quest OpenXR compliance guidelines and reducing GPU frame times by $\approx 2.5\text{ ms}$.

2. **Automated Static Batching & Occlusion Culling:**
   - All static environment geometry (city blocks, industrial containers, tarmac roads, light poles) is automatically organized under `--- [ENVIRONMENT] ---` and tagged with `StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic`.
   - This allows Unity's runtime batching to combine hundreds of environment meshes into unified draw calls while enabling aggressive frustum and occlusion culling in dense urban corridors.

3. **Single AudioListener Enforcement:**
   - Unity's audio engine allows only one active `AudioListener` per scene; redundant listeners generate console warnings and trigger software audio mix penalties.
   - All auxiliary streaming cameras (`FPVStream1-3`, `MiniMapCamera`, follow cameras) have their `AudioListener` components strictly disabled or stripped. Audio listening is strictly bound to the trainee's VR head tracked camera (`Main Camera` under `XR Origin`).

4. **100% Inspector Tooltip & Range Coverage:**
   - All 239 serialized fields across the 15 core and mission-specific scripts are equipped with human-readable `[Tooltip("...")]` annotations and explicit mathematical boundaries (`[Range(min, max)]`).
   - This provides immediate documentation within the Unity Inspector, preventing accidental configuration errors (such as out-of-bounds PID constants or invalid scale multipliers) during level design.

---

## 14. Deployment Pipeline (Meta Quest 3S)

To deploy builds without running the heavy Unity Editor on remote machines, the project utilizes an Android Debug Bridge (ADB) deployment bridge on the ORO Testbed.

### Step 1: One-Time Bridge Setup

Run on the ORO Testbed to install ADB and grant USB permissions:

```bash
#!/bin/bash
echo "Installing ADB..."
sudo apt update
sudo apt install -y android-tools-adb android-tools-fastboot
sudo usermod -aG plugdev $USER
echo "Setup complete! Re-login to apply group permissions."
```

### Step 2: First-Time Connection Check

1. Connect the Meta Quest 3S to the deployment host via USB-C.
2. Put the headset on and accept the prompt: **"Allow USB Debugging from this computer? (Always allow)"**.
3. Verify connection via `adb devices`.

### Step 3: Deployment Script

Saved as `push_to_quest.sh` on the deployment host:

```bash
#!/bin/bash
APK_NAME="DroneLabXR.apk"
PACKAGE_NAME="gr.uop.DroneLabXR"
ACTIVITY_NAME="com.unity3d.player.UnityPlayerActivity"

if [ ! -f "$APK_NAME" ]; then
    echo "ERROR: Cannot find $APK_NAME! Upload it via SFTP first."
    exit 1
fi

echo "Installing $APK_NAME on Meta Quest..."
adb install -r "$APK_NAME"
if [ $? -ne 0 ]; then
    echo "ERROR: Installation failed."
    exit 1
fi

echo "Launching application in headset..."
adb shell am start -n "$PACKAGE_NAME/$ACTIVITY_NAME"
echo "SUCCESS! Simulation is running."
```

### The Deployment Workflow

```mermaid
graph LR
    BUILD[Unity Editor: Build APK] --> SFTP[SFTP APK to Testbed]
    SFTP --> DEPLOY[Execute push_to_quest.sh]
    DEPLOY --> QUEST[Simulation Runs on Quest 3S]
```

---

> **Document Version:** 2.0 (Post-Revamp Release)  
> **Last Updated:** October 2026  
> **Engine:** Unity 6.3 LTS (6000.3.25f1)  
> **Target Hardware:** Meta Quest 3S (Snapdragon XR2 Gen 2, Standalone Android ARM64)
