# Turbo Jam — Assets & Licenses

Record the source and license for every audio file, mesh, texture, material, font, or icon used in the project (no copied third-party game assets or unauthorized vehicle brand logos).

## Branding & App Art
| Asset Path | Type | Source | License | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `Assets/_Game/Art/TurboJam_Icon.png` | Image (App Icon) | Original generated diorama icon | Original / Project-owned | Android & default app icon |
| `Assets/_Game/Resources/Art/TurboJam_Logo.png` | Image (Logo Sprite) | Original generated 3D title logo | Original / Project-owned | Shown unmodified (`Color.white`) on boot & branding screens |
| Studio credit (`A Game by Zoomify Studios`) | UI Text Badge | Rendered in code via `BootController.cs` | Original / Project-owned | No studio image asset used |

## Audio (13 Synthesized WAV Clips)
All clips are mono 44.1 kHz WAV files procedurally synthesized via `Tools~/generate_sfx.py` (original / CC0).

| Asset Path | Type | Notes |
| :--- | :--- | :--- |
| `Assets/_Game/Audio/bgm.wav` | Audio (Music) | Cheerful looping xylophone background track |
| `Assets/_Game/Audio/tap.wav` | Audio (SFX) | Bubbly woodblock vehicle tap pop |
| `Assets/_Game/Audio/button.wav` | Audio (SFX) | Glossy UI button click |
| `Assets/_Game/Audio/exit.wav` | Audio (SFX) | Vehicle exit turbo sweep (pitch-shifted per combo) |
| `Assets/_Game/Audio/combo.wav` | Audio (SFX) | Combo chain chime |
| `Assets/_Game/Audio/bump.wav` | Audio (SFX) | Playful cartoon car horn / blocked bump |
| `Assets/_Game/Audio/undo.wav` | Audio (SFX) | Undo rewind cue |
| `Assets/_Game/Audio/coin.wav` | Audio (SFX) | Metallic coin reward chime |
| `Assets/_Game/Audio/star.wav` | Audio (SFX) | Star award pop (1-by-1 win celebration) |
| `Assets/_Game/Audio/unlock.wav` | Audio (SFX) | Level/skin unlock fanfare |
| `Assets/_Game/Audio/startup.wav` | Audio (SFX) | Studio intro startup chime |
| `Assets/_Game/Audio/win.wav` | Audio (SFX) | Level complete marimba fanfare |
| `Assets/_Game/Audio/lose.wav` | Audio (SFX) | Out-of-moves / time-up descending cue |

## 3D Meshes, Materials & Procedural Textures
| Asset Path / Generator | Type | Source | License | Notes |
| :--- | :--- | :--- | :--- | :--- |
| `Assets/_Game/Resources/Materials/JamOut_BodyMat.mat` | URP Material | Project asset | Original / CC0 | Persistent vehicle/prop material for shader preservation |
| `Assets/_Game/Resources/Materials/JamOut_ShadowMat.mat` | URP Material | Project asset | Original / CC0 | Soft contact shadow material |
| `Assets/_Game/Resources/Materials/JamOut_ParticleMat.mat` | URP Material | Project asset | Original / CC0 | Dust & win confetti particle material |
| `Assets/_Game/Scripts/Vehicles/Vehicle.cs` | 3D Meshes | Procedural runtime compound models | Original / CC0 | 12 original Indian-inspired vehicles (no brand logos) + highway barriers |
| `Assets/_Game/Scripts/Vehicles/ProceduralWorldTextures.cs` | Textures | Procedural runtime generation | Original / CC0 | Parking bay concrete/hex pavers, markings, asphalt perimeter roads |
| `Assets/_Game/Scripts/UI/ProceduralUiArt.cs` | UI Sprites | Procedural runtime generation | Original / CC0 | 9-sliced glossy buttons/pills, gradients, vector icons, 3D metallic coin sprite |
