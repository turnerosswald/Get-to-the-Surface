GTTS – Charge and Limb Fire Animation Pack
=========================================
Files:
  RockChargeFireVisuals.cs        Script; add to root RockGuy GameObject
  blue_energy_ring_24px.png      SpriteRenderer child under each limb Motion parent
  blue_impact_flash_32px.png     SpriteRenderer child of root, not controlled by Animator

1. IMPORT SPRITES
  Drag PNG files into Unity Assets. In each texture Inspector:
    Texture Type = Sprite (2D and UI)
    Sprite Mode = Single
    Filter Mode = Point (no filter)
    Compression = None
    Pixels Per Unit = same as your existing player sprites (e.g. 32)
    Apply

2. BUILD MOTION PARENTS
  For each existing limb (left_arm/right_arm/left_leg/right_leg), create
  an empty GameObject as a sibling. Place it at that limb's world
  position, name it LeftArmMotion, etc. Parent the existing limb sprite
  under this new Motion object, preserving its world position.
  Keep existing sprite animations on the *inner sprite*;
  do NOT keyframe Motion parents in an Animation clip.

3. VFX
  Under each Motion object add a child SpriteRenderer using blue_energy_ring_24px.png.
  Leave the child active, set its local position near the limb tip, and
  assign that SpriteRenderer to the corresponding Limb.blueRing field.
  Under player root, add a child SpriteRenderer with blue_impact_flash_32px.png,
  position at body center, and assign its renderer to Blue Flash.
  Give rings/flash a Sorting Order above limb sprites. Script hides/shows
  the SpriteRenderer enabled property (not its GameObject).

4. COLLIDERS
  Assign the existing root player BoxCollider2D to Body Collider.
  Set Firing Collider Size/Offset in Inspector to outline BODY + HEAD ONLY;
  adjust for your sprite's scale and pivot. The script saves the starting
  collider geometry and restores it after retraction.
  Add any separate arm/leg Collider2Ds to Extra Limb Colliders (OPTIONAL),
  but NOT the BodyCollider itself. Never disable the Rigidbody2D.

5. ANIMATOR
  Create Bool parameters IsCharging and IsFullyCharged.
  Use your existing clips for these states:
    Idle        = rockguy_idle
    ChargeStart = charging animation
    ChargeHold  = charge-end idle loop animation
  Transitions:
    Idle -> ChargeStart: IsCharging=true
    ChargeStart -> ChargeHold: IsFullyCharged=true
    ChargeStart -> Idle: IsCharging=false
    ChargeHold -> Idle: IsCharging=false
  Disable Has Exit Time on all four, and set Transition Duration=0
  for crisp pixel animation. ChargeHold loop ON. The script switches the
  hold only after charging has reached secondsToFullCharge.

6. SCRIPT INSPECTOR
  Add 4 entries to Limbs and drag in the NEW Motion GameObjects.
  Example (directions in LOCAL character axes):
    LeftArmMotion:  risesDuringCharge=true,  shootDirection=(-1, 0.3)
    RightArmMotion: risesDuringCharge=true,  shootDirection=( 1, 0.3)
    LeftLegMotion:  risesDuringCharge=false, shootDirection=(-0.4,-1)
    RightLegMotion: risesDuringCharge=false, shootDirection=( 0.4,-1)
  If only arms shoot, leave leg motion entries out of Limbs.
  Seconds To Full Charge = 1.2; Maximum Arm Rise = 0.25;
  adjust distances in UNITY UNITS to fit your sprite.

7. CONNECT YOUR EXISTING GAMEPLAY (DO NOT DUPLICATE INPUT/PHYSICS)
  Add a field in your existing movement/charging script:
    [SerializeField] private RockChargeFireVisuals fireVisuals;
  Inside the EXISTING code at charge begin:
    fireVisuals.BeginCharge();
  Inside the EXISTING code exactly when release/propulsion occurs:
    fireVisuals.ReleaseAndFire();
  Drag root RockGuy to that reference in the inspector.
  This visual controller does not launch the Rigidbody2D: keep existing
  force/direction code as is.

IMPORTANT
  If existing animation clips keyframe a Motion parent's Transform
  or root BoxCollider2D size/offset, remove those keys; they conflict
  with this runtime controller. If animation clips render full-body
  sprites *including arms* as well as separate animated arms, avoid
  showing both sets of arms simultaneously.
