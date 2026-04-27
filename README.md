# Bau Cua Tom Ca -- Dice Gambling Game

A 3D single-player spin on the classic Vietnamese dice game *Bau Cua Tom Ca*, built in Unity.  
Roll the dice, bet on symbols, and climb through increasingly difficult money targets -- all from inside a cozy bar.

---

## Gameplay Overview

- **Place markers** on one or more of 6 symbols (Shrimp, Crab, Fish, Rooster, Gourd, Tiger)
- **Roll 3 dice** -- each matching symbol pays out $10 x markers placed on it
- **Reach the money target** before your turns run out to advance to the next level
- **Buy charms** at the bar between rounds to boost your odds, add turns, or modify payouts
- **Manage your charm shelf** -- sell charms for a 50% refund to adapt your strategy

---

## Key Features

| Feature | Details |
|---|---|
| 3D third-person navigation | Walk between the betting table, bar, and charm shelf |
| Charm system | 20+ purchasable charms with unique effects (symbol boosts, payout mods, turn bonuses) |
| Rarity tiers | Common / Uncommon / Rare / Legendary -- weighted random shop rolls |
| Odds display panel | Live probability and payout panel, updates with charm effects |
| Day / Night toggle | Smooth lighting and ambient audio transition |
| Settings menu | Audio mixer, camera FOV, day/night -- tabbed UI |
| Level progression | Money target scales each level; win bonus tickets for unused turns |
| Skip level mechanic | Beat the target early? Skip the next level for bonus tickets |
| Run reset | Full restart resets all progress, money, and charms |

---

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Look |
| Left Shift | Sprint |
| Left Ctrl / C | Crouch |
| Space | Jump |
| E | Interact (table / bar / shelf) |
| Left Click | Place marker / Buy charm |
| Right Click | Remove marker |
| ESC | Pause / Leave interaction |

---

## Technical Features

### Audio
- Looping background music routed through an AudioMixer with Master, Music, and SFX channels
- Spatial sound effects for every player action: footsteps, jump, bowl shake, dice roll, and charm flip
- Rising-pitch per-mark popup sounds on win reveal using a dedicated AudioSource
- Day and night ambience tracks that crossfade when the lighting shifts
- UI feedback sounds on every button press

### VFX
- Impact particle burst on each matching die at reveal
- Floating `+$X` 3D text rising and fading above each winning mark spot
- Burst particles on betting buttons as marks are counted
- Screen shake scaled to win size
- Dice glow pulse on winning dice
- Tiered combo text (NICE / SWEET / AMAZING / JACKPOT) with pop-in scale animation
- Dice Slerp-rotate to the charm-altered face when a charm activates

### UI
- World-space betting table UI with 3D gold cube markers that physically drop onto the table
- Charm shop tooltip showing name, rarity, effect, duration, and ticket cost
- Live odds panel showing each symbol's real-time hit probability and effective payout, color-coded by charm influence
- HUD: money, turns remaining, target, and active charm list
- Win and Lose screens with round stats and ticket breakdown
- Pause menu with Resume, Settings, and Quit
- Three-tab Settings: Audio (volume sliders), Camera (FOV), Graphics (day/night)
- Start menu with mouse-tracking camera sway and fade-to-black transition

### Animations
- Hand-authored Animator clips for bowl shake and dome lift
- Dice face Slerp rotation for charm-triggered face flips
- Mixamo character animations (walk, run, crouch, jump) driven by CharacterController velocity
- Player animator forces idle when seated at the table, bar, or shelf

### Shaders and Materials
- Six custom Unlit/Texture materials on the dice, one per animal symbol
- Charm objects use MaterialPropertyBlock for per-instance hover tint without allocating new materials
- Purchased charms blend to a desaturated color to signal unavailability while keeping visual identity
- Day/night system blends directional light color, intensity, ambient light, and fog density at runtime

### Lighting
- Directional light color, intensity, and angle lerp between day and night presets via DayNightManager
- Ambient light and fog settings change alongside the directional light for full scene coherence
- Post-processing Global Volume for additional polish
- Street lights placed in the environment as point lights to guide the player at night

---

## How to Run

**Play in browser**  
[itch.io link -- coming soon]

**Run in Unity Editor**  
1. Clone this repository  
2. Open in **Unity 2022.3 LTS** or later  
3. Open `Assets/Scenes/GameScene.unity`  
4. Press **Play**

> No additional packages required beyond what is listed in `Packages/manifest.json`.

---

## Project Structure

```
Assets/
├── Scripts/
│   ├── Dice/             -- DiceSystem, weighted roll logic, charm trigger system
│   ├── Managers/         -- LevelManager, BettingManager, AudioManager,
│   │                        CharmShop, ShelfManager, DayNightManager
│   ├── UI/               -- All UI controllers: bar, shelf, settings, odds panel,
│   │                        pause menu, win/lose screens, betting buttons
│   ├── PlayerController.cs        -- Third-person movement, camera, interaction locking
│   ├── DealerManager.cs           -- Full game loop coroutine, charm trigger order
│   ├── BowlAnimator.cs            -- Animator-driven bowl shake and dome lift
│   ├── DiceVisualController.cs    -- Dice reveal, pre-charm face, Slerp flip
│   ├── DiceJuiceEffects.cs        -- Win effects: particles, floating text, combo text
│   ├── MoneyEffectUI.cs           -- Screen-space +$ rising text
│   └── PlayerAnimatorController.cs -- Bridges CharacterController to Animator
├── Scenes/
│   └── GameScene.unity
├── Prefabs/
│   └── Dice/
├── Textures/
│   └── Symbols/          -- 6 animal symbol textures
├── Materials/
│   └── Dice/             -- 6 Unlit/Texture materials, one per symbol
└── Audio/
```

---

## Team

Developed as a course project.

---

## License

This project is for educational purposes.
