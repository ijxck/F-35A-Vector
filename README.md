# F-35A Vector: Early Access (v0.54.6)

*Canonically upgraded to dominate the battlefield of the 2080s*

> This is an early access release and isn't finished yet. Bug reports, suggestions and compatibility requests are welcome. For compatibility requests, please include the mod's GitHub link.

A new stealth fighter for Nuclear Option that never has to fight alone.

- **Bring your own flight:** launch four loyal wingman drones that strike, jam and help shield you.
- **Burn missiles down:** a nose laser destroys incoming threats.
- **See through your jet:** a night vision or thermal window looks past your own airframe.
- **Fly a modern cockpit:** run the panoramic display as a touchscreen.
- **Feel every hit:** skin tears open and whole sections break away.

## Controls

| Key | Action | Default at spawn |
|---|---|---|
| `/` | Cycle ASQ-239 electronic warfare: Off / Auto / Max | Auto |
| `\` | Laser defence (DIRCM) on/off | On |
| `;` | Automatic flares on/off | On |
| `[` | Helmet missile overlay on/off (cockpit view) | On |
| `]` | Cycle see-through view: Off / Night vision / Thermal (cockpit view) | Off |
| `Right Ctrl` (hold) + left click | Use the cockpit touchscreen; also skips its startup sequence | |
| `.` | Launch a wingman drone (above 60 m) | |
| `,` | Send drones at your selected target, or recall them | |

Flight, weapons, gear and canopy use your normal game bindings. All keys above can be rebound in the config files.

## Features

**Airframe and visuals**
- F-35A exterior with a detailed pilot, animated canopy, gear, bay doors, control surfaces and nose wheel steering
- USAF Gray and Aggressor liveries
- Formation strip lights (lit with gear down)
- Custom name, icon and damage diagram

**Cockpit and sensors**
- Panoramic touchscreen display with startup sequence, standby flight display, engine and damage status, situation display, threat scope, wingman page and targeting camera
- Helmet threat overlay with time to impact and off-screen arrows
- AN/AAQ-37 DAS style see-through window with night vision and white-hot thermal
- Very hard to detect on radar in stealth configuration, though a strong enough radar still can
- APG-85 radar (150 km against the reference target)

**Defence**
- AN/ASQ-239 electronic warfare: automatically jams radar-guided missiles (ARH and SARH) and hostile radars on land, sea and air. Auto handles up to 4 sources; Max handles up to 8 and also jams radars that haven't detected you yet
- DIRCM laser, inspired by Northrop Grumman's ThNDR, that destroys incoming missiles out to 5 km. It takes about 2 seconds of beam time per missile and drains the capacitor (not fitted to real F-35s)
- 128 flares with automatic release against infrared missiles
- Radar jammer is 50% more effective and uses 80% less power

**Weapons and performance**
- Internal bays with separate left and right loadout slots, plus wing and wingtip stations
- Internal gun firing from the F-35 gun port
- 35% more engine thrust and 50% less fuel burn than the base aircraft
- Arresting hook

**Loyal wingmen**
- CCA-style drones using the Q-4: four per spawn, launched in the order strike, EW, strike, EW
- Strike drones carry air or ground weapons; EW drones jam missiles and radars
- Strike drones can sacrifice themselves to intercept a missile
- Drones can defend you from incoming missiles and attack nearby enemies if you are shot down or eject

**Damage model**
- Torn skin, breakaway wing, tail and gear sections, and exploding debris
- Damage can jam control surfaces and degrade thrust, radar, DIRCM and the helmet overlay

## Requirements

- Nuclear Option with BepInEx
- .NET SDK (the installer builds the mod on your PC)

**Optional**
- [Mercator Family](https://github.com/jptecr2314/Mercator-Family) and its Blueprinter requirement, for air-to-air refuelling (radial menu: REFUEL > Request Refueling)
- Eroge's weapon pack, for extra internal bay racks (not fully tested)

## Installation

1. Close the game.
2. Extract the whole ZIP.
3. Run `Install.cmd`.

The installer assumes the default Steam folder (`C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option`).

**Uninstall:** delete `F35A.Vector.dll` and `F35A.Wingman.dll` from `BepInEx\plugins`.

## Configuration

Settings are in `BepInEx\config`:
- `isaac.vector2080.fs12.cfg`: aircraft, keys, display (including metric units) and damage
- `isaac.vector2080.wingman.cfg`: drones

## Early access notes

- Test in single player. Remove the mod before joining multiplayer.
- Some display labels are decorative, and a few warning lamps only light during TEST.
- The see-through view may conflict with other helmet display mods. [Oculus Optical Systems](https://github.com/Domiyaaa/Oculus-Optical-Systems-Mod) in particular is untested and likely not to work, so please report what you see.
- The source will be fully opened when ready, as long-term maintenance isn't guaranteed.

## AI disclosure

Made in collaboration with OpenAI's ChatGPT and Anthropic's Claude. Animations are a mix of hand work and AI, done in Blender.
- When reporting a bug, attach `BepInEx\LogOutput.log` and `Player.log`, plus `build.log` for install problems.

## Credits

- F-35A model: [F-35A Lightning II on Sketchfab](https://sketchfab.com/3d-models/f-35a-lightning-ii-8f7f6386f242492caccbf0e9aee4d023), reportedly originating from War Thunder
- Drone spawn and AI calls follow GrabowMar's WingCommand (MIT)
- Refuelling support works with Mercator Family by jptecr2314 (MIT)
