# UI concepts, round 1 (Gemini, with `reference/current-mock.png`)

| File | Variant | Summary |
| --- | --- | --- |
| `v1-a-panel.png` | A, in-panel | PHOTO tab active in the left rail; square PHOTO SCAN well on top of the main panel; buttons, AUTO CONFORM slider and the FACE slider rows below. Mirror scene unchanged. |
| `v1-b-modal.png` | B, modal | Full-screen PHOTO SCAN modal: SOURCE PHOTO on the left, 3D PREVIEW // PHOTO CONFORM in the centre, AUTO CONFORM and the filled slot list on the right. Scene dimmed behind. |

## Review notes

Both hold the reference identity well (palette, brackets, typography, rail, bottom bar with `[V] PHOTO`).

Variant A
- Matches the existing creator flow; slider rows with fill dots read clearly.
- Issue: the photo well is not actually square; a small portrait sits centred inside a wide bracket frame with dead space on both sides.
- Issue: the EYES row lost the iris-swatch sub-row the reference mock had.
- No empty / no-photo state shown.

Variant B
- Best "scan moment" and closest to the Where Winds Meet feel; the 3D preview column shows the photo-conform result live.
- Issue: right column has no heading separating AUTO CONFORM from the filled slot list.
- Issue: GENERATE FROM PHOTO sits under the source photo rather than near the preview it affects.
- No empty / no-face / processing states shown.

## Open choices

1. Direction: A (photo widget inside the normal creator panel) or B (dedicated scan modal). Possible hybrid: B for the first scan, collapsing into A for later re-scans.
2. Next round of images should be the state set for the chosen variant: empty drop zone, manual pins / low confidence, processing or refine progress, NO FACE contour-fit-only.
3. Fixes for round 2: square photo well filling panel width in A; restore EYES swatch sub-row; right-column heading in B; GENERATE button placement next to the preview.
