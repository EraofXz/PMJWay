<p align="center">
  <img src="docs/pmjway-cover.jpg" alt="PMJWay Cover Banner" width="100%" />
</p>

# PMJWay: Campus Interactive Navigation & Directory System

An Android Augmented Reality (AR) indoor/outdoor campus navigation and directory application built with **Unity 6**, **AR Foundation / Google ARCore**, **Unity NavMesh (A\*)**, and **Firebase Realtime Database** for **Politeknik Mersing (PMJ)**.

> **Course:** Integrated Project (`DFT50194`) — Jabatan Teknologi Maklumat dan Komunikasi (JTMK), Politeknik Mersing, Johor  
> **Supervisor:** Madam Azrina binti Mohmad Sabiri

---

## Live Campus Screenshots
| AR Corridor Navigation | In-App Admin Portal | Arrival & 5-Star Rating |
| :---: | :---: | :---: |
| <img src="docs/screenshots/ar-corridor.jpg" width="240" alt="AR Corridor Navigation" /> | <img src="docs/screenshots/admin-portal.jpg" width="240" alt="Admin Portal" /> | <img src="docs/screenshots/arrival-rating.jpg" width="240" alt="Arrival Rating" /> |

---

## Team Members
| Name | Registration Number | Main Responsibility |
| :--- | :--- | :--- |
| Khairul Ashidiq Fikri bin Irwan | `25DIT24F2009` | UI/UX Design & Wireframes |
| Muhammad Fawwaz Taqiyuddin bin Zaharin | `25DIT24F2018` | App Development & Navigation Logic |
| Nur Arif Aiman bin Nor Hazam | `25DIT24F2043` | Database, Location Data Collection & Testing |

---

## Key Features
- **1:1 Campus Map & NavMesh A\* Pathfinding:** Politeknik Mersing satellite layout calibrated 1:1 (`1 Unity unit = 1 meter`) with Zone E (*Dewan Mutiara* & *Makmal JTMK*) corridor blockouts and `NavMesh.SamplePosition` floor projection (`SimplePathPreview.cs`).
- **ARCore 3D Directional Arrows & Stability:** Live Android AR camera feed with world-anchored 3D cyan chevron arrows (`PathArrowSpawner.cs`), real-time tracking monitor (`ARTrackingMonitor.cs`), and in-place `Reset AR` height/route calibration.
- **Waze-Style Navigation HUD & Voice Guidance (TTS):** Two-panel Main Menu & Navigation flow with turn-by-turn banners, live remaining distance, walking ETA (`~X min`), and native Android Text-to-Speech (`VoiceGuidanceManager.cs`) in Bahasa Melayu and English.
- **Settings & Bilingual Support:** Persistent `PlayerPrefs` toggles for Voice Guidance (`ON/OFF`), Language (`Bahasa Melayu / English`), AR tips, and version display (`SettingsManager.cs`).
- **Firebase Multi-Location Directory & In-App Admin Portal:** Live loading and search/category filtering (`FirebaseLocationLoader.cs`), plus Firebase Auth sign-in for adding, editing, toggling `Dibuka/Ditutup` status, and capturing AR coordinates (`FirebaseAdminService.cs`, `AdminPortalController.cs`).
- **Arrival & UAT Feedback Screen:** 5-star route accuracy rating screen (`ArrivalFeedbackController.cs`) that logs student UAT ratings directly to Firebase (`/feedback`).

---

## Tech Stack
- **Engine:** Unity 6 (`6000.6.12f1`, Universal Render Pipeline / URP)
- **Language:** C#
- **AR & Pathfinding:** AR Foundation, Google ARCore XR Plugin, Unity AI Navigation (`NavMesh`)
- **Backend:** Firebase Realtime Database & Firebase Authentication (REST API)
- **Target Platform:** Android 8.0 Oreo (API Level 26+) with ARCore support

---

## Project Structure (`Assets/_Project/`)
```text
Assets/_Project/
├── Materials/          # Cyan path/arrow material (URP Particles/Unlit) & map material
├── Models/             # 3D campus blockouts
├── Prefabs/            # Arrow3D_Chevron prefab
├── Scenes/
│   ├── PMJ_CampusMap.unity      # PC testing scene (WASD walking camera)
│   └── PMJ_ARNavigation.unity   # Android ARCore navigation scene
├── Scripts/
│   ├── Database/       # LocationData.cs, FirebaseLocationLoader.cs, FirebaseAdminService.cs
│   ├── Navigation/     # StartPointAnchor.cs, SimplePathPreview.cs, PathArrowSpawner.cs, SimpleWalkerCamera.cs, ARTrackingMonitor.cs, VoiceGuidanceManager.cs
│   └── UI/             # NavigationUIController.cs, SettingsManager.cs, AdminPortalController.cs, ArrivalFeedbackController.cs
├── Textures/           # 1:1 satellite reference map
└── UI/                 # App icon & UI assets
```

---

## Getting Started (Development)
1. Clone this repository and open `PMJWay/` in **Unity 6 (`6000.6.12f1` or newer)** with **Android Build Support** installed.
2. Open `Assets/_Project/Scenes/PMJ_CampusMap.unity` to test navigation on PC (`WASD` + hold Right-Click to look).
3. Open `Assets/_Project/Scenes/PMJ_ARNavigation.unity` and build via **File → Build Profiles → Android** to test ARCore on a physical Android 8.0+ device.

## Releases
Download pre-built Android APKs from the **[Releases](../../releases)** tab.
