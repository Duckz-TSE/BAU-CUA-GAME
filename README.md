# Bầu Cua Tôm Cá — Dice Gambling Game

A 3D single-player spin on the classic Vietnamese dice game *Bầu Cua Tôm Cá*, built in Unity.  
Roll the dice, bet on symbols, and climb through increasingly difficult money targets — all from inside a cozy bar.

---

## Gameplay Overview

- **Place markers** on one or more of 6 symbols (Shrimp, Crab, Fish, Rooster, Gourd, Tiger)
- **Roll 3 dice** — each matching symbol pays out $10 × markers placed on it
- **Reach the money target** before your turns run out to advance to the next level
- **Buy charms** at the bar between rounds to boost your odds, add turns, or modify payouts
- **Manage your charm shelf** — sell charms for 50% refund to adapt your strategy

---

## Key Features

| Feature | Details |
|---|---|
| 3D first-person navigation | Walk between the betting table, bar, and charm shelf |
| Charm system | 20+ purchasable charms with unique effects (symbol boosts, payout mods, turn bonuses) |
| Rarity tiers | Common / Uncommon / Rare / Legendary — weighted random shop rolls |
| Odds display panel | Live probability and payout panel, updates with charm effects |
| Day / Night toggle | Smooth lighting and ambient audio transition |
| Settings menu | Audio mixer, camera FOV, day/night — tabbed UI |
| Level progression | Money target scales each level; win bonus tickets for unused turns |
| Skip level mechanic | Beat the target early? Skip the next level for bonus tickets |
| Run reset | Full restart preserves none of the current run's progress |

---

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Look |
| Left Shift | Sprint |
| E | Interact (table / bar / shelf) |
| Left Click | Place marker / Buy charm / Sell charm |
| Right Click | Remove marker |
| ESC | Leave interaction / Open settings |

---

## How to Run (Unity Editor)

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
│   ├── Dice/          — DiceSystem, dice roll logic, charm effects
│   ├── Managers/      — LevelManager, BettingManager, CharmShop, ShelfManager, DayNightManager
│   ├── UI/            — All UI controllers (bar, shelf, settings, odds panel, screens)
│   └── PlayerController.cs — First-person movement, interaction locking
├── Scenes/
│   └── GameScene.unity
├── Prefabs/
├── Audio/
└── Materials/
```

---

## Team

Developed as a course project.

---

## License

This project is for educational purposes.
