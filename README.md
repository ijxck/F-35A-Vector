F-35A VECTOR

A next-generation aircraft modification for Nuclear Option

Canonically upgraded to dominate the battlefield of the 2080s.

⸻

Overview

First look. First shot. Never alone.

What would the F-35A Lightning II look like if it remained operational well into the 2080s?

The F-35A Vector is a fictional evolution of the Lightning II, reimagined for the technological landscape of Nuclear Option. Combining advanced stealth characteristics, electronic warfare, directed-energy defences and autonomous collaborative combat aircraft, Vector brings an entirely different approach to aerial combat.

Command your own flight of loyal wingmen. Intercept incoming missiles with directed energy. See through your own airframe. Manage the battlespace through an interactive panoramic cockpit.

[!NOTE]
Vector is not intended to be a strictly realistic recreation of the present-day F-35A. Creative liberties have been taken to integrate the aircraft into Nuclear Option’s fictional technological setting.

Navigation

* Aircraft Specifications
* Features
* Controls
* Installation
* Mod Compatibility
* Configuration
* Early Access
* AI Disclosure
* Source Code & Licensing
* Credits

⸻

Aircraft Specifications

System	Configuration
Designation	F-35A Vector
Role	Advanced stealth multirole fighter
Radar	APG-85
Reference radar range	150 km
Electronic warfare	AN/ASQ-239
Distributed aperture system	AN/AAQ-37 DAS
Active missile defence	ThNDR-inspired laser DIRCM
DIRCM engagement range	~4 km
DIRCM target switching delay	~0.5 seconds
Internal armament	25 mm cannon
Flare capacity	128
Combined ECM effectiveness	80%
Collaborative combat aircraft	4 × Q-4
Cockpit	Interactive panoramic touchscreen
Aerial refuelling	Mercator Family integration

All specifications refer exclusively to the fictional in-game aircraft.

⸻

Features

01 / Airframe & Visuals

* Detailed F-35A fuselage and exterior model.
* Animated canopy, landing gear and weapons bay doors.
* Animated flight control surfaces.
* Functional nose wheel steering.
* USAF Gray and Aggressor liveries.
* Illuminated formation strip lights.
* Custom aircraft icon and damage diagram.

02 / Stealth & Armament

Vector is exceptionally difficult to detect when operating in its clean stealth configuration. However, sufficiently capable radars remain a threat.

* Configuration-dependent radar signature.
* Independently configurable left and right internal weapons bays.
* External wing and wingtip weapon stations.
* Stealth and beast mode configurations.
* Internal 25 mm cannon.
* Expanded weapons compatibility through Eroge’s Missile Pack.

[!TIP]
Keep weapons internally mounted to take full advantage of Vector’s low-observable characteristics. External payloads increase the aircraft’s radar signature.

03 / Panoramic Cockpit Display

An interactive panoramic touchscreen providing access to aircraft systems and tactical information.

Display Page	Function
Flight	Standby flight instruments
Engine	Engine and propulsion monitoring
Damage	Aircraft systems and structural condition
Situation	Tactical situational awareness
Threat	Electronic warfare and threat monitoring
Wingman	Collaborative combat aircraft management
Targeting	Integrated targeting camera

The cockpit also features a custom startup sequence, configurable measurement units and an integrated APG-85 radar.

[!TIP]
Hold Right Ctrl and use your mouse to interact with the panoramic touchscreen. This can also be used to skip the cockpit startup sequence.

04 / AN/AAQ-37 Distributed Aperture System

See beyond the physical limitations of the cockpit.

Imaging capabilities

* See-through airframe functionality.
* Night vision and thermal imaging.
* White Hot, Black Hot and Ironbow thermal palettes.
* Adjustable magnification: x1, x2 and x4.
* Adjustable display window size.
* Thermal target highlighting.

Helmet-mounted threat awareness

* Incoming missile tracking.
* Estimated missile time to impact.
* Off-screen threat indicators.

[!WARNING]
Other helmet-mounted display and optical system mods, including Oculus Optical Systems, may conflict with Vector’s DAS implementation. Compatibility has not yet been tested.

05 / Directed Infrared Countermeasures

A nose-mounted directed-energy defence system capable of destroying incoming munitions before they reach the aircraft.

Parameter	Value
Engagement range	~4 km
Target switching delay	~0.5 seconds
Power source	Aircraft capacitor
Activation	Automatic / manual toggle
Damage sensitivity	Enabled

The system automatically engages incoming threats while sufficient capacitor power is available.

[!NOTE]
Vector’s DIRCM takes inspiration from Northrop Grumman’s ThNDR concept. This fictional implementation does not represent a laser missile defence system fitted to operational F-35As.

06 / AN/ASQ-239 Electronic Warfare Suite

An integrated electronic warfare system designed to disrupt hostile sensors and radar-guided threats.

* Automatic jamming of incoming active and semi-active radar-guided missiles.
* Jamming of airborne, ground-based and naval radars.
* Multiple electronic warfare operating modes.
* Improved capacitor efficiency.
* Integration with existing aircraft countermeasures.

Operating Mode	Function
OFF	Electronic warfare disabled
AUTO	Automatic jamming, supporting up to four sources
MAX	Increased jamming capacity, supporting up to six sources

[!NOTE]
The ASQ-239 implementation is a fictional interpretation of the real-world system. It is not intended to accurately reproduce classified capabilities.

07 / Collaborative Combat Aircraft

You are a flight of one. You do not have to fight as one.

Vector can deploy up to four autonomous Q-4 collaborative combat aircraft per spawn.

Variant	Quantity	Role
Q-4 Strike	2	Air-to-air and air-to-ground engagements
Q-4 EW	2	Electronic warfare and missile jamming

Deployment sequence

STRIKE → EW → STRIKE → EW

Wingman capabilities

* Autonomous flight and combat behaviour.
* Engagement of player-designated targets.
* Air-to-air and air-to-ground strike capabilities.
* Independent radar and missile jamming.
* Autonomous defensive behaviour.
* Recall functionality.
* Continued combat operations following pilot ejection or aircraft destruction.

Sacrifice behaviour

Wingmen can physically intercept incoming missiles to protect the player aircraft, sacrificing themselves in the process.

Yes, your wingmen can quite literally take a missile for you.

08 / Expanded Countermeasures

* Increased flare capacity to 128.
* Automatic flare deployment against infrared-guided missiles.
* Combined ECM effectiveness of 80%.
* Expanded capacitor capacity.
* Reduced power consumption from electronic warfare and ECM systems.

09 / Dynamic Damage Model

Aircraft damage extends beyond a conventional health bar.

Damage Category	Effects
Structural	Torn airframe skin, detachable wings, tail and landing gear
Debris	Detached and exploding aircraft components
Flight controls	Control surface failures and jamming
Propulsion	Degraded engine performance
Avionics	Degraded radar and helmet display functionality
Defensive systems	Reduced or disabled DIRCM functionality

⸻

Controls

Key	Function	Default at Spawn
/	Cycle EW: Off / Auto / Max	AUTO
\	Toggle DIRCM	ON
;	Toggle automatic flares	ON
[	Toggle helmet threat overlay	ON
]	Cycle DAS: Off / NV / Thermal	OFF
'	Cycle thermal colour palette	WHITE HOT
=	Cycle DAS magnification	x1
-	Toggle DAS display size	NORMAL
0	Toggle thermal target highlighting	ON
Right Ctrl + Left Click	Interact with touchscreen / skip startup	N/A
.	Deploy Q-4 wingman	N/A
,	Command wingmen to engage or recall	N/A

[!IMPORTANT]
Wingman deployment requires an altitude above 60 metres. Standard flight, weapons, landing gear and canopy controls use your existing Nuclear Option bindings.

All custom keybinds can be changed through the configuration files.

⸻

Installation

Requirements

Dependency	Requirement
Nuclear Option	Required
BepInEx	Required
Blueprinter	Latest compatible version
.NET SDK	Only required for the source installer

Installation Instructions

[!IMPORTANT]
Detailed installation instructions will be published alongside the public release.

Uninstallation

Remove the following files from your BepInEx/plugins directory:

* F35A.Vector.dll
* F35A.Wingman.dll

⸻

Mod Compatibility

Mod	Integration	Status
Mercator Family	Air-to-air refuelling	UNTESTED
Eroge’s Missile Pack	Additional weapons and internal bay racks	PARTIALLY TESTED
Oculus Optical Systems	Helmet-mounted optical systems	POTENTIAL CONFLICT
Other HMD mods	Helmet-mounted displays	UNKNOWN

[!TIP]
Want Vector to support another mod? Open an issue and include a link to the relevant GitHub repository. Compatibility requests are welcome.

⸻

Configuration

Press F1 in-game and locate the mod within the configuration menu.

Alternatively, configuration files can be accessed directly through:

BepInEx/config/

Configuration File	Contents
vector2080.fs12.cfg	Aircraft systems, keybinds, display settings, measurement units and damage
vector2080.wingman.cfg	Autonomous wingman configuration

⸻

Early Access

Vector is not quite at a stage where I would consider it a finished aircraft, but I would rather let interested players experience it now than keep it indefinitely in development.

Cordyard gets early access, with a wider NOMF release planned once the aircraft reaches a more stable state and distribution requirements have been satisfied.

Known Limitations

[!CAUTION]
Multiplayer compatibility has not been tested. The mod is currently intended primarily for single-player use.

* Certain cockpit display elements are decorative.
* Some warning indicators are only functional during the cockpit TEST sequence.
* Air-to-air refuelling compatibility remains untested.
* Visual and animation inconsistencies may be present.
* Third-party weapon compatibility is not fully validated.
* Other HMD mods may cause conflicts.

Development Roadmap

* [x]	Custom F-35A airframe
* [x]	Stealth and external weapons configurations
* [x]	Interactive panoramic cockpit
* [x]	Night vision and thermal DAS
* [x]	Directed-energy missile defence
* [x]	Integrated electronic warfare
* [x]	Autonomous Q-4 loyal wingmen
* [x]	Dynamic damage model
* [ ]	Further animation and visual refinement
* [ ]	Cockpit functionality improvements
* [ ]	Expanded weapons compatibility testing
* [ ]	Third-party mod compatibility testing
* [ ]	Multiplayer investigation
* [ ]	Public NOMF release, subject to approval
* [ ]	Full source code release

Bug Reports & Suggestions

If you encounter a bug, please open an issue or contact me directly.

Please include the following where possible:

* Mod version.
* Description of the issue.
* Steps to reproduce it.
* Screenshots or recordings.
* List of other installed mods.

Relevant log files

* BepInEx/LogOutput.log
* Player.log
* build.log (installation or compilation issues)

Feedback, suggestions and constructive criticism are always welcome.

⸻

AI Disclosure

[!IMPORTANT]
This project was developed with substantial assistance from generative artificial intelligence.

AI-assisted development included:

* C# programming.
* Feature implementation.
* Debugging and troubleshooting.
* Blender modelling workflows.
* Animation development.

The aircraft’s animations were developed through a combination of manual work and AI-assisted workflows in Blender.

The project’s creative direction, feature selection, design decisions and development objectives were determined by the mod author.

AI assistance is an intentional part of this project’s development process. If you do not support the use of generative AI in this capacity, you are entirely free to refrain from downloading or interacting with this project.

This disclosure is provided in the interest of transparency.

⸻

Source Code & Licensing

Source Code Availability

The source code will be made publicly available once Vector exits early access.

The current codebase remains experimental and undergoes frequent structural changes. Until development reaches a more stable stage, the mod will primarily be distributed through compiled DLL releases.

I cannot guarantee that I will always be available to maintain this project. Releasing the source code will allow the community to continue maintaining, improving and expanding Vector in the future.

MIT Licence

Original code developed for this project is licensed under the MIT License.

Permissions	Conditions	Limitations
Commercial use	Retain copyright notice	No warranty
Modification	Retain licence notice	No liability
Distribution		
Private use		

See LICENSE for the full licence terms.

[!WARNING]
Third-party models, textures, assets and dependencies are not automatically covered by this project’s MIT License. The aircraft model’s original provenance and redistribution rights require verification before unrestricted public distribution.

⸻

Credits

Contributor	Contribution
GrabowMar	WingCommand (MIT), reference for drone spawning and AI behaviour
jptecr2314	Mercator Family (MIT), air-to-air refuelling integration
MarineRaider01	Eroge’s Missile Pack, additional weapons compatibility
Jeyhun1985	Source listing for the F-35A aircraft model
Anthropic	Claude, AI-assisted development
OpenAI	ChatGPT, AI-assisted development
Shockfront Studios	Nuclear Option
Cordyard Community	Early access and community feedback

⸻

Disclaimer

F-35A Vector is an unofficial, community-developed modification for Nuclear Option. It is not affiliated with or endorsed by Lockheed Martin, Northrop Grumman or Shockfront Studios.

The aircraft’s capabilities are fictionalised for gameplay purposes and should not be interpreted as an accurate representation of real-world military systems.

⸻

THE BATTLESPACE HAS EVOLVED. SO HAS THE LIGHTNING.
