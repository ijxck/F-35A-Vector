<div align="center">

![AI Disclosure and Credits](https://img.shields.io/badge/AI_DISCLOSURE_%26_CREDITS-PLEASE_READ-red?style=for-the-badge) [![License](https://img.shields.io/badge/LICENSE-FREEWARE-blue?style=for-the-badge)](./LICENSE)

</div>

> [!CAUTION]
> **This mod was made with AI.** Please read this before installing.
>
> All programming was done by OpenAI's 6.3 Astra and Anthropic's 5.6 Sonnet. Animation and model cleanup were done by hand with AI guidance in Blender.
>
> - **F-35A model:** [F-35A Lightning II on Sketchfab](https://sketchfab.com/3d-models/f-35a-lightning-ii-8f7f6386f242492caccbf0e9aee4d023), originating from War Thunder
> - **Drone spawn and AI calls:** follow GrabowMar's WingCommand (MIT)
> - **Head Tester:** DIA | Adrian
> - **Thank you to anyone else who gave feedback on this mod**
>
> If there are any concerns regarding AI usage or the model, do feel free to reach out (**@devious_smexy** on Discord, always open for discussion). I understand if you choose not to use this mod because of how AI was used or the model. Unfortunately my hands are tied, as I do not have the time to learn coding, Unity and Blender to make mods. I hope you can understand that this mod was still made with human creative direction, tried my best to make this not slop, but of course you are entitled to your own opinion.

<div align="center">

### F-35A Vector

**v1.0.0**

*Canonically upgraded to dominate the battlefield of the 2080s*

</div>

---

<h3 align="center"><img src="https://img.shields.io/badge/HIGHLIGHTS-WHAT%20YOU%20GET-blue?style=for-the-badge" alt="Highlights"></h3>

| | |
|---|---|
| **Bring your own flight** | Launch four loyal wingman drones that strike, jam and help shield you. |
| **Burn missiles down** | A nose laser destroys incoming threats. |
| **See through your jet** | A night vision or thermal window looks past your own airframe. |
| **Fly a modern cockpit** | Run the panoramic display as a touchscreen. |

---

<h3 align="center"><img src="https://img.shields.io/badge/REQUIREMENTS-BEFORE%20YOU%20START-orange?style=for-the-badge" alt="Requirements"></h3>

- Nuclear Option with **BepInEx**
- **.NET SDK** (the installer builds the mod on your PC)

> [!WARNING]
> Compatibility with other mods hasn't been tested. If any issues arise, please send me `BepInEx\LogOutput.log` and `Player.log`.

---

<h3 align="center"><img src="https://img.shields.io/badge/INSTALLATION-SETUP%20GUIDE-green?style=for-the-badge" alt="Installation"></h3>

#### ![From releases](https://img.shields.io/badge/FROM_RELEASES-green?style=for-the-badge)

1. Download the listed files.
2. Put them into `\Steam\steamapps\common\Nuclear Option\BepInEx\plugins`.

> [!IMPORTANT]
> Unzip the liveries folder **before** putting it into `plugins`.

For manual installation problems, send `build.log`.

#### ![From source](https://img.shields.io/badge/FROM_SOURCE-green?style=for-the-badge)

1. Close the game.
2. Extract the whole ZIP.
3. Run `Install.cmd`.

The installer assumes the default Steam folder:
`C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option`

#### ![From mod manager](https://img.shields.io/badge/MOD_MANAGER_%28TBA%29-green?style=for-the-badge)

*TBA*

#### ![Uninstall](https://img.shields.io/badge/UNINSTALL-6e7681?style=for-the-badge)

Delete `F35A.Vector.dll` and `F35A.Wingman.dll` from `BepInEx\plugins`. Whether you delete the liveries folder is up to you.

---

<h3 align="center"><img src="https://img.shields.io/badge/CONTROLS-KEYBINDS-8a2be2?style=for-the-badge" alt="Controls"></h3>

Flight, weapons, gear and canopy use your normal game bindings. All keys below can be rebound in the config files.

#### ![Defence and sensors](https://img.shields.io/badge/DEFENCE_AND_SENSORS-8a2be2?style=for-the-badge)

| Key | Action | Default at spawn |
|:---:|---|:---:|
| <kbd>/</kbd> | Cycle ASQ-239 electronic warfare: Off / Auto / Max | Auto |
| <kbd>\\</kbd> | Laser defence (DIRCM) on/off | On |
| <kbd>;</kbd> | Automatic flares on/off | On |
| <kbd>Home</kbd> | Manual DIRCM mode (press again for Auto) | |
| <kbd>End</kbd> | Engage selected target with DIRCM | |

#### ![Cockpit](https://img.shields.io/badge/COCKPIT-8a2be2?style=for-the-badge)

| Key | Action | Default at spawn |
|:---:|---|:---:|
| <kbd>[</kbd> | Helmet missile overlay on/off (cockpit view) | On |
| <kbd>]</kbd> | Cycle see-through view: Off / Night vision / Thermal (cockpit view) | Off |
| <kbd>Right Ctrl</kbd> + Click | Interact with MFD | |

#### ![Wingmen and airframe](https://img.shields.io/badge/WINGMEN_AND_AIRFRAME-8a2be2?style=for-the-badge)

| Key | Action |
|:---:|---|
| <kbd>.</kbd> | Launch a wingman drone (above 60 m) |
| <kbd>,</kbd> | Send drones at your selected target, or recall them |
| <kbd>L</kbd> | Deploy / retract tailhook |

---

<h3 align="center"><img src="https://img.shields.io/badge/FEATURES-FULL%20LIST-008080?style=for-the-badge" alt="Features"></h3>

<details open>
<summary><b>Airframe and visuals</b></summary>

- F-35A exterior with a detailed pilot, animated canopy, gear, bay doors, control surfaces and nose wheel steering
- USAF Gray and Aggressor liveries (livery templates included with source)
- Custom name, icon and damage

</details>

<details open>
<summary><b>Cockpit and sensors</b></summary>

- Panoramic touchscreen display with startup sequence, standby flight display, engine and damage status, situation display, threat scope, wingman page and targeting camera
- Helmet threat overlay with time to impact and off-screen arrows
- AN/AAQ-37 DAS style see-through window with night vision and white-hot thermal
- Very hard to detect on radar in stealth configuration, though a strong enough radar still can
- APG-85 radar (150 km against the reference target)

</details>

<details open>
<summary><b>Defence</b></summary>

- AN/ASQ-239X electronic warfare: automatically jams radar-guided missiles (ARH and SARH) and hostile radars on land, sea and air. Auto handles up to 4 sources; Max handles up to 8 and also jams radars that haven't detected you yet
- DIRCM laser, inspired by Northrop Grumman's ThNDR, that destroys incoming missiles out to 5 km. It takes about 2 seconds of beam time per missile and drains the capacitor (not fitted to real F-35s)
- 128 flares with automatic release against infrared missiles
- Efficient electronics: capacitor drain reduced by 50%

</details>

<details open>
<summary><b>Weapons and performance</b></summary>

- Internal bays with separate left and right loadout slots, plus wing and wingtip stations
- 25mm internal gun
- F-135X engine, a combination of GE's XA102 and PW's XA103
- Emergency deployable tailhook
- Manual DIRCM can be used offensively, although it's only rated to destroy munitions
   > While DIRCM is in manual mode, it will not automatically engage or swap targets.

</details>

<details open>
<summary><b>Loyal wingmen</b></summary>

- CCA-style drones using the Q-4: four per spawn, launched in the order strike, EW, strike, EW
- Strike drones carry air or ground weapons; EW drones jam missiles and radars
- Strike drones can sacrifice themselves to intercept a missile
- Drones can defend you from incoming missiles and attack nearby enemies if you are shot down or eject

</details>

---

<h3 align="center"><img src="https://img.shields.io/badge/CONFIGURATION-SETTINGS-d4a017?style=for-the-badge" alt="Configuration"></h3>

Settings are in `BepInEx\config`:

| File | Covers |
|---|---|
| `vector2080.fs12.cfg` | Aircraft, keys, display (including metric units) and damage |
| `vector2080.wingman.cfg` | Drones |

---
