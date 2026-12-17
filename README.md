<p align="center">
  <img src="docs/pmjway-cover.jpg" alt="PMJWay Cover Banner" width="100%" />
</p>

# PMJWay: Campus Interactive Navigation & Directory System

An Android Augmented Reality (AR) indoor/outdoor campus navigation and directory application built with **Unity 6**, **AR Foundation / Google ARCore**, **Unity NavMesh (A\*)**, and **Firebase Realtime Database** for **Politeknik Mersing (PMJ)**.

> **Course:** Integrated Project (`DFT50194`) — Jabatan Teknologi Maklumat dan Komunikasi (JTMK), Politeknik Mersing, Johor  
> **Supervisor:** Madam Azrina binti Mohmad Sabiri

---

## Material 3 UI/UX System (10 Screens)
<p align="center">
  <img src="docs/screenshots/ui-flow-main.png" alt="PMJWay Main 6-Screen Flow" width="100%" />
</p>
<p align="center">
  <img src="docs/screenshots/ui-flow-extended.png" alt="PMJWay Extended Timetable, Admin Portal & Light Theme" width="100%" />
</p>

---

## Live App & Campus Screenshots
| Dark Mode (BM) | Light Mode (EN) | AR Corridor Navigation |
| :---: | :---: | :---: |
| <img src="docs/screenshots/home-dark.jpg" width="230" alt="PMJWay Dark Mode" /> | <img src="docs/screenshots/home-light.jpg" width="230" alt="PMJWay Light Mode" /> | <img src="docs/screenshots/ar-corridor.jpg" width="230" alt="AR Corridor Navigation" /> |

---

## Team Members
| Name | Registration Number | Main Responsibility |
| :--- | :--- | :--- |
| Khairul Ashidiq Fikri bin Irwan | `25DIT24F2009` | UI/UX Design & Wireframes |
| Muhammad Fawwaz Taqiyuddin bin Zaharin | `25DIT24F2018` | App Development & Navigation Logic |
| Nur Arif Aiman bin Nor Hazam | `25DIT24F2043` | Database, Location Data Collection & Testing |

---

## Key Features
- **Material 3 Dark & Light UI + Micro-Animations:** Built on an `8dp` grid system with `ThemeManager.cs` (Dark Navy `#0B192C` / Light `#F1F5F9`), `UiPanelAnimator.cs` fade/scale transitions, and `UiButtonBounce.cs` tactile feedback.
- **TAC Onboarding & Android Permissions:** Pre-menu consent screen (`TacConsentController.cs`) built around Shneiderman's 8 Golden Rules with automatic Android runtime Camera & Location (`FineLocation` + `CoarseLocation`) permission callbacks.
- **1:1 Campus Map, Building Obstacles & NavMesh A\*:** Politeknik Mersing satellite layout calibrated 1:1 (`1 Unity unit = 1 meter`) with invisible `Not Walkable` building blockouts (`CampusObstacleBaker.cs`), **30+ calibrated Ground-Floor destinations**, and `NavMesh.SamplePosition` floor projection (`SimplePathPreview.cs`).
- **ARCore 3D Runway Arrows & Destination Beacon:** World-anchored 3D cyan chevron arrows with sequential **Runway Wave Pulse** animation and a floating **Amber/Cyan Destination Beacon** (`PathArrowSpawner.cs`), paired with `ARTrackingMonitor.cs` and in-place `Reset AR`.
- **Smart Search, Abbreviations & Voice Search:** Pill Search Bar with floating live suggestions, campus abbreviation matching (`BK4`, `DK1`, `DM`, `MK`, `PP`, `SR`, `KF`, `HEP`), and native Android `SpeechRecognizer` (`ms-MY` / `en-US`) in `VoiceSearchController.cs`.
- **Outdoor GPS Alignment & Block Explorer Carousel:** One-tap `GPS` position sync (`GpsOutdoorAnchor.cs`) for outdoor campus areas and a swipeable `Terokai Blok PMJ` carousel (`BlockCarouselController.cs`).
- **Today's Timetable (`Jadual Hari Ini`) & Navbar:** UUM Student 2.0-inspired offline class schedule (`TimetableController.cs`) with one-tap `Go ->` AR navigation, paired with a floating 3-tab bottom bar (`Home | Timetable | Profile` in `BottomNavBarController.cs`).
- **Bilingual Support & Voice Guidance (TTS):** Persistent `PlayerPrefs` toggles for Voice Guidance (`ON/OFF`), Language (`Bahasa Melayu / English`), App Theme, and native Android TTS (`VoiceGuidanceManager.cs`, `SettingsManager.cs`).
- **Firebase Directory, Admin Portal & UAT Rating:** 100+ campus locations (`FirebaseLocationLoader.cs`), Firebase Auth staff Admin Portal for CRUD & live AR coordinate capture (`FirebaseAdminService.cs`, `AdminPortalController.cs`), and 5-star UAT feedback logging to `/feedback` (`ArrivalFeedbackController.cs`).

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
│   ├── Navigation/     # StartPointAnchor.cs, SimplePathPreview.cs, PathArrowSpawner.cs,
│   │                   # SimpleWalkerCamera.cs, ARTrackingMonitor.cs, VoiceGuidanceManager.cs, GpsOutdoorAnchor.cs
│   ├── UI/             # NavigationUIController.cs, TacConsentController.cs, VoiceSearchController.cs,
│   │                   # BlockCarouselController.cs, TimetableController.cs, BottomNavBarController.cs,
│   │                   # ProfilePanelController.cs, SettingsManager.cs, ThemeManager.cs,
│   │                   # AdminPortalController.cs, ArrivalFeedbackController.cs, UiPanelAnimator.cs, UiButtonBounce.cs
│   └── Editor/         # Material 3 UI builders, RoundedUiSpriteUtility.cs, CampusObstacleBaker.cs
├── Textures/           # 1:1 satellite reference map
└── UI/                 # App icon & 9-sliced UI sprites/icons
```

---

## Getting Started (Development)
1. Clone this repository and open `PMJWay/` in **Unity 6 (`6000.6.12f1` or newer)** with **Android Build Support** installed.
2. Open `Assets/_Project/Scenes/PMJ_CampusMap.unity` to test navigation on PC (`WASD` + hold Right-Click to look).
3. Open `Assets/_Project/Scenes/PMJ_ARNavigation.unity` and build via **File → Build Profiles → Android** to test ARCore on a physical Android 8.0+ device.

## Releases
Download pre-built Android APKs from the **[Releases](../../releases)** tab.
