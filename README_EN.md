# Magical Girl and the Snow Square

[中文](README.md)

![She waves on the snow square](images/cover.jpg)

A toon-shaded magical girl and a Christmas ice rink whose lights turn from cool to gold. Both are Blender files and work separately or together. The character also comes as GLB, FBX and a Unity (URP) package.

## Files

| Path | Contents |
|---|---|
| `character/MagicalGirl.blend` | Main character file with rig, expressions, cloth and packed textures |
| `character/glb/` | Three levels of detail (about 150k, 80k and 30k triangles). LOD0 has the idle and twirl clips. Wand and tiara are separate files |
| `character/fbx/` | One model, two clips. The clip files carry no textures, import them together with the model |
| `unity/MagicalGirl/` | URP package for Unity 2022.3 and 6: toon shaders, helper bone scripts, one-click prefab. See its README (Chinese) |
| `scene/SnowSquare.blend` | The square: rink, Christmas tree, stalls, houses, snowfall, sky and lights |

Needs **Blender 5.3.1** or newer with EEVEE.

## Character

![Four views](images/character_turnaround.jpg)

![Expressions](images/character_expressions.jpg)

Select `MagicalGirl_Rig`. The sliders are under Object Properties > Custom Properties.

- **Expressions**: a slider at full is the designed limit, and sliders can be combined. A vowel takes the mouth over from a smile, a blink takes over from widened eyes.
- **Gaze**: `look_x` and `look_y`, −1 to 1.
- **Clips**: `MG_Idle` and `MG_Twirl`. There are also two still poses, `MG_Hero` (holding the wand) and `MG_Wave`.
- **Shading direction**: move the empty `MG_LightDir`. It is independent of the scene lights.
- **Cloth**: set `cloth_sim` to 1, go to frame 1 and play.
- **Elbows**: bend the forearm with the X rotation of `lowerArm` only. Y turns the wrist.
- **Boots and stockings**: hide `Boots` to see the foot in its stocking, then `Stockings` and `StockingTrim` for the bare foot. Only the Blender file has this. The GLB, FBX and Unity versions leave out what the boots cover.

## Scene

| Cool | The golden ring spreads | Gold |
|---|---|---|
| ![](images/scene_cool.jpg) | ![](images/scene_ring.jpg) | ![](images/scene_gold.jpg) |

Press play for a 6.6 second demo. The lights follow these custom properties of the scene. Remove the demo keyframes before setting your own values.

| Property | Effect |
|---|---|
| `mg_full` | Overall level |
| `mg_off` | Radius of the cool lights in metres. 95 is all on, a negative value all off |
| `mg_gold` | How far the golden light has spread. 0–8 climbs the tree, from 12.9 it runs outwards from the centre, 95 is everything |
| `mg_lamp` | The same for the bulbs |
| `mg_sky` | Sky from blue to warm, 0–1 |
| `mg_dim` | Darkens the sky and the distance, 0–1 |
| `mg_beat` | Bulbs flash with the beat. 0 by default, key it to your music |
| `mg_ice` | Colour scheme of the ice, 3 by default |

Cameras: `Cam_Front`, `Cam_High` and `Cam_Near`. The ice is at height 0, units are metres, the centre of the rink is the origin.

## Putting the character into the scene

1. Open `scene/SnowSquare.blend`, choose File > Append and take the collection `MagicalGirl` from `character/MagicalGirl.blend`.
2. Append an action such as `MG_Wave` and assign it to `MagicalGirl_Rig`.
3. Append the text `MG_light_setup.py`, open it in the Text Editor and press Run Script once. This connects the shading direction to `MG_LightDir`. Without it, moving the empty has no effect.
4. Hide the collection `Physics` and the object `HairPart`, and `Wand` and `Tiara` if she does not use them. Switch them off for the viewport and for rendering.

## Licence

**[CC BY-NC 4.0](LICENSE)** plus an **[additional permission](ADDITIONAL_PERMISSIONS.md)**: individual creators may receive platform creator incentives and voluntary tips for content made with these works. This covers everything in the repository, including the Unity scripts and shaders.

| Use | Allowed? |
|---|---|
| Videos, images and streams that you publish | Yes, with attribution |
| Creator incentives, revenue share and viewer tips for these | Yes, for individuals |
| Changing the models or scene and sharing them for free | Yes, with attribution and a note on what you changed |
| Selling the models, the scene or adapted versions | No |
| Sponsored work, paid commissions, content behind a paywall | Ask the author first |
| Commercial use, including in paid games, software or products | Ask the author first |

### Attribution

Name the author, the source and the licence, for example:

> Model / scene: BrumaireParis, from <https://github.com/BrumaireParis/magical-girl-snow-square>, CC BY-NC 4.0

## Notes

- The character sheet was generated with AI.
- The toon shading follows etxp/endfield-rossi-toon (MIT), see [third-party notices](THIRD_PARTY_NOTICES.md).
- The mood of the square is inspired by the Christmas night in the μ's "Snow halation" music video. Layout, models and textures are original, no official material is used, and there is no affiliation with the rights holders.
- I have not tested the Unity package in the Unity editor yet. It is included as a convenience. Issues are welcome.
