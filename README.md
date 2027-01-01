[![Stand With Ukraine](https://raw.githubusercontent.com/vshymanskyy/StandWithUkraine/main/banner-direct-single.svg)](https://stand-with-ukraine.pp.ua)
<img alt="GitHub commit activity" src="https://img.shields.io/github/commit-activity/m/Turskyi/PlayTime">

# Play Time

A web 2D game allows playing with a character by using left and right keyboard
keys for navigating left and right and space for jumping.

## PROJECT SPECIFICATION

• Programming language:
[C#](https://learn.microsoft.com/en-us/dotnet/csharp/tour-of-csharp/);

• Interface: [Unity](https://unity.com/unity-hub);

• SDK: [Unity](https://unity.com/developer-tools);

• Web content hosting:
[Firebase Hosting](https://firebase.google.com/docs/hosting);

• Domain: [web.app](https://web.app);

• CI/CD: [GitHub Actions](https://docs.github.com/en/actions) is used to deploy
the updated game to [play-time-2d.web.app](https://play-time-2d.web.app) after
every push to the main branch.

• **Code Readability:** code is easily readable such that a fellow programmer
can understand the purpose of the app, all variables, methods, and resource IDs
are descriptively named such that another developer reading the code can easily
understand their function, with no unnecessary blank lines, no unused variables
or methods, no commented-out code.

• Screenshots:

<!--suppress CheckImageSize -->
<img src="screenshots/start_scene.png" width="600"  alt="screenshot with start scene">
<img src="screenshots/level_one.png" width="600"  alt="screenshot with level one">

---

## The World of Play Time: Dim's Adventure

Set in a parallel homage universe inspired by animated fantasy cartoons like
*Adventure Time* (specifically the parallel universe concept of *Fionna and
Cake*):

* **Main Hero:** **Dim** (a brave pixel hero, short for Dmytro).
* **The Multiverse Setting:** A whimsical realm of floating sky islands, ancient
  sun temples, crystal caverns, and enchanted mountain forests infused with
  **Ukrainian and Canadian cultural semantics and folklore**:
    * **Ukrainian Semantics:** Pysanka (Easter egg) Sun Compasses, Trypillian
      solar temple pillars, Carpathian Pine Peaks, Dnipro River Glaciers,
      Bandura chimes, Sunflower Glades, Tryzub Hero Flags.
    * **Canadian Semantics:** Maple-Aurora skies, Rocky Mountain Ledges, Prairie
      Horizon Caverns, Great Shield Granite Towers, Inuksuk landmarks,
      Beaver-Dam floating log platforms.
    * **Whimsical Adventure Vibe:** Playful enemy stomping, floating retro text
      popups (*"MATHEMATICAL!"*, *"ALGEBRAIC!"*, *"РОМБІЧНО!"*), secret waving
      snails, bacon pancakes, and crystal gems.

### Full 8-Level Campaign Overview

```text
[ Start Screen ]
       │
   Level 1  ──> Grasslands (Green grassland theme, original saws & spikes)
       │
   Level 2  ──> Pink Cake Land (Pink cake theme, moving platforms)
       │
   Level 3  ──> Maple-Aurora Cavern (Canadian Aurora Cavern, Crystal Lift, Pysanka Compass)
       │
   Level 4  ──> Carpathian Pine Ledges (Carpathian mountain forest, flying eagles, log lifts)
       │
   Level 5  ──> Trypillian Sun Temple (Trypillian Altar, Crumbling Clay, Sun-Blades)
       │
   Level 6  ──> Dnipro Glacial Abysses (Slippery Ice Physics, Falling Icicles, Ice Floes)
       │
   Level 7  ──> Prairie Shield Citadel (Granite Towers, Wall-Bounce Surfaces, Double Saws)
       │
   Level 8  ──> Cosmic Aurora Citadel (GRAND FINALE: Celestial Castle, Aurora Bounce Pads,
       │        Starlight Phase Platforms, Comet Pendulums, Aurora Sentinel Boss, Final Crown)
       │
 [ End Screen ]
```

## How to Run & Test Locally

### Option 1: Play Instantly in Unity Editor (Recommended)

1. Open [Unity Hub](https://unity.com/unity-hub).
2. Click **Add** (or **Open Project from disk**) and select the project root
   folder.
3. Open the project in Unity.
4. In the **Project** window, navigate to `Assets/Scenes/` and double-click
   `Start Screen.unity` (or `Level 1.unity`).
5. Press the **Play** button (`▶`) in the Unity Editor toolbar to test all game
   features and code changes instantly.

### Option 2: Build & Preview WebGL in Browser

> **Note:** A WebGL static server (like Python's `http.server`) only serves
> already compiled WebGL files. You must generate a new WebGL build in Unity
> whenever you modify C# scripts or scenes before serving the `build/` folder.

#### Step 1: Generate a New WebGL Build in Unity

1. Open the project in **Unity Editor**.
2. Go to **File > Build Settings...**
3. Ensure all campaign scenes (including `Start Screen`, all `Level` scenes, and
   `End Screen`) are listed in **Scenes In Build**.
4. Select **WebGL** as the Platform.
5. Click **Build** and choose the `build/` directory in the project root.

#### Step 2: Serve the `build/` Folder Locally

Once Unity finishes building:

* **Using Python:**
  ```bash
  cd build
  python3 -m http.server 8000
  ```
  Then open **`http://localhost:8000`** in your browser.

* **Using Node.js (`npx serve`):**
  ```bash
  npx serve build
  ```

* **Using Firebase Hosting Local Emulator:**
  ```bash
  firebase serve
  ```

---

## How to Deploy & Release to Web (Firebase Hosting)

To update and release the live web version hosted on **[play-time-2d.web.app](https://play-time-2d.web.app)**:

1. **Build WebGL in Unity:**
   * Open the project in **Unity Editor**.
   * Go to **File > Build Settings...**
   * Select **WebGL** under Platform.
   * Click **Build** and choose the `build/` directory in the project root.

2. **Commit & Push Updated WebGL Build:**
   ```bash
   git add build/
   git commit -m "Update WebGL build for Firebase Hosting"
   git push origin master
   ```

3. **Automated CI/CD Deployment:**
   * GitHub Actions ([`.github/workflows/github_web_ci.yml`](file:///.github/workflows/github_web_ci.yml)) automatically deploys the compiled WebGL files in `build/` directly to **[play-time-2d.web.app](https://play-time-2d.web.app)** after every push to `master`!

---

## How to Release on macOS App Store (App Store Connect)

### Step 0: Register App ID on Apple Developer Portal

1. Go to [developer.apple.com/account](https://developer.apple.com/account) →
   **Certificates, Identifiers & Profiles** → **Identifiers**.
2. Click **`+`** -> Select **App IDs** -> **App**.
3. Set **Description:** `Play Time` | **Bundle ID (Explicit):**
   `com.turskyi.playtime`.
4. Click **Register**.

### Step 1: Create App Entry on App Store Connect

1. Go to [appstoreconnect.apple.com](https://appstoreconnect.apple.com) → **My
   Apps** → Click **`+` (New App)**.
2. Select **Platform:** `macOS` | **Name:** `Play Time: Dim's Adventure` *(or
   `Play Time 2D`)*.
3. **Bundle ID:** Select `com.turskyi.playtime` | **SKU:**
   `com.turskyi.playtime`.
4. Click **Create**.

### Step 2: Export Xcode Project from Unity

1. In Unity Editor, go to **File > Build Settings...**
2. Ensure all campaign scenes (including `Start Screen`, all `Level` scenes, and
   `End Screen`) are checked under **Scenes In Build**.
3. Platform: Select **Windows, Mac, Linux** → Target Platform: **macOS**.
4. Check **Create Xcode Project**.
5. **Version & Build Number Check (For Updates & Fixes):**
    * Go to **Player Settings... > Player**:
    * Set **Version:** e.g., `1.2.2` *(Marketing Version)*.
    * Under **Other Settings > Build Number:** Increment build number *(App
      Store
      Connect requires a higher Build Number for every new upload)*.
6. Click **Build** and select an output directory (e.g. `macOS_Xcode_Build`).

### Step 3: Configure Xcode & Perform Mandatory Smoke Test

1. Open the exported `.xcodeproj` file in **Xcode**.
2. **Privacy Manifest Check (`ITMS-91061` prevention):** Ensure `PrivacyInfo.xcprivacy` is present in your Xcode project navigator and added to the app target's **Copy Bundle Resources** build phase (declaring file timestamp, system boot time, disk space, and user defaults required reason APIs for `UnityPlayer.dylib`).
3. In **Signing & Capabilities**:
    * Check **Automatically manage signing** and select your **Apple Developer
      Team**.
    * Click **`+ Capability`** -> Add **App Sandbox** *(required by Apple)*.
4. In **Build Settings** → Set **macOS Deployment Target** to **`14.0`** (or
   `12.0`+).
5. **MANDATORY SMOKE TEST:**
    * In the top destination bar, select **My Mac** as the run destination.
    * Click **Run (`▶`)** in Xcode to launch the app locally.
    * Click **Start Game**, navigate Dim across the map, jump on platforms, and
      verify no crashes/freezes occur.
    * Press **Stop (`■`)** in Xcode once verified.

### Step 4: Archive & Upload to App Store Connect

1. In Xcode's top menu bar, select **Product > Archive**.
2. In the **Organizer** window, select the archive > Click **Distribute App**.
3. Select **App Store Connect** > Click **Upload**.
4. Xcode will sign, validate, and upload your build directly to App Store
   Connect.

### Step 5: Submit for Review

1. Go to [appstoreconnect.apple.com](https://appstoreconnect.apple.com) > Select
   your app.
2. Scroll to the **Build** section > Click **`+`** and attach the uploaded
   build.
3. Add screenshots (1280x800 or 2880x1800 PNG), description, support URL, and
   privacy policy URL.
4. Click **Submit for Review**!
