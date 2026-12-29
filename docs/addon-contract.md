# PhotoSculpt addon contract

PhotoSculpt is an autofill provider for the G.A.R.D.E.N character creation system. The creator owns the blanks; the addon fills them from a photo. This page is the whole interface the addon needs.

## The six items the host provides

| # | Host provides | Why the addon needs it |
| --- | --- | --- |
| 1 | Slot list: every editable slot with range, default, label, and group (face / hair / colour / body) | This is the blank form to fill |
| 2 | Semantic tag per slot, e.g. `jaw.width`, `nose.length`, `eye.tilt`, `hair.colour` | So the addon knows which measurement goes where without hardcoded names |
| 3 | Get and set value per slot through the same setter the creator's sliders use | Filled values behave exactly like hand edits, clamps and preview included |
| 4 | A preview render of the head (small viewport or screenshot) | Stage 2 refine compares renders with the photo |
| 5 | A place to put a "From photo" button and a panel | UI entry point |
| 6 | Commit / cancel plus read-back of current slot values | Fill is previewable and undoable; presets can be saved and exported |

The addon needs nothing else: no bone names, no blendshape internals, no knowledge of the rig.

## How any slot set gets filled

- Tagged slots get filled; untagged slots stay blank; unknown tags are ignored.
- A new blendshape system that tags its slots with the same vocabulary is fillable the day it lands, with no code change and no retraining.
- Stage 1 (instant): photo to measurements and colours to semantic values, written onto whatever slots are tagged.
- Stage 2 (optional Refine): nudges slot values, re-renders through the host preview, compares against the photo, repeats. Because it optimises on the host's own renderer it is inherently correct for whatever rig exists, including one that does not exist yet.
- User edits are host edits: after filling, the creator's normal sliders show the values and the user tweaks them like any hand-made character.
- Presets are the semantic vector only, so they outlive the current creator or rig.

## Two shapes the host creator might take

- **Explicit sliders or blendshapes:** the slot list is the slider or blendshape list; fill as above.
- **A parametric model with a latent face vector:** the slots are the vector dimensions. The addon needs a small learned bridge (photo embedding to their vector); Stage 1 proposes, Stage 2 refines against their renderer. The contract barely changes: enumerate dimensions with ranges, set the vector, render preview.

## Degradation rules

| Missing piece | Behaviour |
| --- | --- |
| No preview render | Stage 1 only; Refine button hidden |
| No semantic tags | Ship a mapping file keyed by slot labels instead |
| No host panel | Small self-contained overlay |
| Unknown tag | Slot left untouched |
| Slot range narrower than desired | Range from the host wins; value clamped |

## Starter slot tag vocabulary

| Group | Tags |
| --- | --- |
| Shape | `head.width`, `head.height`, `head.depth`, `face.length`, `jaw.width`, `jaw.length`, `jaw.angle`, `chin.length`, `chin.width`, `chin.point`, `cheek.height`, `cheek.width`, `cheekbone.width`, `cheekbone.height` |
| Eyes | `eye.spacing`, `eye.size`, `eye.height`, `eye.tilt`, `eye.depth`, `eye.socket`, `iris.colour`, `pupil.size` |
| Brow | `brow.height`, `brow.tilt`, `brow.thickness`, `brow.arch` |
| Nose | `nose.width`, `nose.length`, `nose.bridge`, `nose.bridge.width`, `nose.tip`, `nose.tip.width`, `nostril.flare`, `nose.angle` |
| Mouth | `mouth.width`, `mouth.corner.height`, `lip.upper`, `lip.lower`, `lip.fullness`, `philtrum.length`, `mouth.protrusion` |
| Skin | `skin.tone`, `skin.undertone`, `skin.freckles`, `skin.roughness`, `skin.age`, `skin.dirt` |
| Hair | `hair.colour`, `hair.brightness`, `beard.colour`, `beard.brightness` |
| Marks | `scar.count`, `scar.intensity`, `tattoo.intensity`, `dirt.intensity` |

The vocabulary is deliberately small and measurement-oriented: every tag names an observable property of a face, not a rig concept. That is what lets the same vector survive a backend change.

## What the addon does not do

- It does not add teeth, ears, horns, hair or new geometry; shape-only morphs cannot grow 3D appendages in a fixed head mesh.
- It does not project the photo as a texture (v1). The face always stays FO4 geometry and lighting; colour arrives through skin, hair and beard colour slots.
- It does not upload, store or distribute the source photo; everything is local and presets never embed the photo.
