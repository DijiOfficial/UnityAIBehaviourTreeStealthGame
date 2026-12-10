# Stealth AI: Unity Behavior Trees

A third-person stealth game made in Unity 6, built around guards driven by Unity's **Behavior** package.

Watch a gameplay demo or read the short version on [my portfolio](https://dijiofficial.github.io/MyPortfolio/Projects/StealthAI.html).

![The assassin sneaking up behind a guard](Docs/StealthAI.jpg)

## <ins>Introduction</ins>

This game was made with [Unity 6](https://unity.com) as a solo school project for the 3D Game Engine Development course at TUS, during my Erasmus in Ireland. All the free assets used are credited in the [Sources](#sources) section.

You play an assassin who has to take out three targets hidden in an industrial district, guarded by patrols that raise the alarm if they spot you. Inspired by Metal Gear Solid and Dishonored, the game rewards planning a route, waiting for the right moment and striking from behind.

The real goal of the project was the enemies. Unity had just released [Behavior](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html), its graph editor for behaviour trees, and I wanted to see how far I could push it. Every guard runs the same tree: patrol, notice the player, investigate, attack, search, and give up when the trail goes cold.

## <ins>Controls</ins>

| Action | Key |
|---|---|
| Move | W A S D |
| Run | Left Shift |
| Jump, vault and climb | Space |
| Crouch / drop from a ledge | C |
| Lock on to a guard | Tab |
| Stab (in range) or throw a kunai | Left mouse button |
| Quit | Esc |

You can only attack while undetected. Once a guard has found you, your only option is to break line of sight and get away.

## <ins>The Behaviour Tree</ins>

![The guard behaviour tree in Unity's Behavior editor](Docs/BehaviorTree.png)

The tree repeats as long as the guard is alive (`IsDead` is false). Under it, a **Run In Parallel Until Any Succeeds** node runs two branches at once:

1. **Self searches for Player**: the perception node, always running.
2. **Try In Order**: picks what the guard is doing right now, running the first child whose flag is set:
   - `ShouldPatrol` → **Self patrols Waypoints**
   - `FoundPlayer` → **Self attacks Player**
   - `DetectingPlayer` → **Self is DetectionPercent Player** (the detection meter)

The branches never call each other. They only communicate through the blackboard:

| Variable | Type | Meaning |
|---|---|---|
| `Self`, `Player`, `Eyes`, `PlayerTargetLookingSpot` | GameObject | The guard, the player, and the two points the line-of-sight ray goes between |
| `Waypoints` | List of GameObjects | The patrol route |
| `ShouldPatrol` | bool | Nothing is wrong, keep patrolling |
| `SeesPlayer` | bool | The player was in sight on the last check |
| `DetectingPlayer` | bool | The guard has noticed something and the meter is running |
| `FoundPlayer` | bool | The meter filled up, the guard is hostile |
| `DetectionPercent` | float | The detection meter, from 0 to 1, read by the UI |
| `IsDead` | bool | Stops the tree |

### Custom nodes

Unity's built-in nodes didn't cover what I needed, so the four actions doing the real work are custom C# nodes, in [`Assets/Behaviors/CustomBehaviors`](Assets/Behaviors/CustomBehaviors).

#### Search For Player (`SearchForPlayerAction`)

- The player must be within **25 m** and inside a **90° cone** (45° each side) in front of the guard.
- A raycast from the guard's eyes to the player's chest checks that nothing blocks the view.
- The check runs **20 times a second** instead of every frame. Each guard starts with a different offset, so they don't all raycast on the same frame.
- When the player is seen, it sets `SeesPlayer` and `DetectingPlayer` and clears `ShouldPatrol`.

`VisualHelper` draws the cone as a gizmo in the editor, and colours the ray green when the player is visible and red when the view is blocked. It made tuning the guards much easier.

#### Patrol (`CustomPatrolAction`)

Based on Unity's patrol node, rewritten to drive my animator:

- Walks the `Waypoints` list in a loop on the NavMesh, pausing at each point (4.5 s in the level).
- Picks up from the last waypoint after being interrupted, instead of starting over.
- Feeds the agent's speed to the animator so the walk cycle matches the movement.

#### Detection meter (`UpdateDetectionAction`)

- While the player is in sight, the meter fills at 20% per second and the guard turns to face them.
- Past **50%**, the guard walks to where it last saw the player.
- At **100%**, the guard is alerted: it plays a callout, sets `FoundPlayer` and the tree switches to attacking.
- Out of sight, the meter drains at the same rate. Once it's empty, the guard goes back to patrolling.

The meter is shown above each guard, and on indicators at the edge of the screen for guards that are off camera (`ScreenSpaceUIIndicatorManager`).

![The tree running live while the detection meter fills](Docs/Detection.gif)

*The tree live in the editor: the detection branch takes over as the meter fills above the guard.*

![On-screen indicators](Docs/Indicators.jpg)

#### Attack (`AttackPlayerAction`)

- Spawns a rifle in the guard's hand and fires every 1.2 s, aimed at a random point near the player, so a moving player can survive a few shots.
- If the player breaks line of sight, the guard runs to their last known position, then stops and sweeps 60° left and right to look for them.
- After **20 seconds** without finding the player, the guard puts the rifle away, plays a "lost them" line and returns to its patrol.

![A guard shooting and searching](Docs/Search.gif)

*Hiding after being spotted: the attack branch keeps running while the guard shoots and searches (2x speed).*

| Taking a guard out from behind | Getting caught |
|---|---|
| ![Stealth kill](Docs/StealthKill.gif) | ![Caught](Docs/Caught.gif) |

## <ins>The Rest of the Game</ins>

![Top-down view of the level](Docs/Map.jpg)

- **Targets**: three guards are marked as targets, with their distance always on screen. The `GameManager` listens for their deaths and shows the victory screen when all three are down.
- **Stealth kills**: a trigger sphere around the player counts the guards in range and shows a prompt. Attacking pauses the guard's tree, moves the player into position and plays the kill.
- **Homing kunai**: lock on with Tab, then throw. The knife predicts where the guard is going and weaves towards it. You only carry a few.

  ![Locking on and throwing a kunai](Docs/Kunai.gif)

- **Parkour**: vaulting, climbing and ledge movement come from the [Dynamic Parkour System](https://github.com/knela96/Dynamic-Parkour-System) by Èric Canela (MIT licence), hooked into my player script.
- **Feedback**: guards pick one of six death animations at random and play voice lines when they spot or lose you. There is a game over screen with a restart button.

## <ins>Reflection</ins>

Coming from writing my own engines in C++, a graph editor for AI was a new way of working.

What worked well:
- Watching the tree run live, with the active node highlighted, made debugging much faster than reading logs.
- The blackboard keeps each guard's state in one place you can inspect at any time.
- Writing custom nodes in C# is simple, and their "story" sentences (`Self attacks Player`) keep the graph readable.

What I would change:
- Most of the logic ended up inside four large custom actions instead of the graph. Splitting them into smaller nodes (move to, look around, shoot) would make the tree show more of the behaviour, and let other enemy types reuse them.
- `SearchForPlayerAction` and `AttackPlayerAction` use a `static` flag to set themselves up once. A static is shared by every guard, so this should be per-instance state.
- Guards only see. Adding hearing, so that running or a body falling alerts nearby guards, was planned but cut for time.

## <ins>Sources</ins>

- [Unity Behavior](https://docs.unity3d.com/Packages/com.unity.behavior@1.0/manual/index.html), [AI Navigation](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual/index.html) and [Cinemachine](https://unity.com/unity/features/editor/art-and-design/cinemachine)
- [Dynamic Parkour System](https://github.com/knela96/Dynamic-Parkour-System) by Èric Canela (MIT)
- Free asset packs (models, animations, effects and UI icons), in `Assets/Models`:
  - Advance Studios
  - BodyGuards
  - Dagger Pack 1
  - Dumpster
  - Electrical Substation
  - Game Input Controller Icons Free
  - Houidisoft technology
  - House Pack
  - Kunai
  - Mesh Master
  - Military Vehicle
  - Military Pack
  - RPG/FPS Game Assets Industrial (PBR)
  - Pillars Pack
  - Pretorius Lab
  - Ruby
  - Sat Productions
  - SciFi Warehouse Kit
  - Sherbb's Particle Collection
  - Street Lights Pack
  - Transformer Box and Transformer Substation Booth
