# Project: Overload

A 2D cyberpunk-styled puzzle game built in Unity, featuring dynamic grid-based mechanics, recursive physics, and a fully deterministic undo system. 

## 🛠 Architecture & Technical Highlights
This project was built with clean code principles, prioritizing maintainability and a robust, scalable architecture:

*   **Design Patterns:** Utilizes a Service Locator, EventBus, and the Command Pattern to completely decouple systems and ensure allocation-free event broadcasting.
*   **Model-View-Presenter (MVP):** Core grid logic (`GridModel`) is strictly separated from visual rendering (`GridView`), seamlessly mediated by Presenters.
*   **Deterministic Undo System:** All grid interactions are tracked via a `CommandManager`. The undo functionality broadcasts state restoration events to redraw the grid flawlessly without mimicking reverse movements or duplicating entities.
*   **Dynamic Visuals & Camera:** Features automated grid generation, URP 2D custom axis depth sorting, and an intelligent Cinemachine camera setup that recalculates confiner bounds and invalidates shape caches at runtime.

## 🎮 Core Mechanics
*   **Grid Physics:** Recursive push logic and complex collision rulesets, including Red/Blue cell reaction blast sequences.
*   **Adaptive Camera:** Camera dynamically locks dead-center on small tutorial grids and smoothly tracks the player on sprawling, large-scale levels.
*   **Scoring System:** A 3-star evaluation system driven by step-count tracking and par thresholds.
*   **Input:** Hybrid mobile touch InputManager with an Editor mouse fallback.

## 💻 Tech Stack
*   **Engine:** Unity 6 (URP 2D)
*   **Language:** C#
*   **Key Packages:** Cinemachine 3.x, Universal Render Pipeline"# Project: Overload" 
