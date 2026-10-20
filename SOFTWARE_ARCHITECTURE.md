# DroneLabXR — Software Architecture & Engineering Specification

> **Document Type:** Software Architecture Document (SAD)  
> **System:** DroneLabXR — VR Serious Game for Drone Pilot Training  
> **Target Hardware:** Meta Quest 3 / Quest 3S (Snapdragon XR2 Gen 2)  
> **Platform & Engine:** Unity 6.3 LTS (6000.3.25f1) · C# 9.0 / .NET Standard 2.1 · URP  
> **Quality Standard:** SonarQube Clean Code Guidelines · ISO/IEC 25010 Quality Model · **Quality Gate: Rating A**

---

## 1. Architectural Overview

DroneLabXR is engineered as a **modular, decoupled, event-driven serious game**. It separates flight physics, input abstractions, mission lifecycle orchestration, and cloud networking into clear architectural layers.

```mermaid
graph TD
    subgraph Layer1["1. Presentation & VR/XR Layer"]
        XROrigin["XR Origin & Tracked Pose Driver"]
        VRBriefing["VRMissionBriefing"]
        VRHUD["VRFlightHUD (Diegetic OSD)"]
        VRVignette["VRComfortVignette"]
        VRHaptics["VRHapticFeedback Engine"]
    end

    subgraph Layer2["2. Input Strategy Layer"]
        IFlightInput["IFlightInputStrategy"]
        VRStrategy["VRTouchFlightInputStrategy (OpenXR Touch)"]
        IFlightInput --> VRStrategy
    end

    subgraph Layer3["3. Flight & Core Physics Layer"]
        DroneCtrl["DroneController (Aerodynamics & Damping)"]
        DroneBorder["DroneBorderControl (Geofencing)"]
        EngineAudio["DroneEngineAudio (3D Spatial Blending)"]
        WindAudio["DroneWindAudio (Procedural DSP)"]
    end

    subgraph Layer4["4. Mission Orchestration Layer (Template Method)"]
        MissionBase["MissionBase (Template Method Pattern)"]
        M1["GameManager (Mission 1)"]
        M2["FollowMissionManager (Mission 2)"]
        M3["AutonomousFlightController (Mission 3)"]
        M4["QuizManager (Mission 4)"]
        M5["SwarmManager (Mission 5)"]
        MissionBase --> M1
        MissionBase --> M2
        MissionBase --> M3
        MissionBase --> M4
        MissionBase --> M5
    end

    subgraph Layer5["5. Decoupling & Event Bus Layer"]
        ServiceLoc["ServiceLocator (Dependency Injection)"]
        EventBus["MissionEventBus (Observer Pattern)"]
    end

    subgraph Layer6["6. Network & Ingestion Layer (Singletons)"]
        AuthMgr["AuthManager (Global Singleton / REST)"]
        SessMgr["SessionManager (Active Session Singleton / REST)"]
        VideoMgr["VideoStreamManager (WebRTC WHIP / MediaMTX)"]
        TelemMgr["TelemetryManager (WebSocket Telemetry & RTT)"]
        ChatMgr["ChatManager (Socket.IO v4 Comms)"]
        xAPIMgr["xAPIManager (ADL LRS Statements)"]
    end

    Layer1 --> Layer2
    Layer2 --> Layer3
    Layer3 --> Layer4
    Layer4 --> Layer5
    Layer5 --> Layer6
```

---

## 2. Design Patterns Catalog

The codebase systematically implements 5 enterprise software design patterns:

### 2.1 Singleton Pattern (Network Subsystems)

* **Purpose:** Ensures a single point of truth and global accessibility for core network handlers while respecting Unity's component lifecycle.
* **Implementation:** Strongly-typed property `public static T Instance { get; private set; }` with `Awake()` duplicate suppression and `OnDestroy()` cleanup.
* **Classes:**
  - `AuthManager.Instance` (Global session credentials, persistent via `DontDestroyOnLoad`)
  - `SessionManager.Instance` (Per-mission backend training session coordinator)
  - `VideoStreamManager.Instance` (WebRTC WHIP video capture and transmission)
  - `TelemetryManager.Instance` (High-rate WebSocket flight telemetry dispatcher)
  - `ChatManager.Instance` (Socket.IO v4 wrist chat communications)

```csharp
// Safe Unity Singleton Pattern with Service Locator Registration
public class SessionManager : MonoBehaviour, ISessionService
{
    public static SessionManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) Destroy(gameObject);
    }

    private void OnEnable()  => ServiceLocator.Register<ISessionService>(this);
    private void OnDisable() => ServiceLocator.Unregister<ISessionService>();
    private void OnDestroy() { if (Instance == this) Instance = null; }
}
```

---

### 2.2 Service Locator Pattern (Decoupled Dependency Injection)

* **Script:** `Assets/Scripts/Core/Services/ServiceLocator.cs`
* **Purpose:** Decouples game components from direct class dependencies. Eliminates expensive, stutter-inducing `GameObject.Find()` or `FindFirstObjectByType()` calls in runtime loops.
* **Registered Interfaces:**
  - `IAuthService` — Access tokens, student profile, guest mode status.
  - `ISessionService` — Session lifecycle, score submission, backend completion dispatch.
  - `DroneController` — Active player drone flight state.

```mermaid
classDiagram
    class ServiceLocator {
        -Dictionary~Type, object~ _services$
        +Register~T~(T service)$
        +Unregister~T~()$
        +Get~T~() T$
        +TryGet~T~(out T service) bool$
        +Reset()$
    }
    class IAuthService {
        <<interface>>
        +CurrentUserId string
        +CurrentAccessToken string
        +IsOfflineGuest bool
    }
    class ISessionService {
        <<interface>>
        +CurrentSessionId string
        +CurrentRoomKey string
        +EndSessionAndSubmitGrade(float grade, string outcome, Action onComplete)
    }
    ServiceLocator ..> IAuthService : resolves
    ServiceLocator ..> ISessionService : resolves
```

---

### 2.3 Observer / Publish-Subscribe Pattern (Mission Event Bus)

* **Script:** `Assets/Scripts/Core/MissionEventBus.cs`
* **Purpose:** Enables high-cohesion, low-coupling communication between gameplay elements (Checkpoints, Drones, HUD, Haptics, Audio) without hardcoded references.

```mermaid
sequenceDiagram
    participant Player as Player Drone
    participant Gate as RingCheckpoint
    participant Bus as MissionEventBus
    participant Haptics as VRHapticFeedback
    participant HUD as VRFlightHUD
    participant Net as TelemetryManager

    Player->>Gate: OnTriggerEnter(Collider)
    Gate->>Bus: PublishCheckpointPassed(gateId, 100)
    par Notify Observers
        Bus->>Haptics: Success() [Haptic Pulse]
        Bus->>HUD: Play Ring Clear Animation
        Bus->>Net: Send "checkpoint_cleared" JSON
    end
```

---

### 2.4 Strategy Pattern (Flight Input Abstraction)

* **Directory:** `Assets/Scripts/Core/FlightInput/`
* **Purpose:** Decouples flight physics from hardware input devices. Enforces clean OpenXR Touch VR controller bindings while allowing future VR input extensions (such as Hand Tracking Pinch Gestures) without modifying flight dynamics.

```mermaid
classDiagram
    class IFlightInputStrategy {
        <<interface>>
        +ReadFlightInput() FlightInputData
        +IsConnected() bool
    }
    class FlightInputData {
        +float Throttle
        +float Yaw
        +float Pitch
        +float Roll
        +bool HasInput
    }
    class VRTouchFlightInputStrategy {
        -InputActionReference _leftStick
        -InputActionReference _rightStick
        +ReadFlightInput() FlightInputData
    }
    class DroneController {
        -IFlightInputStrategy _vrStrategy
        +ProcessInput()
    }
    IFlightInputStrategy <|.. VRTouchFlightInputStrategy
    DroneController o--> IFlightInputStrategy
    IFlightInputStrategy --> FlightInputData : produces
```

---

### 2.5 Template Method Pattern (Mission Lifecycle)

* **Script:** `Assets/Scripts/Core/MissionBase.cs`
* **Purpose:** Enforces an invariant lifecycle algorithm across all 5 training missions (framerate locking, start timing, universal VR B-button aborts, telemetry reporting, and grade upload) while letting concrete missions implement specific scoring and evaluation rules.

```mermaid
classDiagram
    class MissionBase {
        <<abstract>>
        +int missionId
        +bool isMissionActive
        +float MissionDuration
        +Awake()*
        +Start()*
        +Update()*
        +StartMission()
        +FinishMission(string outcome)
        +ExitMission()
        #OnMissionStarted()*
        #CalculateFinalGrade()* float
        #CalculateAbortGrade() float
        #OnMissionFinished(string outcome, float grade)
        #OnMissionAborted()
        +GetTelemetryData() Dictionary
    }
    class GameManager {
        +CalculateFinalGrade() float
        #OnMissionStarted()
    }
    class FollowMissionManager {
        +CalculateFinalGrade() float
        #OnMissionStarted()
    }
    class AutonomousFlightController {
        +CalculateFinalGrade() float
        #OnMissionStarted()
    }
    class QuizManager {
        +CalculateFinalGrade() float
        #OnMissionStarted()
    }
    class SwarmManager {
        +CalculateFinalGrade() float
        #OnMissionStarted()
    }
    MissionBase <|-- GameManager
    MissionBase <|-- FollowMissionManager
    MissionBase <|-- AutonomousFlightController
    MissionBase <|-- QuizManager
    MissionBase <|-- SwarmManager
```

---

## 3. SOLID Principles Compliance Analysis

| Principle | Architectural Implementation in DroneLabXR | Compliance Status |
| :--- | :--- | :--- |
| **S — Single Responsibility** | `DroneController` handles aerodynamics only; input is delegated to `IFlightInputStrategy` (`Assets/Scripts/Core/FlightInput/IFlightInputStrategy.cs`); boundary enforcement to `DroneBorderControl`; and audio to `DroneEngineAudio`. Network systems are segregated into 5 specialized managers. | **PASSED** |
| **O — Open / Closed** | Adding a new flight controller (e.g., physical HOTAS or hand tracking) requires implementing `IFlightInputStrategy` without editing `DroneController.cs`. Adding telemetry data uses `ITelemetryProvider` without modifying `TelemetryManager.cs`. | **PASSED** |
| **L — Liskov Substitution** | All 5 concrete mission managers (`GameManager`, `FollowMissionManager`, `AutonomousFlightController`, `QuizManager`, `SwarmManager`) seamlessly substitute `MissionBase` without breaking callers. | **PASSED** |
| **I — Interface Segregation** | Lightweight, role-specific interfaces: `ITelemetryProvider` (only telemetry), `IFlightInputStrategy` (only flight sticks), `IAuthService` (only user credentials), `ISessionService` (only session lifecycle). No "fat" interfaces. | **PASSED** |
| **D — Dependency Inversion** | High-level mission controllers depend on abstractions (`ISessionService`, `IAuthService`, `IFlightInputStrategy`) resolved via `ServiceLocator`, rather than concrete singletons or scene hierarchy searches. | **PASSED** |

---

## 4. Mobile XR Real-Time Performance & Zero-GC Engineering

Targeting standalone **Meta Quest 3 and Quest 3S** headsets requires sustaining **90 FPS (11.1ms frame budget)** on mobile Qualcomm Snapdragon XR2 Gen 2 silicon.

### 4.1 Zero-GC Hot Loop Policy
Garbage Collection (GC) pauses in VR induce vestibular mismatch, visual judder, and motion sickness. The codebase adheres to strict memory rules in `Update()` and `FixedUpdate()`:
1. **No Per-Frame Heap Allocations:** All collections (e.g. `List<InputDevice>`) are pre-allocated and cleared using `.Clear()` rather than instantiating `new List<InputDevice>()`.
2. **String Formatting Optimization:** In `VRFlightHUD.cs`, pre-allocated `StringBuilder` instances (`_speedSb`, `_altSb`, `_hdgSb`, `_thrSb`, `_modeSb`) eliminate string heap allocations during continuous HUD telemetry updates.
3. **Array Pre-allocation:** Cardinal direction lookups (`CardinalDirections = { "N", "NE", ... }`) use `static readonly` arrays.

### 4.2 Procedural Zero-Asset Synthesis
* **Procedural Aerodynamic Audio (`DroneWindAudio.cs`):** Implements `OnAudioFilterRead` to generate sweeping white noise through a direct-form resonant biquad lowpass filter. Delivers dynamic 3D wind sound with **0 MB** audio file footprint.
* **Procedural Comfort Vignette (`VRComfortVignette.cs`):** Generates its $256 \times 256$ radial alpha gradient texture dynamically in memory at launch using smoothstep mathematical falloff, eliminating external texture imports.

### 4.3 Mobile Render Pipeline & Draw-Call Optimization
* **SSAO Elimination:** Ambient occlusion passes on mobile forward renderers require secondary depth and normal pre-passes that heavily throttle fill-rate on TBDR GPUs. Removing SSAO satisfies Meta Quest OpenXR compliance guidelines and reclaims $\approx 2.5\text{ ms}$ of GPU frame budget.
* **Scene Hierarchy & Static Batching:** Environment meshes are organized under `--- [ENVIRONMENT] ---` and tagged with `StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic` using `SceneHierarchyOrganizer.cs`. This enables Unity to combine hundreds of static objects into unified draw calls while retaining strict spatial integrity (`worldPositionStays = true`).
* **Single AudioListener Architecture:** Secondary cameras (e.g. `FPVStream1-3`, `MiniMapCamera`) are stripped of `AudioListener` components. Audio capture is exclusively bound to the trainee's VR head-tracked camera, eliminating redundant spatial mix calculations and Unity console warnings.

### 4.4 Inspector Ergonomics & Component Self-Documentation
* **100% Tooltip Coverage:** All 239 serialized fields across the codebase feature comprehensive `[Tooltip("...")]` strings and `[Range]` constraints, reducing cognitive load for developers and preventing out-of-bounds parameter configurations during level design.

---

## 5. SonarQube Clean Code Quality Gate Compliance

The codebase was audited and refactored against **SonarQube C# Clean Code Rules** and **ISO/IEC 25010** software engineering standards.

```
┌─────────────────────────────────────────────────────────────┐
│                 SONARQUBE QUALITY GATE RESULTS              │
├─────────────────────────┬──────────────┬────────────────────┤
│ Category                │ Rule ID      │ Status             │
├─────────────────────────┼──────────────┼────────────────────┤
│ Reliability (Bug Risks) │ S3168        │ Remediated (Async) │
│ Reliability (Null Deref)│ S2259        │ Remediated (Cache) │
│ Maintainability (Smell) │ S125         │ Remediated (Clean) │
│ Maintainability (Hooks) │ S1186        │ Remediated (Docs)  │
│ Maintainability (Usings)│ S1128        │ Remediated (0 Dead)│
│ Cognitive Complexity    │ S3776        │ Modularized        │
│ Security Hotspots       │ S2068        │ Approved Lab Preset│
├─────────────────────────┴──────────────┴────────────────────┤
│ OVERALL RATING: A · COMPILER WARNINGS: 0 · COMPILER ERRORS: 0│
└─────────────────────────────────────────────────────────────┘
```

---

## 6. Developer Extensibility Guide

### 6.1 How to Add a New Training Mission

To add a new mission (e.g., Mission 6: Emergency Power Off & Autorotation):

1. **Create the Mission Manager:**
   Create `Assets/Scripts/Mission6/AutorotationMissionManager.cs` inheriting from `MissionBase`:
   ```csharp
   public class AutorotationMissionManager : MissionBase
   {
       protected override void Awake()
       {
           base.Awake();
           missionId = 6;
       }

       protected override void OnMissionStarted()
       {
           Debug.Log("Mission 6 Started");
       }

       protected override float CalculateFinalGrade()
       {
           // Return calculated score 0 - 100
           return 95.0f;
       }
   }
   ```
2. **Handle Objectives & Completion:**
   When the player lands successfully, call `FinishMission("completed")`. `MissionBase` handles haptics, event bus publishing, grade upload via `ISessionService`, and smooth screen fading back to the menu.

### 6.2 How to Add a New Flight Input Device

To support a new input method (e.g., Hand Tracking Pinch Gestures):

1. **Implement `IFlightInputStrategy`:**
   ```csharp
   public class HandTrackingFlightStrategy : IFlightInputStrategy
   {
       public bool IsConnected() => /* Check hand tracking status */;

       public FlightInputData ReadFlightInput()
       {
           return new FlightInputData(
               throttle: /* Index-Thumb pinch height */,
               yaw:      /* Wrist rotation */,
               pitch:    /* Hand forward tilt */,
               roll:     /* Hand lateral roll */
           );
       }
   }
   ```
2. **Assign to `DroneController`:**
   Plug the strategy into `DroneController` during initialization. The flight physics engine automatically processes the inputs without changing a single line of flight code.
