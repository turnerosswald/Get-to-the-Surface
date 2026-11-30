# GTS Climb – setup and overview (v13, turner-new-level-lava branch)

## Setup
1. Open the project in Unity 6000.6.2f1.
2. A dialog appears the first time, and again whenever the builders are updated: **"Build them now?"** or
   **"Rebuild ... now?"** Click **Build now**. If you miss it, use
   **GTS > Build Everything (Title + Climb + Rocket)** in the top menu bar.
3. That creates `Assets/Scenes/TitleScreen.unity`, `FullClimb.unity` and `RocketEscape.unity`. Open
   **TitleScreen** and press Play.

**No GTS menu?** The scripts didn't compile. Check the Console (Window > General > Console) and send over the red errors.

## What's new in v13

- **Cave, magma and ice walls now hug the art.** The colour trace for the Caverns was picking the wall's two main greys as "open cave", so the barrier sat deep inside the rock and the rock guy sank into the overhangs. Overhangs are now followed exactly. Upward-facing parts are still sloped to 45° so there are no hidden shelves. Where two layers meet, a 45° ramp stays so there's no invisible ledge in the ceiling art. The ice cave's dark frozen rim now counts as wall. Five ledges near the walls were nudged in to fit, and the route still checks out (110/110 reachable).
- **Music.** `GtsMusic` (creates itself, survives scene loads) loops the theme on the title screen and through the climb. When the ending starts it fades the theme and plays the outro, which carries on into the end screen. There's a new **Music** volume slider (Esc > Settings), and the settings page now scrolls if it runs out of room.
  - `Resources/Music/GTTS_Theme_Loop.ogg`: the theme, mastered (see below), exactly 32 bars and gapless.
  - `Resources/Music/GTTS_Outro.ogg`: the outro as delivered. It was clipping and about 5 dB louder than everything else, so it has been level-matched and de-clipped, with the DC offset removed.
  - `Editor/GTS/GtsMusicImport.cs` sets both to Streaming / Vorbis automatically.
- **Theme, lofi version** (`ArtSource~/audio/`). Two steps:
  1. `quantize_theme.py` puts the original on its 60 BPM grid. The chords were up to ±110 ms off the beat. At 1:49 the export also has ~0.43 s of dead air after a fast run, so everything after it landed half a beat late. That gap is cut, and the chords and the triplet/half-beat notes are snapped to the grid, time-stretched without changing pitch. That leaves exactly 32 bars (128 s).
  2. `lofi_theme.py` adds the lofi treatment: a warm, dark tone, tape wow and flutter centred on the grid, tape saturation with a little sampler grit, and a boom-bap beat with triplet swing (to match the theme's own triplets) and a soft sidechain pump. The beat drops in bar 2. It finishes with vinyl hiss and crackle and a room reverb. Every step wraps around the loop, so it's gapless, and loudness is -16 LUFS.
  
  The cleaner, non-lofi master is still in `master_theme.py`.

## What's new in v12

- **Locked first run.** Until a player beats the game once, every death sends them to the bottom of the Core and assists use their defaults. Comfort options stay open: aim help, screen shake, control hints and volume. Winning unlocks checkpoints (last ledge or start of layer) and every assist. To test either state, use the `GTS > Relock First Run` / `GTS > Unlock Assists` menu items.
- **Player stats.** Every run is saved locally to `gts_runs.json` in Unity's persistentDataPath. It records time, falls, deaths, memories found, best height, biggest fall, finished or not, and whether the first-run rules were on. See it under Esc > "Your runs".
- **Optional online tracking (Supabase).** When a run ends, `RunUploader` can send one row per run. It is off until you add `Assets/Resources/SupabaseConfig.json`. See `SUPABASE_SETUP.md`.
- **Crisp text.** All text uses the OS font (Segoe UI on Windows) at whole-pixel positions. Builds use native-resolution fullscreen windowed mode. In the editor, set the Game view Scale to 1x.
- **Top-right stack.** Dialogue, thoughts and memories, then death cards, banners and toasts, stack in one column in the top-right corner, so nothing overlaps.
- **Magma/cave walls.** The east wall now follows the art, so the player stays inside. The player uses continuous collision, and side edges are thicker, so fast pulls no longer tunnel through.
- **v11:** text no longer blurs, HUD and dialogue are bigger, and the arms pull returns to 10 (four limbs 15).

## What's new in v10
- **Nothing over the middle of the screen.** Top-left: small two-line stats. Top-centre: dialogue - the closest
  speaker and the rock's thought in one strip, with a small marker over whoever is talking. Top-right: region
  names, death reason + tip, notes. Bottom-left: tutorial tip. Bottom-centre: the "Enter" prompt and a thin
  control line. All text is smaller. (The terminal/tablet reader still opens in the middle - you asked for it.)
- **Deaths are quieter:** a soft darken instead of a black screen, fewer shards, a little puff when you re-form;
  lava drips and their warning glow sit back in the scenery.
- **Aim dots** have a dark halo, so they read against the bright sky.
- **Black hole finale, take two:** the camera turns to the whole Earth, something wakes in its core, and the black
  hole grows from the centre outward until it has eaten the planet (the crust caves in, debris spirals in, the
  surface reddens), then a flash and the accretion disk flares out while the rocket burns away. The starfield now
  covers the whole view.
- "Esc = settings" in the rocket scene moved to the top-right (it overlapped the timer).

## What's new in v9
- **Throw strength.** Arms pull a bit softer (cap 8.5, was 10); all four limbs is back to x1.5 (12.75) and keeps
  the swinging charge, so a well-timed all-four throw beats the double arm throw.
- **Dialogue.** Speech and thought bubbles are now drawn with the same font as the HUD (crisp in a window or
  fullscreen), and they never overlap: the rock's thoughts wait until nobody nearby is mid-sentence, NPCs wait
  until his thought is done, and any two bubbles that would touch are stacked.
- **Slopes.** Standing on a slanted ledge now counts as ground (you can throw from it), and gentle slopes grip
  instead of sliding. Only slopes steeper than ~35 degrees, or icy ledges, slide (`RockBody.slopeGripNormalY`).
- **Story.** A black hole is eating the stars. Dr. Marrow's one-seat ship only opens for the rock's magnet - he's the
  "chosen one". His family carried him to the top, made him open the hatch, then threw him off the edge of the sky.
  Marrow locked the ship from her lab; they waited by the hatch until the air ran out. Told through his thoughts,
  the NPCs (Flint, Gale, Marrow's full account), the rune tablet, the lab terminal log, and the ending walk.
- **Thin air.** Above the middle of the Atmosphere the air runs out over ~40 s (frosty breath puffs, faster and
  bigger, blue flicker - no meter). Drop back below to breathe. (`Breath.thinAirAboveY`.)
- **The finale.** After the debris run, the camera pulls back, a black hole opens beside the Earth and swallows it
  (it spirals in, stretches, reddens, sheds debris, and vanishes in a flash) while the rocket burns away.
  (`BlackHoleEnding`, art from `ArtSource~/blackhole_art.py`.)
- **Fix:** the lab terminal and the rune glow were missing their frames since v6 (the sprites weren't in their own
  folders). They're in `Interact/Terminal/` and `Interact/Runes/` now.

## What's new in v8
- **Second arm throw = stored power.** Charge and throw the arms as usual. In the air, a *tap* of Space throws them
  again instantly with the same charge as the first throw (aimed at the mouse). (`Movement.quickThrowReady`,
  `LastCharge`.)
- **All four limbs is the skill throw.** Its charge swings up and down (`fourLimbSwingTime`), so you have to let go
  at the top; the pull bonus is now x1.3 (was x1.5). Still one per jump, and you still roll without legs.
- **Harder spacing.** ~20% fewer ledges, wider gaps (the layout check assumes one strong pull plus part of the
  quick second throw), the Atmosphere zig-zag is spread out, and ~1 in 4 rock ledges is now slanted
  (pixel-sheared art + a sloped collider). Ledges also get small details: crystals, moss, kelp, flowers, embers, snow.
- **Memories are thoughts, not cutscenes.** No more story cards or shards. When you finish talking to someone, the
  rock remembers something (a blue thought bubble over his head). Seven memories; Dr. Marrow tells you the rest of
  the story outright.
- **The ending plays in the world.** Landing on the launch pad takes control away: the rock waddles past his frozen
  mom, sister and dad (a thought for each), Flint says his piece, the rock thinks his last line (it changes if
  you remembered all seven), climbs into the rocket and it launches. (`EndingCutscene`, `PlayerThoughts`.)
- **The end card** stats are now two lines that fit any screen.

## What's new in v7
- **Story.** Dr. Marrow built a one-seat rocket keyed to *you*; your family wanted the seat, pushed you down
  the sinkhole and went up to take it. Told through: intro cards when the climb starts (`ClimbGame.introCards`),
  NPC lines (Flint is now your younger brother, who didn't push but didn't stop it; Marrow, Gale, Shell,
  Pebble and others saw the family pass), seven **memory shards** (one per layer, mostly just off the fastest
  route; touch to remember), and the top of the world: your family frozen beside the rocket that wouldn't start
  for them (Enter to look at each). Ending cards change if you found all seven memories, and so does the last
  line of the rocket scene.
- **Throws per jump.** Arms (1): 2 throws per jump by default - one from the ledge, one more in the air.
  All four (2): ONE big throw (1.5x the pull), and only as the first throw of a jump. Refills when you land
  with your limbs home; unlimited underwater. The HUD shows what's left, and a denied throw says why.
  Settings > *Arm throws per jump* (1 / 2 / 3 / unlimited).
- **Easier learning curve.** Every ledge is now reachable with the arms alone (layout check uses the arms' cap);
  the four-limb throw is for shortcuts. Less thinning in the middle layers. Every death shows why it happened
  and what to do about it (and points to the assists after a few repeats). Three new helper NPCs give practical
  tips where new things appear: Ash (throws, lava walls), Tuff (the lava lake, spurts, sinking rafts),
  Quartz (faint clouds, wind, lighter gravity).
- **The Atmosphere** is a readable zig-zag of wide clouds with side alternatives, gentler wind, storm clouds
  that stay solid longer, slower drifting clouds, and gravity that gets *lighter* above the surface again
  (1.0 at the ground -> 0.7 at the pad). The hidden route is still faint from the ground, but lights up from
  further away.
- **Cold.** In the Ice the rock frosts over and shivers when it stands still (cosmetic, like the heat in the Core).
- **Settings** toggles are now Off / On buttons.

## What's new in v6
- **Arms vs all four:** the pull is capped for the arms (`maxAddedVelocity` 10), and all four limbs multiply it
  by 1.5 *after* the cap (up to 15), so throwing the legs always goes noticeably further.
- **Lava kills (and you melt):** the Core's side walls are lava columns, the pools either side of the spawn
  boulders, the lava lake (when you fall into it - you can still rise up through it from the Core to the rafts),
  drips from the crust (`LavaDripper`, they glow before dropping) and blobs flung out of the lake. A lava
  death is a melt: the rock sags into a glowing puddle. In the Core and Magma Caves the rock also slowly heats
  up (orange glow, molten drips, a slight sag), faster while standing still.
- **Spawn:** you start on the boulder pile at the very bottom (the rocks with the lava trickle), which has its own
  traced `PolygonCollider2D`. The old floor that stretched over the lava is gone.
- **Fewer, more varied platforms:** the Core has six ledges plus the lake rafts (gravity is very light there),
  the other layers were thinned by ~35-40% (an automatic check keeps every ledge reachable), and widths vary
  from tiny footholds to long shelves within each layer.
- **NPCs:** five new annoying elementals (Chip, Gravelle, Mica, Rubble, Slate; Chip and Gravelle show up twice)
  stand on the fastest route up, talk from further away and shout after you when you leave. Everyone hints at
  the secret rocket. **Enter** next to an NPC makes them say something new (including lines you only get by asking).
- **Interactables (Enter):** in the Ruins an old lever slides a stone bridge out of the east wall, and the
  carved panel on the back wall can be read. In the lab, Dr. Marrow's terminal shows the rocket blueprint and
  her notes, and a big button turns on a low-gravity damper for 10 seconds.

## Controls (v5: two-step magnetic propulsion, like the original)
The rock only moves with magnetic propulsion. WASD does nothing.

| Input | What it does |
|---|---|
| **1** / **2** | Choose what to throw: both arms (1) or all four limbs (2). All four pulls 1.5x harder, but with no legs the rock's round underside **rolls**, and it can roll right off a ledge. |
| Hold **Space** + **Mouse** | Charge and aim. Release to **throw** the limbs. A longer charge throws them farther. |
| **Space** again (limbs out) | **Magnet**: one velocity boost toward where the limbs are *right now*, then they come back. You choose the moment. |
| **R** / **right-click** (limbs out) | Take the limbs back with **no** boost. |
| Right-click while charging | Cancel the charge. |
| **Esc** | Settings, assists and "How to play" (pauses). |
| **S** / **E** / **H** | Look down / skip dialogue / hide HUD. |

Thrown limbs are little rocks with colliders: they land on ledges, slide down walls and fall. The pull is
`average offset x magneticStrengthPerUnit` (x1.5 for four limbs), clamped, the same maths as Movement.cs.
Limbs come home by themselves (no boost) if they go out of magnet range (`magnetRange`, 11 units) or stay out
longer than `maxTimeOut` (4.5 s). `autoPull` (off) brings back the v3/v4 automatic pull.

In the air you get **1 throw** by default (refills on landing). Underwater you can throw as often as you like.

## Hazards (v5)
- **Spiked ledges** (Magma Caves): the stalactite teeth under these ledges kill you, so you can't pass up through them.
- **Icicles** (Ice): a falling icicle kills you.
- **Drowning** (Sunken City): there's no timer on screen. The rock lets out bubbles, more and bigger as its air
  runs out, then flickers blue and gasps out big bursts. About 13 s of air; surfacing or swimming through a
  bubble vent refills it.
- After a death you come back on the **last ledge you stood still on**, or the **start of the layer**
  (Settings > After a death). Falls are still just falls.

## Level structure (v5)
- **Start in the Core.** The game starts at the very bottom of the background strip, inside the molten layers.
  The dark boulders at the bottom are the floor of the whole game. If you fall from anywhere, this is where you
  end up. There are no checkpoints.
- **The Core is the tutorial.** It has wide ledges in a gentle staircase, some placed on the crests of the dark
  crust lines in the art, plus on-screen tips for the first launches. After that come basalt rafts across the lava
  lake (two of them sink while you stand on them), then the Magma Caves.
- **No plateaus.** The wide floors between layers (cavern pool, ruins pool and bridge, sea floor, sunken
  bridge deck) are gone. Only the Surface has a real flat ground, and it's a decoy: landing there shows
  "CONGRATULATIONS! You made it to the Surface" and there's a sign. The ledges above (the route to the rocket)
  are faint until you get close (`FaintReveal`).
- **Barriers.** The only barriers are the platforms, the Surface ground, and one side barrier on each side.
  The side barriers are now traced automatically from the wall colours of the art (`ArtSource~/side_trace.py`)
  and limited to 45-degree slopes, so they hug the drawn walls but never form a shelf between layers. Steep
  parts of a side barrier don't count as ground: you slide off them.
- **Platforms.** Each ledge is baked into its own sprite (`ArtSource~/bake_platforms.py`): irregular underside,
  colours pulled toward the background behind it, and a small contact shadow. Every platform is one-way (you can pass up through it from below) except the Core floor.
  Crumbling and sinking platforms only react once you've landed on them. Passing up through them does nothing.
- **Difficulty curve.** Platforms get narrower as you climb (about 70 px down to about 34 px). Hazards are
  introduced one layer at a time: sinking rafts, then crumbling rock and waterfall currents, then moving
  platforms, then ice and icicles, then wind and blinking storm clouds.
- **Gravity.** It's 0.45x at the bottom of the Core and 1.0x at the surface, because inside a planet gravity
  grows with distance from the centre. This is set in `RockBody` (`depthGravity`, `coreGravity`).

## Settings (Esc)
- **Volume:** master, sound effects and ambience.
- **Aim help:** Off, Aim line, Full arc, or Auto (the default). Full arc shows the predicted flight path, worked
  out with Movement.cs's own numbers. Auto shows the full arc in the first layers and only the aim line higher up.
- **Air launches:** 0, 1 (default), 2 or Unlimited.
- **Charge speed:** Slow, Normal or Fast.
- **Game speed:** 100%, 85% or 70%.
- **After a death:** Last ledge (default) or Start of layer.
- **Thrown limbs stick to rock:** off by default (original behaviour). On = limbs stick to the first rock they touch.
- **Screen shake** and **control hints** can each be turned off.

All settings are saved in PlayerPrefs.

## The new rock guy
`Sprites/rock_guy` gets cut up by `ArtSource~/rockguy.py` into these folders under `Art/Rock/`:
- **Idle:** the idle sheet.
- **Charge:** the charge sheet. Frames 2–9 play as the charge builds, and 10–19 loop once it's full.
- **Handless:** idle frames with the floating hands removed, shown while the hands are out.
- **Limbless:** idle frames with the hands and feet removed, shown while all four limbs are out.
- **Parts:** the separate hand and foot sprites that Movement.cs throws. `_Thrown` is the version shown in flight:
  stone colours with a cyan magnet rim, drawn at 1.4x, spinning and leaving a short afterimage trail. Each limb
  that's out also gets a pulsing blue magnet circle (`CharFX/LimbHalo`), so two circles means arms and four means
  all limbs.

The builder puts the player together from these pieces and also saves it as
`Assets/GTS Climb/Rock Guy (player).prefab`. The old `rock man/Rock Elemental.prefab` isn't used anymore.

**Every NPC is now an elemental on the same model.** They use the rock guy's idle animation, with their own
stone and glow colours, crack patterns and apparel (`ArtSource~/elementals2.py`):
- Cinder: fire hair.
- Pip: amethyst crystals.
- Flint: headband and chipped head. Later he wears a red scarf and a bandage.
- The Archivist: crown and long beard.
- Sir Flopsworth: top hat, monocle and bow tie.
- Old Shell: shell backpack, seaweed hair and barnacles.
- Pebble: flower.
- Dr. Marrow: lab coat and goggles.
- Pilot Gale: aviator cap, goggles and streaming scarf.

## Changes to the team's scripts
- **`Movement.cs`:** added `chargeControls`, ticked by default: hold Space to charge and aim, release to throw,
  then Space again to fire the magnet or R to take the limbs back. Untick it to get the original 1/2/R + Space controls back. The throw and pull
  maths themselves are unchanged. Also added events and read-only getters for the effects and the aim preview.
- **`ShipHealth.cs`:** added `IsDead` and `Health01`.

## Removed and replaced
- **`ChargeJump`** (WASD walking/jumping) is replaced by **`RockBody`**, which only handles physics: ground
  detection, ice, water and air-launch counting.
- Campfire checkpoints, the lava hazard and the level-boundary walls were removed. `ClimbCheckpoint`,
  `ClimbHazard`, `ClimbBanner`, `ChargeJump` and `LavaSplashes` are left as empty stubs so copying over an older
  version doesn't break anything. They're safe to delete.
- The HUD (v5) is smaller and calmer: plain text with a thin outline on a translucent panel, scaled to the
  screen, wrapping instead of running off the edge. Tips are one step at a time.

## Editing the level
The level layout is in `Editor/GTS/ClimbLayoutData.cs`, in background pixels (480 x 3600, y pointing down).
After editing it, run **GTS > Build Full Climb**. NPC dialogue is in `Scripts/Climb/NpcLore.cs`. The Python that
draws all the art is in `ArtSource~/`. The file paths at the top of each script point to the folder I worked in,
so update them before running.
