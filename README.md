# Project: Overload 🚀

A 2D cyberpunk-styled, turn-based puzzle game built in Unity, featuring dynamic grid-based mechanics, recursive physics, and a fully deterministic undo system. Designed with clean architecture principles and optimized for Android mobile devices.

<p align="center">
  <img src="Documentation/Media/Project_Overload.gif" alt="Gameplay Overview" />
</p>

### 🎮 Play the Game
**[Download the Android APK Here](https://drive.google.com/file/d/1ee5VuXKGcj2Za-SP2LUcLk4_NWx4S_z3/view?usp=sharing)**  
*(Note: The game is strictly locked to Landscape orientation for the best mobile experience).*

---

## ⚙️ Core Mechanics
* **Swipe-Driven Movement:** Fluid, intuitive swipe controls built for Android touchscreens, complete with a mouse-input fallback for rapid Editor testing.
* **Recursive Push Physics:** Push blocks into other blocks to trigger chain reactions and solve complex spatial puzzles.
* **Volatile Reactions:** Strategically utilize explosive Red cells and standard Blue reactor cells to clear paths, break walls, and secure the core.
* **Deterministic Undo System:** Made a mistake? Seamlessly rewind your action history step-by-step without breaking the game state or duplicating entities.
* **3-Star Scoring System:** Efficiency matters. Complete levels under strict par-step thresholds to earn maximum stars.

---

## 🏗️ Architecture & Technical Highlights
This project was built from the ground up to prioritize maintainability, scalability, and an engine-agnostic approach to core logic. 

![Project Overload Architecture Map](Documentation/UML/ProjectOverload_Architecture.png)

* **Model-View-Presenter (MVP):** Core grid data (`GridModel`) is strictly separated from visual rendering (`GridView`) and mediated by the `SciFiReactorPresenter`.
* **Event-Driven Architecture:** A custom, allocation-free `EventBus` acts as a central message broker, completely decoupling UI, Audio, and Game Logic. 
* **Command Pattern:** Every valid grid interaction is encapsulated as a `MoveCommand` and pushed to a stack within the `CommandManager`. This drives the step-counter and allows for flawless undo functionality.
* **Service Locator:** Core systems (`AudioManager`, `CommandManager`, `EventBus`) are initialized at the Composition Root (`GameInitializer`) and centralized, eliminating scattered Singleton dependencies.
* **Data-Driven Level Design:** ScriptableObject-based `LevelConfig` assets dictate grid generation, par scores, and initial entity placement, allowing for rapid level creation without touching code.

---

## 💻 Tech Stack
* **Engine:** Unity 6
* **Language:** C#
* **Rendering:** Universal Render Pipeline (URP 2D) with custom axis depth sorting.
* **Camera:** Cinemachine 3.x (Dynamic bounding box sizing and intelligent player tracking).

---

## 👨‍💻 Author
**Salaar Mirza**  
*Software & Game Developer*
