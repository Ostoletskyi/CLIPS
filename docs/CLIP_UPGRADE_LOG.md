# CLIP UPGRADE LOG

This log tracks the tunnel clip upgrade in production steps. It is intended to make scene work reviewable instead of "magic".

## STEP 01
- Step ID: `STEP 01`
- Name: `Atmosphere And Depth`
- Status: `DONE`
- What was done:
  - Added dark tunnel atmosphere with linear fog, animated fog pulse and depth fade.
  - Added wall-mounted haze modules instead of floating planes, so atmosphere supports light without looking detached.
  - Kept the far end of the tunnel dissolving into darkness instead of flat visibility.
- Files changed:
  - `Assets/Scripts/Core/InfiniteTunnelController.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
- Manual Unity actions:
  - Run `Tools > Clip Scene > Apply Playable Setup`.
  - In `Clip Scene Tuning`, adjust `Fog Density`, `Fog Start`, `Fog End`, `Haze Cards`, `Haze Alpha`.
- Risks / limitations:
  - Haze is faked with modular wall-mounted emitters and lights, not true volumetrics.
- Next logical step:
  - `STEP 02`

## STEP 02
- Step ID: `STEP 02`
- Name: `Cinematic Lasers`
- Status: `DONE`
- What was done:
  - Rebuilt lasers into a thin core beam plus glow layer.
  - Added scanner sweep, impact flash, sparks and scorch trail marks.
  - Laser mounts are distributed across segment height and scan walls instead of reading like static lines.
- Files changed:
  - `Assets/Scripts/Core/LaserBeamReactive.cs`
  - `Assets/Scripts/Core/InfiniteTunnelController.cs`
- Manual Unity actions:
  - In `Clip Scene Tuning`, adjust `Laser Every N`, `Lasers Per Segment`, `Laser Glow Width`, `Laser Trail Life`.
- Risks / limitations:
  - Volumetric light is still an approximation based on glow, sparks and haze support.
- Next logical step:
  - `STEP 03`

## STEP 03
- Step ID: `STEP 03`
- Name: `Orb Field`
- Status: `DONE`
- What was done:
  - Added a pooled orb field with multiple travel directions, depth spread, light contribution and corridor clamping.
  - Orbs now support parallax and scene depth without leaving the tunnel bounds.
- Files changed:
  - `Assets/Scripts/Core/OrbFieldController.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
  - `Assets/Scripts/Editor/ClipSceneTuningWindow.cs`
- Manual Unity actions:
  - In `Clip Scene Tuning`, adjust `Orb Count`, `Orb Speed`, `Orb Light`, `Spawn Radius`, `Depth Spread`.
- Risks / limitations:
  - High orb counts with many lit orbs can still cost performance on weaker hardware.
- Next logical step:
  - `STEP 04`

## STEP 04
- Step ID: `STEP 04`
- Name: `Local Lighting And Wall Lights`
- Status: `DONE`
- What was done:
  - Added stronger wall lights, accent modules and reactive support lighting.
  - Moved most of the musical pulse into emissive strips and light actors instead of camera shake.
  - Added brighter reactive ranges from near-dark to bright beats.
- Files changed:
  - `Assets/Scripts/Core/InfiniteTunnelController.cs`
  - `Assets/Scripts/Core/EmissionReactive.cs`
  - `Assets/Scripts/Core/LightReactive.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
- Manual Unity actions:
  - In `Clip Scene Tuning`, adjust `Wall Lights`, `Base Emission`, `Energy Boost`, `Peak Boost`.
- Risks / limitations:
  - Lighting is intentionally accent-driven; raising all values too far will flatten the scene.
- Next logical step:
  - `STEP 05`

## STEP 05
- Step ID: `STEP 05`
- Name: `Tunnel Content`
- Status: `DONE`
- What was done:
  - Added cables, pipes, support ribs, side blocks, service boxes, ceiling details and wall modules.
  - Replaced the worst "floating plywood" feeling with protruding wall-mounted structures.
  - Added path safety clamping so tunnel offsets do not throw the frame outside the corridor.
- Files changed:
  - `Assets/Scripts/Core/InfiniteTunnelController.cs`
  - `Assets/Scripts/Editor/ClipSceneTuningWindow.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
- Manual Unity actions:
  - In `Clip Scene Tuning`, adjust `Support Structures`, `Cable Runs`, `Pipe Runs`, `Path Lateral`, `Path Yaw`.
- Risks / limitations:
  - This is still procedural primitive-based dressing, not a bespoke modeled environment.
- Next logical step:
  - `STEP 06`

## STEP 06
- Step ID: `STEP 06`
- Name: `Doors And Route Events`
- Status: `DONE`
- What was done:
  - Added sliding doors, cue-based route slowdowns and auto-generated door beats over the track.
  - Kept the system lightweight and tied to sequence timing instead of building a complex timeline setup.
- Files changed:
  - `Assets/Scripts/Core/FlightSequenceController.cs`
  - `Assets/Scripts/Core/SlidingDoorController.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
  - `Assets/Scripts/Editor/ClipSceneTuningWindow.cs`
- Manual Unity actions:
  - In `Clip Scene Tuning`, adjust `Enable Doors`, `Door Count`, `Auto Cues`.
- Risks / limitations:
  - Doors are procedural and not yet using authored animation clips or a custom Animator graph.
- Next logical step:
  - `STEP 07`

## STEP 07
- Step ID: `STEP 07`
- Name: `Camera And Cinematic Motion`
- Status: `PARTIAL`
- What was done:
  - Removed the worst camera shake and disabled most director offsets.
  - Camera now prioritizes fast forward travel with corridor clamping instead of noisy wobble.
  - Presets were retuned to keep aggressive levels inside safer motion bounds.
- Files changed:
  - `Assets/Scripts/Core/CorridorFlyCamera.cs`
  - `Assets/Scripts/Core/ClipCinematicDirector.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
  - `Assets/Scripts/Editor/ClipSceneTuningWindow.cs`
- Manual Unity actions:
  - Run `Apply Playable Setup` again after pulling changes.
  - Use preset levels `4-6` first.
- Risks / limitations:
  - Fully authored cinematic camera beats and special turns are intentionally reduced right now to avoid broken motion.
- Next logical step:
  - `STEP 08`

## STEP 08
- Step ID: `STEP 08`
- Name: `Final Presentation`
- Status: `DONE`
- What was done:
  - Hidden runtime speed UI by default.
  - Replaced ugly screen noise with a restrained lower-right caption for track and author.
  - Added rounded screen corners, bloom and optional bokeh-style depth-of-field controller.
- Files changed:
  - `Assets/Scripts/Core/ClipCinematicDirector.cs`
  - `Assets/Scripts/Core/FlightSpeedRuntimeUI.cs`
  - `Assets/Scripts/Core/ClipPostProcessController.cs`
  - `Assets/Scripts/Editor/ClipSceneAutoSetup.cs`
- Manual Unity actions:
  - In `Clip Scene Tuning`, fill `Track Title` and `Composer / Author`.
  - Use `Apply Post FX` if you tweak bloom/vignette/DOF manually.
- Risks / limitations:
  - URP post FX is enabled through reflection to avoid compile issues; if a specific URP feature is absent in the current renderer asset, it will fail soft.
- Next logical step:
  - `STEP 09`

## STEP 09
- Step ID: `STEP 09`
- Name: `Smoothing`
- Status: `PARTIAL`
- What was done:
  - Smoothed camera travel.
  - Added light and emission smoothing and decays.
  - Reduced path aggression and visual detachment.
- Files changed:
  - `Assets/Scripts/Core/CorridorFlyCamera.cs`
  - `Assets/Scripts/Core/EmissionReactive.cs`
  - `Assets/Scripts/Core/LightReactive.cs`
  - `Assets/Scripts/Core/InfiniteTunnelController.cs`
- Manual Unity actions:
  - If the scene still feels too sharp, lower `Peak Boost`, `Pulse Amount`, `Laser Every N` aggression in tuning.
- Risks / limitations:
  - Some strobing remains intentional because the scene is still music-reactive.
- Next logical step:
  - `STEP 10`

## STEP 10
- Step ID: `STEP 10`
- Name: `Control Panels And Ranges`
- Status: `DONE`
- What was done:
  - Expanded the tuning window with global presets `1-10`.
  - Added blocks for camera, orb field, tunnel, sequence, director and post FX.
  - Presets now apply immediately and rebuild runtime scene content where needed.
- Files changed:
  - `Assets/Scripts/Editor/ClipSceneTuningWindow.cs`
  - `Assets/Scripts/Core/InfiniteTunnelController.cs`
  - `Assets/Scripts/Core/OrbFieldController.cs`
  - `Assets/Scripts/Core/FlightSequenceController.cs`
  - `Assets/Scripts/Core/ClipPostProcessController.cs`
- Manual Unity actions:
  - Use `Preset Level` for broad tuning.
  - Use `Rebuild Scene` after major content changes.
- Risks / limitations:
  - Presets are intentionally biased toward safe cinematic readability now, not maximum chaos.
- Next logical step:
  - Polish scene-specific timing and any manual Unity composition tweaks.

## SUMMARY
- Completed:
  - Atmosphere and depth
  - Laser rebuild
  - Orb system
  - Local lighting
  - Tunnel content
  - Doors and route events
  - Final presentation
  - Tuning panel upgrades
- Partially completed:
  - Camera cinematography
  - Smoothing pass
- Not completed:
  - No external free assets were integrated automatically.
  - No authored Animator-based cinematic camera choreography was added.
- Manual user actions:
  - Run `Tools > Clip Scene > Apply Playable Setup`
  - Open `Tools > Clip Scene Tuning`
  - Start from preset `4`, `5` or `6`
  - Fill `Track Title` and `Composer / Author`
  - Adjust post FX and scene light intensity to taste

## HOTFIX 2026-03-21
- Step ID: `HOTFIX-01`
- Name: `Tuning Window Stability`
- Status: `DONE`
- What was done:
  - Fixed `OrbFieldController` so it safely resolves `followTarget` before rebuilds and orb respawns.
  - Fixed `ClipSceneTuningWindow` so layout closes correctly even if an exception occurs during preset application.
  - Added automatic `followTarget` assignment from `Camera.main` when the tuning window discovers scene objects.
- Files changed:
  - `Assets/Scripts/Core/OrbFieldController.cs`
  - `Assets/Scripts/Editor/ClipSceneTuningWindow.cs`
- Manual Unity actions:
  - Reopen `Tools > Clip Scene Tuning` if it was already in a broken GUI state.
- Risks / limitations:
  - If the scene has no active `Camera.main`, orb rebuild still intentionally does nothing.
- Next logical step:
  - Resume tuning from a clean scene state.
