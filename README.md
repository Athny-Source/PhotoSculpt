# G.A.R.D.E.N: Character Image Gen Concept

PhotoSculpt / WastelandLens: Where Winds Meet-style photo-to-character face sculpting for Fallout 4 on G.A.R.D.E.N (custom Godot-based engine with C# modding).

**Status:** concept only. The reference backend in `src/` compiles and runs a self-checking demo, but none of it is hooked into the engine yet, and the original brief (`reference/PhotoSculpt-WastelandLens-spec.docx`) is marked investigation and verification only.

## The idea

Load a photo (file, drag-drop, clipboard, webcam, or phone over local Wi-Fi) and the character creator fills itself in: head proportions from facial landmarks when a human face is found, silhouette and colour when it is not, plus hair and beard colour match. The character stays a normal, editable Fallout 4 character: every filled value lands on the creator's own slots, can be tweaked by hand, and exports as a compact JSON preset without the source photo or any Bethesda assets.

PhotoSculpt is not a character creator and owns no rig. It is an **autofill addon for whatever character creation system G.A.R.D.E.N ships**: the creator owns the blanks, the addon fills them from a photo.

## Decisions

| # | Question | Decision |
| --- | --- | --- |
| 1 | Canonical face representation | Adapter seam: a neutral semantic face vector plus a rig backend. Nothing hard-wired to today's FO4 bone-region rig; the addon fills whatever slots the host creator exposes and picks up the planned G.A.R.D.E.N blendshape system when it lands. |
| 2 | Likeness engine | Two-stage. Stage 1 is an instant geometric fit (478-point landmarks when a human face is detected, silhouette contour otherwise). Stage 2 is an optional 10 to 60 second "Refine" loop: render the head in the host preview, compare with the source photo, adjust the vector, repeat. No synthetic dataset, no training, and it re-fits automatically against any future rig. |
| 3 | Product shape | Standalone Studio scene first, built on the same slot seam; in-game modal (Vault 111 mirror, Doc Crocker, hotkey) later. |
| 4 | Meme / stylised inputs | No separate mode: one conforming pipeline. The image decides how far the shape goes. Human-like targets clamp to vanilla-safe ranges, cartoon or animal targets push shape slots wider (adaptive clamp). v1 is geometry and colour only; no UV photo projection layer. |
| 5 | Scope | Face plus hair and beard colour match. |
| 6 | Non-face alignment | Fully automatic, zero clicks (silhouette fit). |
| 7 | Conform strength | Derived automatically from how human-like the image is, with an optional override slider. |
| 8 | Build order | Slot contract probe first (list the creator's slots, write test values through its setter, confirm the preview reflects them), then Stage 1 fit, then Stage 2 refine. |

## Flow

```
photo
  |
  +-- features: landmarks (human face) / silhouette + colours (anything else)
  |
  +-- semantic face vector: jaw.width, nose.length, eye.tilt, hair.colour, ...
  |
  +-- host creator: slot list + semantic tags + setter + preview render
  |
  +-- Stage 1 fill (instant) --+-- Stage 2 Refine (optional, render-in-the-loop)
  |
  +-- values now live in the creator's own sliders
  |
  +-- user tweaks, commits, saves a preset (semantic vector JSON)
```

## Repository layout

| Path | Contents |
| --- | --- |
| `docs/character-image-gen-concept.md` | **G.A.R.D.E.N: Character Image Gen Concept** - the backend architecture: contract, data model, pipeline math, hosting guide, test-double table, limits. |
| `src/GardenCharacterImageGen/` | Reference backend in pure .NET: semantic vector, host contract, analysis, conform, slot binder, refine loop, presets, and a console demo with checks. Run `dotnet run -c Release`. |
| `docs/addon-contract.md` | The six-item addon contract, slot tag vocabulary, degradation rules, and the two host shapes (explicit slots or latent face vector). |
| `prompts/ui-concept-gemini.md` | Prompt for a Where Winds Meet-style photo-scan UI concept, using `reference/current-mock.png` as the visual reference. |
| `concepts/` | Round 1 UI concept images (in-panel and modal variants) with review notes. |
| `reference/PhotoSculpt-WastelandLens-spec.docx` | Original technical spec and feasibility brief. |
| `reference/current-mock.png` | Current Vault-Tec Customization Suite mock concept. |

## Open questions

- Exact slot list and semantic tags of the G.A.R.D.E.N creator once its blendshape system exists.
- Whether the Studio ships as a companion tool for preset export or as a dev scene inside the engine runtime.
- Hair tint limits: FO4 hair is tinted through material colour, so brightness matching is capped by the texture; UI should say "best match".
