# Overnight log (branch art/overnight)

Decisions and results are appended per stage. Self-review replaces approvals.

## Start
- Branch art/overnight created from main at 10abf77 (Berlin stage 2-3 golden patch).
- Working tree already contained uncommitted prefab/icon/scene changes from earlier art passes; they ride along on this branch and are committed with the first stage that touches them.

## A1 Kursk regression after FBX mirror fix
- The mirror fix (YF_FLIPX) is applied only in the Berlin Blender scripts; no Kursk/Units/Props FBX changed (git diff confirms only Berlin* models differ). Kursk rebuilt: NavCheck 78 routes, 0 problems; screenshots look as before. No fixes needed.

## A2 Craters carve terrain
- Berlin terrain was flat 3.00 m under the craters (urban branch skipped the shell-hole carve). Added an urban branch in MapBuilder.Height: 0.55 m dish per crater. Verified: centre height 2.47 at the three patch craters. Berlin NavCheck 28 routes, 0 problems.
