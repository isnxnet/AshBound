# Visual Benchmark

Open **Ashbound → Visual Pipeline → Open Visual Benchmark** or open `Assets/_Game/Scenes/VisualBenchmark.unity`, then press Play. The scene clones the Cellblock room template at runtime and uses the regular room builder, the Exile, the Course Camera, and the training dummy. The player can move, jump, dash, swing, and cast using the default controls. This scene runs outside the title, save, and dungeon progression flows.

| Control | Action |
| --- | --- |
| F2 | Compare the selected look with Cellblock's original rendering at the same camera position |
| F3 | Cycle Sanctuary Hall, Dungeon Exploration, Combat Room, Boss Room, and Magical Environment |
| F4 / F5 / F7 | Preview impact, enemy arrival, or boss shockwave |
| F8 | Toggle between the fixed comparison camera and normal player tracking |
| Q | Switch between the Straight Sword and Magic Staff |

## Inspector controls

| Control | Where to edit |
| --- | --- |
| Ambient color and intensity | **Visual Benchmark → Looks** for Cellblock and **Accent Ambient → Light 2D** for the shrine layer. |
| Post-processing | Open a profile in `Assets/_Game/VisualBenchmark`. Each contains Bloom, Color Adjustments, Tonemapping, White Balance, Lift Gamma Gain, Shadows Midtones Highlights, and Vignette. Enable individual overrides before changing the neutral grading parameters. |
| Light radius and color | Open the **Environmental Accent**, **Masked Shrine Light**, or **Sconce Torch** prefab. Use Light 2D for static light, Torch Flicker Light for the torch's mean intensity and radius, and Visual Light Pulse for cycle length and variation. |
| Shadow strength | Use the **Sconce Torch → Warm light → Light 2D** shadow controls. Cast silhouettes with a Shadow Caster 2D on props assigned to sorting layers shared with the light. |
| Mist and light shafts | Adjust the **Low ground mist** and **Slanted skylight** SpriteRenderer alpha. Use **ScrollingFog2D** for scroll and wave controls and **LightShaft2D** for streak and pulse speeds. Duplicate shared materials for scene-specific tuning. |
| Particle density | Use **Emission → Rate over Time** and **Main → Max Particles** on the ember, font mote, and dust Particle Systems. |
| Parallax | Edit Parallax Layer factors on foreground or authored background sprites. The generated Cellblock uses the existing style and quality assets for its depth bands. |
| Emission and water | Tune **Shrine Emission** color and strength. **Water Reflection** controls the reflection tint, wave amplitude, frequency, and speed. Use a full-rect sprite and a vertically flipped SpriteRenderer for the local reflection. |
| Attack cues | Edit **Impact**, **Enemy Arrival**, and **Boss Shockwave** for duration, sparks, ring, and light. **Visual Benchmark → Combat VFX Intensity** scales the preview cues. **Smooth Weapon Trail → Visual Weapon Trail** controls duration, reach, sweep, and tint. A presentation component can call `VisualEffectCue.Play` when an animation or an existing gameplay event requests a cue. |

## Sprite and light authoring

Import pixel art at 32 PPU with Point filtering, uncompressed texture data and no mipmaps. Place matching images in the Sprite Editor's **Secondary Textures** list. Use **`_NormalMap`** for imported normal data, **`_EmissionMap`** for the Ashbound shader's emission, and **`_MaskTex`** for a linear mask texture. The masked blend style in this project reads the red channel. White receives the light and black excludes it. **Visual Accent** receives the masked local light and its own ambient light. The torch and shrine spill affect **Default**. Existing Sprite-Lit and Ashbound shaders can consume normal and mask data. URP's installed Shader Graph package supports authoring new 2D shaders.

The reflection is a sprite projection with animated UVs and a short alpha fade. The light shaft is a translucent sprite and the mist uses a scrolling texture. These effects operate inside Renderer2D's normal transparent sorting and need no camera color copy or custom renderer feature.

## Rendering defaults

Unity 6000.6.11f1 uses URP 17.6.0 and Renderer2D as the default renderer. The audit confirmed Linear color, HDR, render scale 1.0, MSAA disabled in the pipeline, Lit as the default material, Depth/Stencil on, HDR Emulation Scale 1, four light blend styles, a limit of 16 light and one shadow render textures, and post-processing support. The dungeon camera already had post-processing enabled. The title camera had it disabled. The benchmark enables camera HDR and post-processing explicitly and uses the dungeon's 32 PPU, 640 × 360, Stretch Fill, Pixel Snapping, and Retro AA. The shared pipeline and existing camera assets keep their settings.

At 1280 × 720, Pixel Snapping and Stretch Fill render the benchmark to a 1280 × 720 intermediate target. The optional Upscale Render Texture mode uses a 640 × 360 target at the same camera position. In the comparison it gave the smooth gradients and thin silhouettes more visible steps. Pixel Snapping with Point-filtered art retained the more detailed treatment.

Keep 0.50 as the light texture scale for this room and the existing renderer. The 0.75 and 1.00 captures changed soft light and shadow boundaries by very little at this resolution, with no consistent frame-time separation across two passes. The 0.50 setting uses about one quarter of the pixels per light target relative to 1.00. Compare again at the intended ship resolution when authoring tighter, high-contrast shadow shapes. The [test report](TEST_REPORT.md) records the measurements.

## Files

| Location | Content |
| --- | --- |
| `Assets/_Game/Scenes/VisualBenchmark.unity` | Isolated Cellblock comparison and playable combat setup |
| `Assets/_Game/Scripts/Visuals` | `VisualBenchmark`, `VisualLightPulse`, `VisualWeaponTrail`, and `VisualEffectCue` |
| `Assets/_Game/Editor/VisualPipelineUtility.cs` | Editor menu entry for opening the scene |
| `Assets/_Game/Shaders` | `WaterReflection2D` and `WeaponTrail2D` |
| `Assets/_Game/VisualBenchmark` | Five profiles, four light prefabs, three cues, three materials, and shrine texture copies |
| `ProjectSettings/TagManager.asset` | **Visual Accent** sorting layer |

## Art production follow-up

Author a small set of original ceiling apertures and drainage props so shafts and water have clear sources. Add hand-painted normal and specular details to one stone and one iron kit, then test them with the warm torch and cool shrine. Review the Combat Room preset with overlapping guard and Warden warnings before applying it to a production room. Keep the strongest highlights on interactables and short combat cues.

[Unity Pixel Perfect Camera reference](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-urp/2d-pixelperfect/ref) · [Renderer 2D asset reference](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-urp/2drenderer-data-overview) · [Sprite secondary textures](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-urp/2d-index/secondary-textures)
