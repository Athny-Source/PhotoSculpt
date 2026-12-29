# UI concept prompt (Gemini, with image reference attached)

Attach `reference/current-mock.png` (the Vault-Tec Customization Suite mock) to the Gemini chat, then paste the prompt below.

```text
You are a senior game UI concept artist. Produce a single 16:9 (1920x1080) in-engine game screen mockup for a character-creation screen.

I am attaching the existing mockup `current-mock.png` as the visual reference. Copy its identity exactly, then add one new feature: a Where Winds Meet style photo-scan image box.

What the reference already is:
- A Vault 111 bathroom mirror scene from Fallout 4: green tiled walls, vanity lights over a large mirror, a man in a pale patterned short-sleeve shirt reflected in the mirror, standing at the sink.
- Overlaid on the left is a translucent dark-green terminal UI: thin 1px borders with corner brackets, monochrome phosphor green text and bars, pixel/terminal typography, subtle scanline glow.
- Top left header: "APPEARANCE // NATE_WASTELAND [MALE]" and below it "[VAULT-TEC CUSTOMIZATION SUITE // v1.0.4]". Top right: "[Z] UNDO   [Y] REDO   [C] COMPARE".
- Left vertical icon rail: PRESETS, FACE (active), HAIR, EXTRAS, BODY, MMO, each with a pictogram above its label.
- Main panel: a PRESETS row (01 02 03 04 [RANDOMIZE]); rows "SKIN TONE" (swatch row), "FACE SHAPE 04 / 14", "EYES 02 / 12" (iris swatches), "NOSE 03 / 14", "MOUTH 01 / 12", "JAW 05 / 12", "SCARS / EXTRAS 02 / 10", each with chevrons and a segmented tick bar; then "▼ FINE SCULPT" with DEPTH (WHEEL), SCALE and ANGLE sliders.
- Bottom bar: "[LMB] SELECT   [RMB] TURN HEAD   [WHEEL] SCULPT DEPTH   [B] BODY STEP-BACK   [R] RANDOMIZE   [ENTER] CONFIRM".

Now add the photo-scan feature, keeping the same green terminal style:

1. Add a new tab "PHOTO" to the left icon rail, placed between PRESETS and FACE, with a camera/face pictogram. It is the active tab; all other rail icons stay visible.
2. In the main panel, the top part (about 45% of the panel height) becomes a square PHOTO SCAN well:
   - Section header "PHOTO SCAN" with a small right-aligned "100% LOCAL" badge.
   - Inside, a square photo frame with corner brackets and a faint oval face guide. A realistic portrait photo is loaded in it: a front-facing woman in wasteland clothing, plain background, shoulders-up. The photo is the only full-colour element on the screen.
   - Four small draggable alignment pins sit on the photo at left eye, right eye, nose tip and chin, drawn as tiny green crosshair/diamond markers.
   - Under the photo: a status line "FACE DETECTED 98% · FRONTAL OK", and on the right a bright primary button "GENERATE FROM PHOTO" next to a quieter secondary button "REFINE 10-60s".
   - Below that, a toggle row "AUTO CONFORM" with a small slider (thumb around 70%) and the value "70".
3. Below the photo well, the existing slider rows remain visible so the user can see what the photo filled: keep "SKIN TONE", "FACE SHAPE", "EYES", "NOSE", "MOUTH", "JAW", "SCARS / EXTRAS" and "FINE SCULPT". Put a small bright-green dot on each row that was filled from the photo. Values may differ from the reference.
4. Bottom bar: insert "[V] PHOTO" before "[ENTER] CONFIRM"; keep everything else as in the reference.
5. The mirror scene on the right stays exactly as in the reference: same character, same pose, same lighting and composition; the character reflection does not change.

Style requirements:
- Same palette: single phosphor green on near-black translucent panels, plus the photo's own colours. No other accent colours, no purple or cyan, no rounded modern cards, no glassmorphism, no emoji.
- Crisp, correctly spelled, legible text. Use exactly the labels quoted here.
- It should look like a captured in-engine screenshot of a stylised game, not a flat vector illustration, not a web page; no browser chrome, no phone bezel.
- Keep the 16:9 framing and do not shift or crop the reference scene composition.

Output: one image, 16:9.

If you can produce two images, make the second one "Variant B": the same green terminal style, but PHOTO SCAN is a full-screen modal on top of the bath scene, with the square photo well on the left, a live 3D head preview in the centre (the man from the mirror, re-sculpted to match the photo) and the AUTO CONFORM controls and the fill list on the right, with the same header and bottom key-hint bar.
```
