# DLXR serious Game: Developer Integration Guide

This guide describes how the XR serious game client (Unity / WebXR / HMDs) communicates with the DroneLabXR (DLXR) backend services, database buffer, Learning Locker LRS, and the MediaMTX video server.

---

## Architecture Flow

![DLXR Integration Flow Diagram](developer_flow_diagram.png)

---

## 1. Create Gameplay Session

Before starting any mission, the game must register a session. This generates the unique identifier used to link telemetry, video, and grade passback.

* **Endpoint**: `POST http://<DOMAIN_IP>:8000/api/sessions`
* **Content-Type**: `application/json`
* **Request Body**:
```json
{
  "learner_id": "student@example.com",
  "mission_id": 1,
  "user_id": null
}
```
* **Response (201 Created)**:
```json
{
  "id": "e9bf55b2-375d-4b0d-adcb-674ccc7075c5",
  "learner_id": "student@example.com",
  "mission_id": 1,
  "started_at": "2026-07-07T11:47:48.123456Z",
  "ended_at": null,
  "completed": false,
  "score": null
}
```
> [!IMPORTANT]
> Save the returned `id` (UUID). This is your `session_id` for all downstream operations.

---

## 2. Stream Real-Time Telemetry (WebSocket)

To plot live charts on the educator KPI dashboard, establish a persistent connection to stream position, rotation, battery level, frame rate, and network slicing analytics.

* **WebSocket URL**: `ws://<DOMAIN_IP>:8000/ws/telemetry?session_id=<session_id>`
* **Frame Interval**: Send 1 frame every 1–2 seconds.
* **Payload Format**:
```json
{
  "session_id": "e9bf55b2-375d-4b0d-adcb-674ccc7075c5",
  "pos_x": 12.34,
  "pos_y": 1.50,
  "pos_z": -4.20,
  "rot_x": 0.00,
  "rot_y": 0.7071,
  "rot_z": 0.00,
  "rot_w": 0.7071,
  "frame_rate": 90.0,
  "battery_level": 98.0,
  "event_type": "status",
  "event_data": {
    "rtt": 14.5,
    "jitter": 2.1,
    "mtp": 22.4
  }
}
```

### KPI Fields description:
To satisfy the Beyond-5G slice KPI dashboard metrics, you must include the following keys in the `event_data` object:
* `rtt`: The measured network round-trip time in milliseconds (KPI1).
* `jitter`: The network packet jitter variation in milliseconds (KPI2).
* `mtp`: The locally calculated OpenXR Motion-to-Photon rendering delay in milliseconds (KPI3).

---

## 3. Post xAPI Learning Statements

Submit standard xAPI statements at learning milestones (e.g., initialization, checkpoints reached, drone collision, swarm configured).

* **Endpoint**: `POST http://<DOMAIN_IP>:8000/xapi/statements`
* **Content-Type**: `application/json`
* **Request Body**:
```json
{
  "session_id": "e9bf55b2-375d-4b0d-adcb-674ccc7075c5",
  "statement": {
    "actor": {
      "mbox": "mailto:student@example.com",
      "name": "John Student"
    },
    "verb": {
      "id": "http://adlnet.gov/expapi/verbs/initialized",
      "display": {
        "en-US": "initialized"
      }
    },
    "object": {
      "id": "http://example.com/activities/drone-serious-game",
      "definition": {
        "name": {
          "en-US": "Drone Serious Game Checklist"
        }
      }
    }
  }
}
```
* **Behavior**: The backend buffers the statement locally in PostgreSQL and automatically forwards it to the Learning Locker LRS.

---

## 4. Publish Headset Viewport Video

To enable the supervisor to see the learner's perspective inside the chat app dashboard, stream the headset's eye viewport or simulator screen to MediaMTX.

* **Stream Name Constraint**: The stream path name must be `session_<session_id>`.
* **Ingest Protocol Options**:
  * **WHIP (Recommended for WebRTC ultra low latency)**:
    * **Ingest Endpoint**: `http://<DOMAIN_IP>:8554/session_<session_id>`
  * **RTMP**:
    * **Ingest Endpoint**: `rtmp://<DOMAIN_IP>:1935/session_<session_id>`
    
* **Dashboard View**: The Flask chat dashboard will dynamically resolve and display the video stream based on the active student session's ID.

---

## 5. End Gameplay Session (Grade Passback)

When the student completes the mission or exits, update the session status. This triggers the automatic grade transfer back to Moodle.

* **Endpoint**: `PATCH http://<DOMAIN_IP>:8000/api/sessions/{session_id}`
* **Content-Type**: `application/json`
* **Request Body**:
```json
{
  "completed": true,
  "score": 92.5
}
```
* **Behavior**: 
  1. Computes **Time-to-Competence (KPI5)** for Mission 1 by calculating `ended_at - started_at`.
  2. If the session was started from an LTI link inside Moodle, the backend automatically performs an LTI AGS (Assignment & Grade Services) passback to record the `score` in the Moodle gradebook.
