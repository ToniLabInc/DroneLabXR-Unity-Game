# DroneLabXR

[![Unity](https://img.shields.io/badge/Unity-6.3%20LTS%20(6000.3.25f1)-black?style=for-the-badge&logo=unity)](https://unity.com/)
[![Target](https://img.shields.io/badge/Platform-Meta%20Quest%203S%20%2F%20VR-0081FB?style=for-the-badge&logo=meta)](https://www.meta.com/quest/)
[![XR](https://img.shields.io/badge/XR-OpenXR%20%2F%20XRI%203.0-purple?style=for-the-badge)](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@latest)
[![Streaming](https://img.shields.io/badge/Video-WebRTC%20WHIP-red?style=for-the-badge)](https://github.com/bluenviron/mediamtx)
[![Analytics](https://img.shields.io/badge/Analytics-xAPI%20%26%20Telemetry-green?style=for-the-badge)](https://standards.ieee.org/ieee/9274.1.1/7311/)
[![License](https://img.shields.io/badge/License-Apache%202.0-yellow.svg?style=for-the-badge)](LICENSE)

> **An immersive Virtual Reality serious game for drone pilot training and swarm management on Meta Quest 3S.**

DroneLabXR delivers a hands-on, progressive flight curriculum combined with real-time instructor observation, telemetry streaming, dynamic grading, and xAPI learning analytics.

---

## Features

- **5 Progressive Missions** — From manual stick controls to multi-drone autonomous swarm operations.
- **Physics-Based Flight Simulation** — Rigidbody drone physics with throttle, pitch, roll, yaw, and boundary enforcement.
- **Real-Time Video Streaming** — Low-latency WebRTC (WHIP) video feed sent directly from the drone camera to the Instructor Dashboard via MediaMTX.
- **Telemetry & Learning Analytics** — Live flight metrics (position, battery, frame rate, RTT, jitter) via WebSockets and standardized xAPI statements.
- **Wrist-Mounted VR Chat** — In-headset real-time communication between trainee and instructor powered by Socket.IO.
- **Automated Performance Grading** — Objective evaluation algorithms factoring completion time, collision penalties, and reaction speeds.

---

## Training Missions

| # | Mission | Description | Core Mechanic |
| :---: | --- | --- | --- |
| **1** | **Basic Flight Training** | Learn manual takeoff, ring navigation, and precision hovering. | Throttle, pitch, roll, yaw control & hover zones |
| **2** | **Surveillance & Target Follow** | Track a moving target drone while keeping an optimal follow distance. | Autonomous AI tracking & target distance maintenance |
| **3** | **Autonomous Flight Planning** | Plot waypoints on an interactive minimap and command autonomous routing. | Minimap coordinate transformation & route planning |
| **4** | **Theory & Regulations Quiz** | Interactive multiple-choice exam testing drone airspace laws and mechanics. | VR quiz board, countdown timer & speed bonus |
| **5** | **Swarm Operations & Emergency** | Supervise a multi-drone swarm and trigger Return-To-Launch (RTL) during failure. | State-machine drone coordination & emergency response |

---

## System Architecture

``` plaintext
 ┌────────────────────────────────────────────────────────┐
 │                   Meta Quest 3S (Unity)                │
 │  ┌─────────────────┐ ┌───────────────┐ ┌────────────┐  │
 │  │ DroneController │ │ Mission Logic │ │ VR UI/Chat │  │
 │  └────────┬────────┘ └───────┬───────┘ └──────┬─────┘  │
 └───────────┼──────────────────┼────────────────┼────────┘
             │ WebRTC (WHIP)    │ Telemetry/xAPI │ Socket.IO
             ▼                  ▼                ▼
 ┌──────────────────────┐   ┌─────────────────────────────┐
 │       MediaMTX       │   │       Backend Server        │
 │  (Live Video Server) │   │  (REST API / WS / xAPI LRS) │
 └───────────┬──────────┘   └──────────────┬──────────────┘
             │                             │
             └──────────────┬──────────────┘
                            ▼
               ┌────────────────────────┐
               │  Instructor Dashboard  │
               │  (Live Stream & Comms) │
               └────────────────────────┘
```

---

## Technology Stack

| Layer | Technology | Details |
| --- | --- | --- |
| **Engine** | Unity 6.3 LTS (`6000.3.25f1`) | URP, Android Build Target |
| **XR Framework** | XR Interaction Toolkit 3.0 / OpenXR | Meta Quest 3S |
| **Video Streaming** | Unity WebRTC (`3.0.0`) + MediaMTX | WHIP Ingest (720p / 2 Mbps) |
| **Networking & Chat** | SocketIOClient / ClientWebSocket | Asynchronous threaded messaging |
| **Learning Analytics** | xAPI (Experience API) / IEEE 9274.1.1 | Standardized learning statements |

---

## Quick Start

### 1. Prerequisites

- **Unity 6.3 LTS** (`6000.3.25f1`) with **Android Build Support** (OpenJDK + Android SDK/NDK).
- **Meta Quest 3S** with Developer Mode enabled.
- Backend services running (Backend REST API, Socket.IO Chat server, and MediaMTX).

### 2. Network Configuration

Open `Assets/Scripts/Network/Login/NetworkConfig.cs` and configure your host IPs:

```csharp
public static class NetworkConfig
{
    // API, Chat, Telemetry, and xAPI Backend
    public static string HOST = "100.117.150.82"; 

    // MediaMTX Video Streaming Server
    public static string MEDIAMTX_HOST = "100.65.201.0";
}
```

### 3. Build & Deploy to Meta Quest

1. Open the project in Unity.
2. Go to **File > Build Profiles** (or **Build Settings**).
3. Ensure the platform is set to **Android** and Texture Compression is **ASTC**.
4. Connect your Meta Quest via USB (or wireless ADB) and click **Build and Run**.

---

## Documentation

For full architectural diagrams, per-mission grading formulas, network payload schemas, and xAPI statement specifications, refer to [DOCUMENTATION.md](DOCUMENTATION.md).

---

## License

Distributed under the Apache License 2.0. See [`LICENSE`](LICENSE.txt) for full details.

*Note: Third-party 3D environment assets and packages remain the property of their respective creators under their original store/package licenses.*
