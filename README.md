## AI Disclosure
![AI Assisted](https://img.shields.io/badge/AI--assisted-Claude%20%2B%20ChatGPT-8A63D2)

This mod was developed with help from AI (Anthropic's Claude and OpenAI's ChatGPT), 
including C# code and feature implementation. Feature direction 
and design choices were made by the mod author. The model and animations were done in Blender with AI assistance. 

You have been warned, if you do not support AI use in this way you are entitled to not interact with this work 

# F-35A: Early Access (v0.57.2)

The F-35A Vector is a stealth fighter that never has to fight alone. Launch up to four loyal wingman drones to strike targets and jam threats. A nose laser burns down incoming missiles, the panoramic touchscreen puts the battle at your fingertips, and night vision and thermal let you see through your own airframe. When hit, its skin tears and whole sections break away.

## Controls

| Key | Action | Default at spawn |
|---|---|---|
| `/` | Cycle ASQ-239 electronic warfare: Off / Auto / Max | Auto |
| `\` | Laser defence (DIRCM) on/off | On |
| `;` | Automatic flares on/off | On |
| `[` | Helmet missile overlay on/off (cockpit view) | On |
| `]` | Cycle see-through view: Off / Night vision / Thermal (cockpit view) | Off |
| `'` | Cycle thermal palette: White hot / Black hot / Ironbow (thermal view) | White hot |
| `=` | Cycle see-through zoom: x1 / x2 / x4 (see-through view) | x1 |
| `-` | Switch see-through window size: Normal / Large (see-through view) | Normal |
| `0` | Thermal target boxes on/off (thermal view) | On |
| `Right Ctrl` (hold) + left click | Use the cockpit touchscreen; also skips its startup sequence | |
| `.` | Launch a wingman drone (above 60 m) | |
| `,` | Send drones at your selected target, or recall them | |

Flight, weapons, gear and canopy use your normal game bindings. All keys above can be rebound in the config files.

## Features

**Airframe and visuals**
- F-35A exterior with animated canopy, gear, bay doors, control surfaces and nose wheel steering
- USAF Gray and Aggressor liveries
- Formation strip lights (lit with gear down)
- Custom name, icon and damage diagram

**Cockpit and sensors**
- Panoramic touchscreen display with startup sequence, standby flight display, engine and damage status, situation display, threat scope, wingman page and targeting camera
- Helmet threat overlay with time to impact and off-screen arrows 
- Night vision and white-hot thermal see-through window
- APG-85 radar (150 km against the reference target)

**Defence**
- ASQ-239 electronic warfare against radars and radar-guided missiles
- THnDR System: Nose-mounted laser that destroys incoming missiles (DIRCM)
- 128 flares with automatic release against infrared missiles
- Stronger, more power-efficient radar jammer

**Weapons and performance**
- Internal bays with separate left and right loadout slots, plus wing and wingtip stations
- Internal 25mm gun

**Loyal wingmen**
- Four drones per spawn, launched in the order strike, EW, strike, EW
- Strike drones carry air or ground weapons; EW drones jam missiles and radars
- Drones can defend you from incoming missiles and attack nearby enemies if you are shot down or eject

**Damage model**
- Torn skin, breakaway wing, tail and gear sections, and exploding debris
- Damage can jam control surfaces and degrade thrust, radar, DIRCM and the helmet overlay

## Requirements

- Nuclear Option with BepInEx
- .NET SDK (the installer builds the mod on your PC) *only if your using the installer from the source files

**Optional**
- [Mercator Family](https://github.com/jptecr2314/Mercator-Family), for air to air refueling (untested btw)
- [ErogeWeaponPack](https://github.com/MarineRaider01/Eroge-s-Missile-Pack/releases), for extra internal bay racks made compatible

## Installation

To be updated before launch.

**Uninstall:** delete `F35A.Vector.dll` and `F35A.Wingman.dll` from `BepInEx\plugins`.

## Configuration
Press f1 and find this mod in the settings menu.

Settings are in `BepInEx\config`:
- `vector2080.fs12.cfg`: aircraft, keys, display (including metric units) and damage
- `vector2080.wingman.cfg`: drones

## Early access notes

- Untested in multiplayer, don't think it'll work.
- Some display labels are decorative, and a few warning lamps only light during TEST.
- When reporting a bug, attach `BepInEx\LogOutput.log` and `Player.log`, plus `build.log` for install problems.

*If there are any issues or bugs please reach out to me 

## Source Code

![Source Code](https://img.shields.io/badge/Source%20code-After%20early%20access-8A63D2)

The source code for this mod will be released when the mod 
exits early access, right now it's a bit unstable and constantly changing. The DLL's should run fine though.

## Credits

- Drone spawn and AI calls follow GrabowMar's WingCommand (MIT)
- Refuelling support works with Mercator Family by jptecr2314 (MIT)
- [F-35A Model by Jeyhun1985](https://sketchfab.com/3d-models/f-35a-lightning-ii-8f7f6386f242492caccbf0e9aee4d023) (CC)