# BirdLens · Birdwatching Notebook

[简体中文](README.md)　/　**English**　·　[Downloads and releases](https://github.com/notwasabi/BirdLens/releases)

Fill gaps in your close-up album automatically, or focus on one rare species in your own bird area.

**0.9.0**　·　Windows　·　Steam edition of Birdwatching Notebook, Official-1.6.1

## Quick start

1. From **Releases → Assets**, download the ZIP named for BirdLens, such as `BirdLens-0.9.0.zip`. Skip the generated Source code archives. Exit the game completely and extract the entire ZIP to a separate folder outside the game directory.
2. Run `Install.cmd`. When you see `Installed`, launch the game through Steam. You can upgrade directly and keep your settings.
3. Unlock the in-game camera, enter your own bird area and press **F8** to start. Press **F9** to see missing shots and adjust settings.

| Key | Action |
| :---: | --- |
| **F7** | Preview the frame without taking a photo |
| **F8** | Toggle automatic photography |
| **F9** | Open or close mod settings |

## Focus on one rare bird

Press **F9** and open **智能赶鸟** (Smart Scaring) → **选择目标鸟** (Choose Target). The list shows rare birds first unlocked on this map. The panel shows album completion, chance per roll, occupied capacity, cooldowns and missing requirements.

- **Check conditions**　Leave **自动赶鸟** (Auto Scare) off. For example, a sulphur-crested cockatoo needs five edible plant items. The panel tells you whether to place more or wait for them to become edible.
- **Make room**　Turn on Auto Scare. It runs immediately, even while the panel is open. It keeps the birds needed for your target to appear, such as six small birds for a peregrine falcon.
- **Photograph only your target**　Enable automatic photography too. Turn off Auto Scare to resume filling gaps across all species.

> **Important**　Auto Scare can drive away birds with missing photos. It spares your target, required birds, online visitors and birds that are breeding or tied to a nest. Turn it back on after switching maps or restarting.

With the menu collapsed, the **AUTO** badge shows a camera for automatic photography and a flying bird for Auto Scare. Both icons appear when both features are on. The badge disappears when both are off.

## Photos and pickups

| Option | What it does |
| --- | --- |
| Quick capture | Prioritizes missing shots and allows other birds or partial obstructions |
| Beauty mode | Waits for a single bird fully in frame, favors spread wings in flight and lets you set an obstruction limit |
| Auto pickup | Collects feathers, stars and other drops independently. Both boat tickets and friendship photos stay available for manual pickup |

BirdLens uses the game's camera and departure actions. It preserves existing close-ups and leaves spawn rates and cooldowns unchanged. Making room cannot guarantee an arrival time.

## Restore and troubleshoot

- **Game not found**　Run `FindGame.cmd` to check the path or drag the game folder onto `Install.cmd`.
- **Uninstall or update the game**　Exit and run `Restore.cmd`. The installer backs up and patches `Assembly-CSharp.dll`, so keep the extracted folder. Restoring preserves photos and local settings.
- **Unsupported version or damaged backup**　Back up other mods before verifying game files in Steam. Never copy an older game assembly over a newer one.
