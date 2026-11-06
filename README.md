# Autonomous Drone & Simulated Robotic Arm (Unity 3D)

M2 Computer Science project (embedded systems, robotics), **work in progress**.

The goal is to build a simulated robotic arm in Unity 3D, driven by an autonomous drone that localizes itself through **mathematical odometry** (pose estimation using matrix computation, no computer vision). The simulated scene is a fishing scenario: a boat, a robotic arm, and catchable fish.

## Current status

**Done**
- Multi-joint robotic arm (base, shoulder, elbow, wrist) built with Unity's `ArticulationBody` physics
- Manual keyboard control of each joint (`Controller.cs`)
- Automated joint motion toward a target angle with configurable speed (`TestMove.cs`, disabled by default in the scene)
- Object-grabbing mechanism: detects nearby objects tagged `Attrapable` with a physics overlap check and attaches them to the arm's hook point (`Grappin.cs`)
- **Forward kinematics** with homogeneous 4×4 matrices (`CinematiqueDirecte.cs`): computes the end-effector position from the joint angles and compares it with the actual position given by the physics engine
- Simulation scene with a boat and animated fish assets

**Planned**
- Inverse kinematics of the arm (reach a target position automatically)
- Odometry and pose estimation using matrix computation (transformations, state propagation)

## Forward kinematics

`CinematiqueDirecte.cs` rebuilds the end-effector position without reading it from the scene:

1. At start-up, it stores each rigid segment as a fixed offset vector (position of the child joint in the parent joint's frame) and each joint's initial local rotation.
2. On each request, it reads the current joint angles (`ArticulationBody.jointPosition`, in radians) and builds one local transform per joint:
   `T = Translation(offset) · Rotation(angle) · InitialRotation`
   (rotation around Y for the base, around X for shoulder, elbow and wrist).
3. It chains the matrices from the root (the boat) to the end effector:
   `T_total = T_root · T_base · T_shoulder · T_elbow · T_wrist · T_effector`
4. The computed position is the translation column of `T_total`. It is logged next to the real position and the distance between them, which serves as a check that the model is correct.

The matrix math uses Unity's built-in `Matrix4x4`; the X/Y rotation matrices are written by hand.

## Tech stack

- Unity 2022.3 LTS (3D, `ArticulationBody` physics)
- C#
- Unity `Matrix4x4` for homogeneous transforms (no external library so far)

## Getting started

1. Install Unity Hub and Unity **2022.3.19f1**
2. Clone this repository
3. Open the project folder from Unity Hub
4. Open `Assets/Scenes/SampleScene.unity` and press Play

**Arm controls**
- Left/Right arrows: base
- Up/Down arrows: shoulder
- W/S: elbow
- A/D: wrist
- Left mouse click: run forward kinematics and log computed vs. real end-effector position in the Console

## Project structure

```
Assets/
├── Controller.cs           # Keyboard control of the arm joints
├── TestMove.cs             # Automated joint movement (disabled by default)
├── Grappin.cs              # Object detection and grabbing
├── CinematiqueDirecte.cs   # Forward kinematics with 4x4 matrices
└── Scenes/
    └── SampleScene.unity   # Simulation scene (boat, arm, fish)
```

All arm scripts are attached to the `Base` GameObject, except `Grappin.cs`, which sits on the gripper.

## Credits

3D assets: *Quirky Series Ultimate* (animals) and *Low Poly Single Boat* (third-party packs).

---

*This README was written with the help of Claude (Anthropic).*
