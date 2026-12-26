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

## How to Run Locally

### Option 1: Run in the Unity Editor

1. Open [Unity Hub](https://unity.com/unity-hub).
2. Click **Add** (or **Open Project from disk**) and select the project root
   folder.
3. Open the project with the required Unity version.
4. Navigate to `Assets/Scenes/` and open the game scene.
5. Press the **Play** button in the Unity Editor toolbar.

### Option 2: Run the WebGL Build Locally (Browser Mode)

You can start a local static web server to test and play the WebGL build located
in the `build/` folder:

* **Using Python:**
  ```bash
  cd build
  python3 -m http.server 8000
  ```
  Then open `http://localhost:8000` in your browser.

* **Using Node.js (`npx serve`):**
  ```bash
  npx serve build
  ```

* **Using Firebase Hosting Local Emulator:**
  ```bash
  firebase serve
  ```
