<p align="center">
  <img src="docs/pmjway-logo.jpg" alt="PMJWay Logo" width="160" />
</p>

# PMJWay: Campus Interactive Navigation & Directory System

An Android Augmented Reality (AR) indoor/outdoor campus navigation and directory application built with **Unity 6**, **AR Foundation / Google ARCore**, **Unity NavMesh (A\*)**, and **Firebase Realtime Database** for **Politeknik Mersing (PMJ)**.

> **Course:** Integrated Project (`DFT50194`) — Jabatan Teknologi Maklumat dan Komunikasi (JTMK), Politeknik Mersing, Johor  
> **Supervisor:** Madam Azrina binti Mohmad Sabiri

---

## Team Members
| Name | Registration Number | Main Responsibility |
| :--- | :--- | :--- |
| Khairul Ashidiq Fikri bin Irwan | `25DIT24F2009` | UI/UX Design & Wireframes |
| Muhammad Fawwaz Taqiyuddin bin Zaharin | `25DIT24F2018` | App Development & Navigation Logic |
| Nur Arif Aiman bin Nor Hazam | `25DIT24F2043` | Database, Location Data Collection & Testing |

---

## Current Features (`v0.1.0`)
- **1:1 Campus Map & NavMesh A\* Pathfinding:** Politeknik Mersing satellite layout scaled 1:1 (`1 Unity unit = 1 meter`) with baked `NavMeshSurface` routing (`SimplePathPreview.cs`).
- **ARCore 3D Directional Arrows:** Live Android AR camera feed with world-anchored 3D cyan chevron arrows (`PathArrowSpawner.cs`) placed along the calculated route.
- **Manual Start-Point Synchronization:** Selectable starting landmarks (`StartPointAnchor.cs`) that align the AR coordinate system (`XR Origin`) without relying on indoor GPS or physical QR beacons.
- **Live Distance & Turn-by-Turn Guidance:** Real-time remaining distance (`Baki: XX.X m`), turn instructions, and arrival detection (`NavigationUIController.cs`).
- **Firebase Realtime Database Integration:** Live fetching of campus location metadata (`LocationData.cs`, `FirebaseLocationLoader.cs`) including block, floor, status (`Dibuka`/`Ditutup`), and description.

---

## Tech Stack
- **Engine:** Unity 6 (`6000.6.12f1`, Universal Render Pipeline / URP)
- **Language:** C#
- **AR & Pathfinding:** AR Foundation, Google ARCore XR Plugin, Unity AI Navigation (`NavMesh`)
- **Backend:** Firebase Realtime Database (REST API)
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
│   ├── Database/       # LocationData.cs, FirebaseLocationLoader.cs
│   ├── Navigation/     # StartPointAnchor.cs, SimplePathPreview.cs, PathArrowSpawner.cs, SimpleWalkerCamera.cs
│   └── UI/             # NavigationUIController.cs
├── Textures/           # 1:1 satellite reference map
└── UI/                 # UI assets
```

---

## Getting Started (Development)
1. Clone this repository and open `PMJWay/` in **Unity 6 (`6000.6.12f1` or newer)** with **Android Build Support** installed.
2. Open `Assets/_Project/Scenes/PMJ_CampusMap.unity` to test navigation on PC (`WASD` + hold Right-Click to look).
3. Open `Assets/_Project/Scenes/PMJ_ARNavigation.unity` and build via **File → Build Profiles → Android** to test ARCore on a physical Android 8.0+ device.

## Releases
Download pre-built Android APKs from the **[Releases](../../releases)** tab.
