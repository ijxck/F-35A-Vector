0.98.34: the laser designator holds up to 5 targets. Not compiled against the game or tested in game.

0.98.33: flight controls are lost with the tail section; Aryx stealth pods on external stations get their own materials back. Not compiled against the game or tested in game.

0.98.32: weapon bay doors now open one side at a time, and extra debris where the rear pieces tear off. Not compiled against the game or tested in game.

0.98.31: when the tail section breaks off, the rest of the rear fuselage, fins and stabilators now fall away with it. Not compiled against the game or tested in game.

0.98.30: stick AoA limiter (25 degrees, gear up; "AoaLimit" under "Flight") and smoother tail surfaces. Not compiled against the game or tested in game.

0.98.29: the six F-22E StrikeRaptor stealth pods are now offered on the wing pylons as well as the inner wing pylons, and add no RCS. They stay unavailable in the internal bays. Not compiled against the game or tested in game.

0.98.28: Aryx Weaponry Pack 1.1.4: the internal bay now also offers Aryx_ClusterBomb1_Double_Internal (CBO-400) and Aryx_SmallJammingPod_Internal (AEC-124). Not compiled against the game or tested in game.

0.98.21: new damage diagram. Outlines are traced from the airframe mesh, one per damage part; damaged parts get a tinted outline inside their own edges (yellow light, amber below 65%, red below 30%); weapon bays are dashed; lost parts are left out. Not compiled against the game or tested in game.

0.98.20: the repeating NullReferenceException from Gun.FixedUpdate is now caught, so it no longer floods the game log, and each failing gun is named once in LogOutput.log. Not compiled against the game or tested in game.

0.98.19: removed the gun's diagnostic log lines. No gameplay changes. Not compiled against the game or tested in game.

0.98.18: the F-35's own gun rounds now pass through its own airframe, and start at the gun port again. Port door timing unchanged. Not compiled against the game or tested in game.

0.98.17: the inner wing pylons no longer offer Aryx_Interceptor1_AAM2_Triple_Compact_Event, to match the updated Inner Wing Pylons station file. Not compiled against the game or tested in game.

0.98.16: spawn hardening, aimed at the mission editor: a failing spawn step or system is logged and no longer hides the whole F-35. Not compiled against the game or tested in game or in the mission editor.

0.98.15: small parts (bay hinges, gear, fittings, stores) no longer stay floating after the section around them breaks off. Not compiled against the game or tested in game.

0.98.14: tougher airframe: every section takes 1.75x the damage and breaks off later; flaps and ailerons now last to zero health. New setting Damage/Survivability. Not compiled against the game or tested in game.

0.98.13: the sonic boom uses the game's own Mach cone if the donor aircraft has one; otherwise the mod's cone is drawn as before. Not compiled against the game or tested in game.

0.98.12: the touchscreen click is now a soft tap. Not compiled against the game or tested in game.

0.98.11: better touchscreen: near misses count, keys act on release with a pressed highlight and click, drag the situation display to change range, right click goes back. Not compiled against the game or tested in game.

0.98.10: fixes the 0.98.9 build error (duplicate name Mark). Not compiled against the game or tested in game.

0.98.9: cheaper outer-skin check (each vertex placed once, tiny triangles sampled once, time logged) and break wounds spread over separate frames. Not compiled against the game or tested in game.

0.98.8: bullet wounds and hit tears are now placed on outer skin only; wounds are larger and tears more frequent; a lost section also tears and holes up to three neighbours and throws more metal. Not compiled against the game or tested in game.

0.98.7: the spark search is back to every 0.5 s. Not compiled against the game or tested in game.

0.98.6: fewer added triangles on broken section edges, flare count read four times a second at most, and the damaged-jet spark search runs every 1.5 s instead of 0.5 s. Not compiled against the game or tested in game.

0.98.5: ICAWS follows damage more closely: FCS counts hydraulics and control surfaces, airframe shows the average of all sections, and the fault line adds fuel leak, hydraulics and DIRCM, worst sections first. Not compiled against the game or tested in game.

0.98.4: spoken cockpit warnings removed. Not compiled against the game or tested in game.

0.98.3: losing a section looks cleaner: finely ragged edges instead of stair steps, and the flat break faces are replaced by a shallow lip that follows the skin. Hit tears unchanged. Not compiled against the game or tested in game.

0.98.2: warning voice restyled after fighter cockpit warnings: clipped, said twice, headset sound, caution tone first. Not compiled against the game or tested in game.

0.98.1: more natural warning voice (Kokoro, Apache 2.0, replacing SVOX Pico). Pull up, stall, fuel low, gear overspeed and missile callouts removed, as the game has its own. The rest stay quiet during pull up and stall. Not compiled against the game or tested in game.

0.98.0: spoken cockpit warnings: pull up, missile, stall, altitude, engine, fuel leak, hydraulics, radar, gear overspeed, bingo, fuel low, flares out. Settings under "Voice warnings". Voice generated with SVOX Pico (Apache 2.0). Not compiled against the game or tested in game.

0.97.9: wingtip streaks are a quarter shorter, and only the large Mach cone remains (the intake and canopy cones are removed). Not tested in game.

0.97.8: the primer shown in damage is grey instead of yellow-green. Not tested in game.

0.97.7: the heat haze stays behind the nozzle: no more upward push, correct airspeed, and a shorter, narrower wake. Not tested in game.

0.97.6: the chine vortices are a continuous stream each side with small wisps at the tail, replacing the separate puffs. Not tested in game.

0.97.5: much less logging. Detail lines and the copies of Unity errors are written only with VerboseLog = true (section Diagnostics, set separately for Vector and the wingman). Repeating wingman errors are written once every 10 s. Not compiled against the game or tested in game.

0.97.4: price 90 million. Hostile ground vehicles and buildings in line of sight are detected out to 35 km (config Radar / GroundDetectionKm). Not compiled against the game or tested in game.

0.97.3: stations now offer what the F35A_Vector2080 weapon station files list, whatever the size (ErogeWeaponPack and the mod's bay racks are kept). Glide bombs are no longer treated like thin missiles when placed in the bay. Not compiled against the game or tested in game.

0.97.2: real-world counts for the ErogeWeaponPack bay racks: three AMRAAM-size or short-range missiles per bay side, one 500 lb or larger bomb, four small bombs, six GBU-39. Three AMRAAM and six GBU-39 fit at full size in an offline test with real-world dimensions. Not compiled against the game or tested in game.

0.97.1: internal bay fit. The bay shape is now measured from the model (roof, intake duct, side walls, doors), and each missile or bomb is placed in its own spot inside it. Large loads interleave fins or draw the hung models slightly smaller. Stock rack frames in the bay are hidden. Not compiled against the game or tested in game.

0.97.0: longer two-layer wingtip streaks, ragged wing vapor, new spiral vapor off the strakes, a vapor cone from about Mach 0.92 to 1.08 with a burst at Mach 1, and a synthesized sonic boom (settings under "Sonic boom"). Not compiled against the game or tested in game.

0.96.2: tears use three meshes instead of five, rib building allocates less, and the daylight search for impact marks is limited to once in 10 s. Frame rate not measured. Not compiled against the game or tested in game.

0.96.1: damage no longer darkens the skin. Holes, break faces, impact marks and fragments show torn paint over primer and bare aluminium structure. Not compiled against the game or tested in game.

0.96.0: damage model. Four variations of each impact mark, with chipped paint and cracks. Thrown fragments vary in shade. Lost sections weigh by size, flutter as they fall and stay 60 s. Not compiled against the game or tested in game.

0.95.9: wingtip trails no longer depend on the game's Datum.origin, and LogOutput.log reports their state (lines starting "Wingtip trails:"). Not compiled against the game or tested in game.

0.95.8: wingtip trails are brighter and wider, clearly visible from 2 G in turns, and no longer depend on a rigidbody on the aircraft root. Not compiled against the game or tested in game.

0.95.7: performance. The fire spark search is shared between aircraft, the nozzle glow repaints only when it changes, and other aircraft get lighter wingtip trails. Frame rate not measured. Not compiled against the game or tested in game.

0.95.6: smoother, longer wingtip vortex trails with their own soft texture, starting from about 2 G. Not compiled against the game or tested in game.

0.95.5: hid the spark dots from the game's engine fire on this aircraft; flames and smoke are unchanged. Removed the 0.95.4 effect logging. Not tested in game.

0.95.4: logs the names of particle effects around a damaged jet (lines starting EFFECT) to trace the spark dots. Not compiled against the game or tested in game.

0.95.3: the red nozzle glow now cools and fades out over about 20 s once the afterburner is off. Not compiled against the game or tested in game.

0.95.2: once the afterburner has been used, the inside of the nozzle glows red when seen from behind. Not compiled against the game or tested in game.

0.95.1: fixed a build error (two classes both named Mark; the one in Wounds.cs is now WoundMark); less repeated work in the DAS scan, target symbols and MFD flare and fuel readouts. Frame rate not measured. Not compiled against the game or tested in game.

0.95.0: DAS night and thermal views mark units with NATO (APP-6 / MIL-STD-2525) symbols: frame for friend, hostile or unknown, icon for unit type. Selected targets are boxed, with an edge pointer when outside the window. Symbol key (0) now works in night view too. Not compiled against the game or tested in game.

0.94.2: Polish Husarz nose gear door names centred and larger on both doors. Ghost Aggressor right wing red star moved to mirror the left one. Checked on a render of the model, not in game.

0.94.1: the CHAFF readout on the MFD is replaced by jammer charge %, and the flare count no longer overlaps its label. Not compiled against the game or tested in game.

0.94.0: the cockpit landing gear handle slides down when the gear is lowered and up when it is raised. Not compiled against the game or tested in game.

0.93.1: canopy removed from the MFD aircraft icon. Not compiled against the game or tested in game.

0.93.0: new MFD aircraft icon traced from the model. Boot wireframe without wingtip pylons. Cockpit displays use the Consolas font (setting "PCD/Font"). Not compiled against the game or tested in game.

0.92.0: new MFD startup, styled on the game's boot screens. Checks type out on the left while a wireframe of the F-35 draws in and turns head-on, then the pages pulse on. Lasts 6 s, click to skip. Needs BootJet.png when building. Not compiled against the game or tested in game.

0.91.7: error floods and performance. AI missile targeting that fails now rests 5 s for that aircraft and weapon, and the log names them once ("AI guard:"). The Submarine Pack director waits until units exist, to stop its menu flood. Detailed diagnostic lines are off unless "Diagnostics/VerboseLog" is true. Gun clearance rays run only while firing, livery rescans run every 2 s once settled, and distant AI F-35s are posed 5 times a second. Each flood cause is reported once. Not compiled against the game or tested in game.

0.91.6: fixes the piece floating above the right wing. The right leading-edge flap was read as a left one because "_LeadingEdge" contains "_L", so it was tied to the left flap part and swung on the left hinge. Not compiled against the game or tested in game.

0.91.5: damage on the fins, rudders and tailplanes now shows. Their tears had a floor deeper than the panel is thick, which covered the hole from the far side. Tail tears are now shallow and dark, and are spread across all three surfaces. Not compiled against the game or tested in game.

0.91.4: flaps and flaperons sitting above the wing. All skin now hangs on the airframe itself and moves to its damage part only when that part breaks off, so an attached part cannot shift it. Logs "Part offset" lines 5 s after spawn. Not compiled against the game or tested in game.

0.91.3: attempted fix for flaps and flaperons sitting above the wing. Skin is now held in the airframe's own frame, not the pose its part had at spawn. Not compiled against the game or tested in game.

0.91.2: fixes the two build errors in 0.91.1 (missing OurSkin method, missing UnityEngine.VehiclesModule reference). Not compiled against the game or tested in game.

0.91.1: crash performance. An impact over 25 m/s turns off tears, wounds, break faces and separate falling gear, engine and skin for that wreck. Break effects are spread over frames. Shattering throws up to 24 existing pieces and no longer cuts new meshes. Not compiled against the game or tested in game.

0.91.0: damage model. Where sections part, both sides now get a closed face with a frame, torn teeth and snapped stringers. The canopy, seat, tub, stick, throttle and forward gear bay pieces now leave with the cockpit section, the nose leg drops with it and the cockpit display goes dark. The chin sensor window leaves with the nose. No more holes torn in the canopy or interior. Broken-off pieces no longer stay on the cockpit camera layer, parts under the cockpit now shatter on impact, and loose skin lands instead of falling through the ground. Not compiled against the game or tested in game.

0.90.9: the outer wing now breaks 3.5 m from the centre line (was 3.9 m), flaperon and leading edge included, and a side strike faster than 6 m/s tears it off. Not compiled against the game or tested in game.

0.90.8: tears use the airframe paint instead of black, with a single toothed hole, rim walls, petals and straight ribs. Thrown fragments are airframe grey. Not compiled against the game or tested in game.

0.90.7: wing collision now follows the F-35 wing outline instead of the donor's larger colliders. Not compiled against the game or tested in game.

0.90.6: the horizontal and vertical tails now have collision hulls. Not compiled against the game or tested in game.

0.90.5: the F135 engine and nozzle break away as one piece when the tail section is lost, or the jet is destroyed with three or more sections gone. Not compiled against the game or tested in game.

0.90.4: the damage diagram now leaves out lost sections instead of outlining them in dark red, and also counts a section as lost when its skin has left the jet. Not compiled against the game or tested in game.

0.90.3: landing gear and door animation slowed from 2.5 s to 5 s. Visual only. Not compiled against the game or tested in game.

0.90.2: control surfaces no longer jump when the input reverses; they move at a limited speed. Visual only. Not compiled against the game or tested in game.

0.90.1: wing and wingtip pylon stores no longer sag or swing away from the wing under g. Their mounts are held to the airframe until the wing there is damaged. Not compiled against the game or tested in game.

0.90.0: fixes log flooding and likely map/hangar stalls. The weapon list refill ran on every hangar query and re-measured every mid-wing store each time. It now runs only when a weapon list changes, each rejected store is logged once, and the selection line is logged only when it changes. Each refill logs its time as "Bay: weapon lists refreshed in". Not compiled against the game or tested in game.

0.89.18: attempted fix for the canopy and nose gear sometimes missing on AI F-35s. The cockpit view now also needs the camera to be at that jet's seat, and on jets seen from outside the canopy and nose gear are restored if anything hides or moves them. Faults found are written to LogOutput.log as "KeepParts:" lines. Canopies lost to ejection and nose gear broken off stay gone. Not compiled against the game or tested in game.

0.89.17: the log now names which mod raised an error when Unity gives no stack. Diagnostic only; it does not stop the error flood. Not compiled against the game or tested in game.

0.89.16: Aryx Weaponry Expansion support. Aryx stores that fit are offered on the wing, inner wing and wingtip stations. Drop tanks are no longer offered in the internal bay. Not compiled against the game or tested in game.

0.89.15: fixes the build error in 0.89.14 (duplicate name "White").

0.89.14: performance. Fewer, slightly larger vapor puffs, cheaper wingtip streaks, no vapor work for aircraft over 1.5 km away, rarer effect and gun port searches. Not compiled against the game or tested in game.

0.89.13: about 1.30 thrust to weight with full fuel and no weapons (setting "F135ThrustAtFullFuel"). New wing vapor covering the wing from front to back, and new wingtip streaks. Not compiled against the game or tested in game.

0.89.12: muzzle flash and gun smoke held at the gun port door. Wing vapor uses the game's own look and direction again, placed on the F-35 wing; wingtip trails moved to the tips. New settings "Gun port flash" and "Wing vapor". Not compiled against the game or tested in game.

0.89.11: the gun muzzle and wing vapor are now found on the separated airframe parts, and moved there. Self-hit check covers those parts too. Not compiled against the game or tested in game.

0.89.10: the internal gun is now actually moved to the port (earlier versions never moved it). Added "Trace" log lines to find the wing vapor. Not compiled against the game or tested in game.

0.89.9: the self-hit check now moves the firing point out and up from the port, never forward. Wing vapor moved further aft, and more of the game's front-of-wing effects are caught. Not compiled against the game or tested in game.

0.89.8: rounds start at the front of the port or further forward, clear of the aircraft's own colliders, to stop self hits. Only the flash stays back ("FlashZ"). Not compiled against the game or tested in game.

0.89.7: the gun muzzle moved 0.82 m aft into the gun port (setting "Gun port 25mm/MuzzleZ"), and its flash effects are held on the muzzle. Not compiled against the game or tested in game.

0.89.6: the internal bays only offer weapons that stay behind the closed doors, checked against the door surface. Not compiled against the game or tested in game.

0.89.5: balance. Gun holds 300 rounds, rank 4 required, price 30% above the FS-12. Not compiled against the game or tested in game.

0.89.4: thrust raised to 0.912x the donor, about 1.35 thrust to weight at half fuel (new setting "F135ThrustMultiplier"). Not compiled against the game or tested in game.

0.89.3: wing vapor emitters moved aft, onto the wing. Not compiled against the game or tested in game.

0.89.2: removed the added "x2 (twin)" racks; the existing x2 options remain.

0.89.1: fixed a build error (duplicate name "twins"). Not compiled against the game or tested in game.

0.89.0: under-wing pylons spread to 3.32 m and 4.44 m from centre (outer moved aft to meet the swept wing). Not compiled against the game or tested in game.

0.88.0: threat and manual DIRCM helmet symbols use Bahnschrift (setting HUD/HelmetFont) with a shadow. Amber is back between 5 and 10 s, red under 5 s. Thin diamonds mark missiles and the DIRCM target: green with no shot, amber with a shot, red while lasing. DAS is unchanged. Not compiled against the game or tested in game.

0.87.0: helmet symbols outside DAS look closer to the game's HUD: its font and colour, regular weight, thin boxes. Red is kept for a missile under 5 s and for the laser firing. DIRCM manual mode now shows text only and leaves the game's target box to mark the target. DAS is unchanged. Not compiled against the game or tested in game.

0.86.0: DIRCM manual mode now uses the game's target selection. Select a target as for any weapon, then press End to start the laser and again to stop. Your selection is not changed. Page Down is no longer used, and End no longer needs holding. Not compiled against the game or tested in game.

0.85.0: DIRCM manual mode. Home switches AUTO/MANUAL (also DIRCM MAN on the systems page). PageDown selects the hostile nearest your view, press again for the next; hold End to fire. Automatic mode works as before and is the default. Keys and UnitBurnDamage are under "DIRCM" in the config file. Not compiled against the game or tested in game.

0.84.0: new livery, USAF Factory Teal (unpainted production jet: teal primer, dark seam tape, grey tails, control surfaces and radome). Checked on a render of the model, not in game.

0.83.1: ASQ-239 escort jamming now works only while at least one wingman drone is flying. Not compiled against the game or tested in game.

0.83.0: balance. Thrust is now 0.79x the donor (was 1.15x), for a 45,000 lbf class F135 upgrade: about 1.17 thrust to weight at half fuel. ASQ-239 buffed: 120 km, stronger at long range, 8 targets in auto and 16 in max, double self noise, less capacitor draw, and it jams radar missiles aimed at friendly aircraft within 30 km. Built-in jammer 2.5x donor at a tenth of the power. New setting names (Engine/F135XThrustScale, section ASQ-239 Block 4), so old saved values do not override these. Not compiled against the game or tested in game.

0.82.0: Ghost Aggressor underside is fully white.

0.81.0: new livery, USAF Ghost Aggressor (digital splinter blue, WA tail code, red stars). Not tested in game.

0.80.0: auto flares now time bursts by missile arrival (1, then 2, then 3) and add IR stealth: afterburner cut and reduced heat signature while a heat seeker closes. Config: IrStealth. Not compiled against the game or tested in game.

0.79.0: removed the break-off crack and debris blast sounds the mod added. Game sounds and visuals are unchanged. Not compiled against the game or tested in game.

0.78.0: less tearing: about half as many tears per section, no stacking on the same spot, fewer and shorter peeled edges. Not compiled against the game or tested in game.

0.77.0: torn edges, flying fragments and bullet hole rims are dark scorched metal instead of light grey. Not compiled against the game or tested in game.

0.76.0: cockpit display bottom row: ASR is double width, HUD sits where PHM was, and the systems page (PHM) opens from MENU. Not compiled against the game or tested in game.

0.75.0: damage and breakage. DIRCM is destroyed with the nose. Hits throw torn metal (more for cannon and blasts), breaks burst with fragments and a crack, broken sections no longer hang in place, and tears are bigger, more frequent and more ragged. Setting "Fragments" under "Damage". Not compiled against the game or tested in game.

0.74.3: the PALA Desert and PALA Night liveries are removed. Install.cmd also deletes them from the game folder. Not tested in game.

0.74.2: the HL tail code is removed from the Have Glass flags. Checked on a render of the model, not in game.

0.74.1: USAF Have Glass repainted in one tone (the nose grey), with a waving American flag on both tail fins. Checked on a render of the model, not in game.

0.74.0: new exhaust heat haze (a tight core and a widening wake, following throttle, afterburner, airspeed and engine damage) and an afterburner light on the tail and ground. The haze is used only if a render test at spawn shows the game can refract; otherwise the game's effects are left alone. Settings are under "Effects". Not compiled against the game or tested in game. Send the "Haze:" lines in LogOutput.log.

0.73.4: fixes the missing nose gear on AI aircraft and in the encyclopedia. Jets you are not flying were treated as if seen from the cockpit, which put their nose gear on the cockpit-only camera layer. The 0.73.1 to 0.73.3 attempts and their log lines are removed. Not compiled against the game or tested in game.

0.73.3: diagnostic build for the nose gear. No fix. "NoseDraw:" lines record the nose gear as each camera draws it. Not compiled against the game or tested in game.

0.73.2: second attempt at the nose gear. On jets not being flown, the nose gear is posed directly at the end of each frame, and more "NoseGear:" detail is logged. Not compiled against the game or tested in game.

0.73.1: attempted fix for the missing nose gear on AI aircraft and in the encyclopedia. Nose wheel steering now animates only on the flown jet, the nose gear is kept visible while attached, and "NoseGear:" lines are written to LogOutput.log. Not compiled against the game or tested in game.

0.73.0: damaged fuselage and wing sections leak fuel, damage to the fuselage, tail and flaperons weakens the controls, and torn or missing sections raise RCS. Settings "FuelLeakRate", "HydraulicDamage" and "DamageRCS" under "Damage". Not compiled against the game or tested in game.

0.72.5: damage performance. Each skin mesh is read once instead of on every hit, torn meshes no longer keep unused vertices, wounds are limited to 10 a second and 48 in total, a mark is skipped when an equal or heavier one is already there, other aircraft too far away to show detail skip wounds and tears, and debris shatters one part per frame. Slow operations are written to LogOutput.log as "DamagePerf:". Not compiled against the game or tested in game.

0.72.4: removed the F8 test key added in 0.72.3. Not compiled against the game or tested in game.

0.72.2: external stores add RCS by their size instead of a flat amount per mount (0.0005 per rack plus 0.001 per square metre of store side area, total at most 0.05). Clean RCS is unchanged. "RCS:" lines are written to LogOutput.log. Not compiled against the game or tested in game.

0.72.1: air-to-air missiles no longer count as BOMB when their names lack AAM or IRM. Fuel readouts ask the game for the current level. "FUEL:" and "STORES:" lines are written to LogOutput.log. Not compiled against the game or tested in game.

0.72.0: wingman AI. Strike drones now break off for every attack, work through queued targets, stay until the target is destroyed or their weapons run out, then rejoin. They also break off on their own against enemy aircraft within 15 km (AutoEngage); recalling them holds fire until your next attack order. EW drones hold close to you and no longer leave to dodge. Shielding drones commit earlier (6 s), the best placed one flies to the missile's line, and drones with no ammo or laser shots are spent first. New settings AutoEngage, AutoEngageRange, LeashRange, InterceptRadius. Type-checked against stand-in game references, not compiled against the game or tested in game.

0.71.0: the tail hook now moves only when you press L (set "ToggleKey" under "Tail hook" in the config file). The inner wing pylons only offer weapons that fit between the open gear door and the mid-wing stores. Not compiled against the game or tested in game.

0.70.0: second pylon under each wing (3.08 m from centre, outside the open main gear door), as its own "Inner Wing Pylons" loadout slot. Not compiled against the game or tested in game.

0.69.0: four new USAF liveries (Have Glass, Arctic, Blue Aggressor, Southeast Asia). Checked on a render of the model, not in game.

0.68.3: removed the cut-off second roundel above the wing root on both sides of the BDF and PALA liveries. Checked on a render of the model, not in game.

0.68.2: the fuselage side roundels on the BDF and PALA liveries are repainted lower on the side panel so they are no longer cut off. Not tested in game.

0.68.1: the Aggressor livery now lives in VectorLiveries\USAF Aggressor and is listed as USAF Aggressor, still second in the hangar. Its pictures are no longer built into the DLL. Not compiled against the game or tested in game.

0.68.0: four new liveries (BDF Low-Vis, BDF Navy, PALA Desert, PALA Night) and paint templates in VectorLiveries. Any folder added there appears in the hangar; see VectorLiveries\_Template\README.txt. Not compiled against the game or tested in game.

0.67.0: the internal cannon holds 500 rounds at most. Error capture skips missing-unit messages and writes "FLOOD:" lines naming the most frequent errors during a burst. Not compiled against the game or tested in game.

0.66.0: faster, sharper look-through. The picture matches the screen's resolution, targets 60 pictures a second, is processed off the main thread, and the window cameras only draw when a picture is due. New settings "PictureSize" and "PictureRate" under "DAS" replace Resolution and FrameRate. Not compiled against the game or tested in game. Send the "DAS:" lines in LogOutput.log.

0.65.0: the flash dimming from 0.64.0 is removed. Display: tap the cursor key to leave the pointer on (holding still works), clickable items are outlined and flash, the mouse wheel over the situation display changes range, clicking a contact shows its bearing, range and altitude, and DCLTR hides contact labels. Not compiled against the game or tested in game.

0.63.6: when an inner wing section is lost, the outer sections, flaps and flaperon on that side come away with it, and their stores are hidden. Not compiled against the game or tested in game.

0.63.5: the mid-wing mount now uses the wingtip rail, hung level on a thin support. Not compiled against the game or tested in game.

0.63.4: new mid-wing pylon in the wing's own paint, and wing stores hang level. Not compiled against the game or tested in game.

0.63.3: finds the game's pilot in the separated cockpit and moves it into the F-35 seat. Not compiled against the game or tested in game.

0.63.2: much brighter lit formation strips. Not compiled against the game or tested in game.

0.63.1: looks harder for the game's pilot, again 3 seconds after spawn, and lists the meshes around the cockpit in LogOutput.log ("Pilot list:" lines). Not compiled against the game or tested in game.

0.63.0: the custom pilot model is removed. The game's own pilot is shown, moved into the F-35 seat. Not compiled against the game or tested in game. Send the "Pilot:" lines in LogOutput.log if the pilot is missing or out of place.

0.62.0: the internal bay only offers weapons, stock ones included, that fit inside it, carries fewer of a large weapon where more would show, and moves racks fully inside. Wingtip stores follow the rail's pitch as well as its roll. Not compiled against the game or tested in game. Send the "Bay" and "Wingtip" lines in LogOutput.log if anything still shows or sits crooked.

0.61.0: scorch marks and impact wounds on the whole airframe, different for light rounds, cannon rounds and bursts. Settings "Wounds" and "CannonPierce" under "Damage". Not compiled against the game or tested in game.

0.60.2: the game's vapor and vortex effects are moved onto the F-35 wing, and every effect is listed in LogOutput.log ("Effect:" lines). Not compiled against the game or tested in game.

0.60.1: the skin stays in place while its part bends under high g, so flaps no longer look about to tear off. Flap joints cannot break from flight loads above half condition. Not compiled against the game or tested in game.

0.60.0: damage holes now open one per section every quarter second instead of all at once, replaced damage meshes are freed, and HoleSize under "Damage" sets hole size. Not compiled against the game or tested in game.

0.59.0: level of detail for the exterior. Medium model beyond 80 m, simplest beyond 350 m, with pilot and small interior parts hidden. Your own aircraft stays full detail up close. Settings under "Performance". Not compiled against the game or tested in game.

0.58.1: stabilators and the cockpit stick now move the right way for pitch. With the gear down the stabilators follow your stick; with it up they follow the fly-by-wire. Not compiled against the game or tested in game. Check the "Stick:" lines in LogOutput.log.

0.58.0: playtest fixes. Gun holds 400 rounds. Engine thrust down 15%, fuel burn setting unchanged. Flaps and flaperons take more damage, break off at 25 health and have joints four times stronger. Flaps now lower at low speed as well as with the gear. Not compiled against the game or tested in game.

0.57.7: the hook is lowered at spawn and stows after 5 seconds on the ground. After a landing it also stows after 5 seconds (was 8). Not compiled against the game or tested in game.

0.57.6: the hook no longer lowers on the ground before takeoff. It lowers after 1 second airborne with the gear down, stays down through touchdown, and stows 8 seconds after landing. Not compiled against the game or tested in game.

0.57.5: the Hyperion is now the only carrier that offers the F-35A; the Annex was removed. Not compiled against the game or tested in game.

0.57.4: the F-35A can now be picked at any hangar that offers the T/A-30 Compass, and on both carriers (Hyperion and Annex). The Annex has no arresting wires and a short deck. Not compiled against the game or tested in game.

0.57.3: the arresting hook now lowers whenever the landing gear is down (about 1.5 s) and stows with it, including on the ground. Not compiled against the game or tested in game. Check the "Hook:" lines in LogOutput.log.

0.57.2: new plugin IDs. Settings are now in vector2080.fs12.cfg and vector2080.wingman.cfg. Not compiled against the game or tested in game.

0.57.1: the Internal Cannon slot in the loadout screen now offers the game's 25mm in place of the 20mm. Not compiled against the game or tested in game. Send the "25mm" lines in LogOutput.log if it still shows 20mm.

0.57.0: the internal gun now uses the game's own 25mm (from the T/A-30 Compass gun pod) in place of the hand-set values of 0.55.0: ammunition, rate of fire and ammo count are the game's. Not compiled against the game or tested in game. Send the "25mm" lines in LogOutput.log.

0.56.2: fixes the 0.56.1 build error (duplicate name 'Magenta'). Not compiled against the game or tested in game.

0.56.1: DAS keys no longer clash with ASQ-239 (/) or the wingman (. and ,). Zoom is now =, window size -, target boxes 0. Palette stays '. Not compiled against the game or tested in game.

0.56.0: DAS overhaul. Sharper picture that stays steady as you turn your head, automatic gain, edge sharpening, shaded hot targets, white hot / black hot / ironbow ('), zoom x1 x2 x4 (/), large window (.), target boxes with name and range (,). Settings under "DAS". Not compiled against the game or tested in game. If it costs frame rate, lower Resolution or FrameRate.

0.55.0: the internal gun is now a 25mm GAU-22/A (3300 rpm, 1040 m/s, 181 rounds, heavier rounds, double damage), and the muzzle sits lower and further inboard, in the middle of the gun port. The gun port settings moved to "Gun port 25mm" in the config file. Not compiled against the game or tested in game. Send the "25mm" lines in LogOutput.log.

0.54.6: the in-game name is now F-35A. Not compiled against the game or tested in game.

0.54.5: gear legs drop off only when the game reports that gear broken (GearBreakaway under "Damage", on by default). Not compiled against the game or tested in game.

0.54.4: gear drop-off is off by default, because it dropped sound gear on spawn. The cause is still written to LogOutput.log ("Gear break cause:"). Setting: GearBreakage under "Damage". Not compiled against the game or tested in game.

0.54.3: fixes gear legs dropping off a sound aircraft. Not compiled against the game or tested in game. If a leg still falls, or stays on when broken, send the "Gear" lines in LogOutput.log.

0.54.2: the cockpit display is fitted to the screen face measured from the model, and sits about 6 mm deeper so it no longer floats in front of its frame. Not compiled against the game or tested in game.

0.54.1: the nose lamps go dark when the nose gear breaks off, instead of following the loose leg. Install.cmd shows the right version. Not compiled against the game or tested in game.

0.54.0: gear legs now break off with the game's gear, parts that come away get a push and tumble, and the display fills the screen (PCD FillScreen). Not compiled against the game or tested in game. Send the "Gear fields:" line in LogOutput.log if a broken leg stays on.

0.53.0: thermal now paints aircraft, vehicles, ships and missiles white, without needing an extra shader. Terrain hides targets behind it. Not compiled against the game or tested in game. Send the "DAS thermal:" lines in LogOutput.log if targets stay dark.

0.52.0: night vision now uses the same square window as thermal, so only the square sees through and the cockpit around it stays solid. The DAS Brightness setting is gone. Not compiled against the game or tested in game.

0.51.0: thermal is now a square window in the middle of the screen that sees through your own aircraft, with the normal cockpit around it. Not compiled against the game or tested in game. Check the "DAS" lines in LogOutput.log.

0.50.3: SW and AP on the display now sit inside their arrows. Not compiled against the game or tested in game.

0.50.2: brighter lit formation strips. Not compiled against the game or tested in game.

0.50.1: green formation strips moved onto the pale strips painted on the skin, two behind each intake and one on each fin. Not compiled against the game or tested in game.

0.50.0: look-through modes remade after War Thunder. ] cycles off, night vision and thermal (white hot). Your own weapons and exhaust are now hidden and your shadow stays. Not compiled against the game or tested in game. Check the "DAS" lines in LogOutput.log.

0.49.0: built-in look-through view replaces the Oculus Optical Systems support. In cockpit view press ] to cycle off, white and green. Uninstall Oculus Optical Systems, or the F-35 may show in its feed. Not compiled against the game or tested in game. Check the "DAS" lines in LogOutput.log.

0.48.0: green formation strip lights, two on each side of the forward fuselage and one on each fin. Lit with the gear down, dark with it raised. Not compiled against the game or tested in game.

0.47.0: wingtip stores now roll downward, below and outboard of the rails (0.46.0 rolled them up over the rails). The loose pieces that floated under each wingtip are hidden. Not compiled against the game or tested in game.

0.46.0: the wing pylons move 0.5 m outward (3.35 to 3.85 m from centre). Wingtip stores are rolled 45 degrees to match the canted rails and sit against the rail face. Not compiled against the game or tested in game.

0.45.0: the ICAWS page shows live engine health, available thrust, throttle, flight control health, airframe condition, fuel, flares, G and angle of attack, names damaged and lost sections, and lights SEAT/CANOPY. ICAWS FAIL, BATT FAIL, ENGINE FIRE, GENER FAIL and REFUEL SYS have no data source yet and light only on TEST. Not compiled against the game or tested in game.

0.44.0: arresting hook. The game's own TailHook is copied from a carrier aircraft, so deployment and wire catching follow the game. If none can be copied, the hook animation follows the landing gear and does not catch wires. New settings under "Tail hook". Not compiled against the game or tested in game. Check the "Hook:" lines in LogOutput.log.

0.43.1: the aircraft symbols on the cockpit display are redrawn as an F-35A outline. Not compiled against the game or tested in game.

0.43.0: the SMS page is replaced by WING, a drone wingman management page (position plot, four status boxes, LAUNCH and ATTACK / RECALL). The SMS tab is now TSD. Not compiled against the game or tested in game.

0.42.0: cockpit display rebuilt to the reference layout (ICAWS, TSD, TWD, SMS, top data strip). Older pages open from MENU (systems), DLINK> (wingmen), JAMMER (EW), ASR (camera), HUD and PHM. COM, NAV, ADF, XPDR, CRS, wind and some side labels are fixed artwork. New setting PCD/Stretch. Not compiled against the game or tested in game.

0.41.0: new look for the cockpit display (filled portals, solid page tabs, soft keys, sharper text, Bahnschrift font where Windows has it). Same pages, layout and tap areas. Not compiled against the game or tested in game.

0.40.0.4: the Aggressor paint now covers the skin of a spawned jet, not only the hangar preview. Not compiled against the game or tested in game. Check the "Livery:" lines in LogOutput.log.

0.40.0.3: the hangar's Livery list is now USAF Gray and Aggressor. Not compiled against the game or tested in game.

0.40.0.2: adds an Aggressor entry to the hangar's Livery list (grey splinter scheme, textures built into the DLL). The other liveries are unchanged. Not compiled against the game or tested in game. Check the "Livery:" lines in LogOutput.log.

0.40.0: air-to-air refuelling with Mercator Family (github.com/jptecr2314/Mercator-Family), installed separately with its Blueprinter requirement. The F-35 takes fuel from the KC-75 boom through a door on the spine behind the canopy. Hold REFUEL in the radial menu and choose Request Refueling; the door opens within about 400 m once cleared. Not compiled against the game or tested in game. Check the "Refuel:" lines in LogOutput.log.

0.39.0: the F135 burns 50% less fuel, dry and afterburner, with unchanged thrust (FuelBurnMultiplier under "Engine"). Not compiled against the game or tested in game. Check the "F135:" lines in LogOutput.log.

0.38.0: the E-9 AWACS add-on is removed. Install.cmd deletes F35A.Awacs.dll from the game. Older AWACS notes below no longer apply.

0.37.1: test build. Logs the E-9 once a second for 40 s after it spawns (lines starting "REC") to find why it crashes. Does not fix the crash.

0.37.0: drones keep at least 150 m over the ground (MinHeight) and only go low to dodge a missile they cannot jam or laser, then rejoin. The E-9 jams radar missiles aimed at you or at it, spawns with its radome and jammers, keeps patrolling if you are lost, and dives only when hit or when two or more missiles it cannot jam are coming. Infrared missiles cannot be jammed. Not compiled against the game or tested in game.

0.36.0: AWACS support (F35A.Awacs.dll). Needs Poeing Pack (github.com/neurotecgamerpl/NO-Poeing-Pack), installed separately. Press the apostrophe key to call an E-9; press it again for bearing and range. It orbits away from enemy units and moves back if they get close. Single player or host only. Settings are in vector2080.awacs.cfg. Not compiled against the game or tested in game.

0.35.0: more realistic pilot in outside views: rebuilt helmet, visor, oxygen mask and hose, survival vest with pouches, harness, G-suit pockets, boot laces and cloth folds. Same seating position. Not compiled against the game or tested in game.

0.34.0: strike drones now pick one of AAM-29, IRM-S2 or AGM-48. AGM-68, PAB-80LR, MMSR-4 and the GlideRatio setting are removed. Not compiled against the game or tested in game.

0.33.0: wingman AI. Drones pull up to avoid the ground. Radar missiles, AGMs and PAB-80LR glide bombs are fired from formation; infrared missiles send the drone in close. Drones leave for good when you land, and if you are shot down or eject they attack nearby enemies, then self-destruct. Each strike drone takes one random set: AAM-29, MMSR-4, AGM-48, AGM-68 or PAB-80LR. New settings RevengeRange and GlideRatio. Not compiled against the game or tested in game. Check the "Drone weapons available" line in LogOutput.log.

0.32.0: the built-in helmet see-through is removed (the ] key, the HMD settings and the HMD button on the SYS page). For look-through, install Oculus Optical Systems (github.com/Domiyaaa/Oculus-Optical-Systems-Mod) and press F9 in cockpit view. It is optional and not included. The F-35 now keeps its own skin out of the Oculus feed, and keeps the hidden FS-12 skin out of its outlines of other F-35s. Not compiled against the game or tested in game. Check the "Oculus" lines in LogOutput.log.

0.31.0: the SMS page on the cockpit display is now WING: each drone's job and distance, a plot of where they are, and LAUNCH and ATTACK / RECALL buttons. Not compiled or tested in game.

0.30.0: four wingmen. Press . four times: strike, EW, strike, EW. Strike drones carry mixed air and ground weapons; EW drones jam radar missiles and enemy radars. A drone still throws itself in front of a missile that nothing else will stop. Settings are in vector2080.wingman.cfg. Not compiled or tested in game.

0.29.1: removes a build warning and shows the right version number while building and installing.

0.29.0: the FS-12 drawing in the damage display is replaced by an F-35A one that turns amber, red, then faint red as sections are damaged and lost. Not compiled or tested in game. Check the "Status" lines in LogOutput.log.

0.28.0: the 451,000-triangle model again, with the textures kept uncompressed at full resolution. Code is otherwise the same as 0.27.0. Not compiled or tested in game.

0.27.0: the model is back to 681,000 triangles, with uncompressed textures and small-part shadows. DIRCM range is 5 km (new config key "EngageRange"), with a 0.3 s pause before it moves to the next missile. Not compiled or tested in game.

0.26.0: performance. Model cut from 681,000 to 451,000 triangles, textures compressed, small parts cast no shadows, and per-frame searches and allocations removed (mainly Bay stores and part break checks). Cockpit display redraws 15 times a second, HMD rescans twice a second. Not compiled or tested in game. Run build.ps1, then Install.cmd.

0.25.1 restores a line 0.25.0 deleted by mistake: bay rack fitting, external pylon display, stealth signature and gun alignment. Not tested in game.

0.25.0 removes the AIM-280. The internal bay racks for ErogeWeaponPack stay. Not tested in game.

0.24.1 fixes the build error in Aim280Fit.cs (duplicate name Frame). Not tested in game.

0.24.0 adds internal bay racks for ErogeWeaponPack weapons that fit the F-35 (AIM-120D x4 and GBU-39 x6 per bay side, among others) and hides the pack's other racks from the bay. Not tested in game. Check the "Bay stores" lines in LogOutput.log.

0.23.0 fits the six AIM-280s inside the bay using the airframe's measurements, and adds a six-round AIM-280 rack for the wing pylons. RackDrop under "AIM-280" moves them down, or up if negative. Not tested in game.

0.22.1 renames the new missile to AIM-280. Its settings and log lines are now under "AIM-280". Not tested in game.

0.22.0 adds the AIM-280: six per internal bay side, heat seeker, hit-to-kill, Mach 5 limit. Settings are under "AIM-280" in the config file. Not tested in game. Check the "AIM-280" lines in LogOutput.log.

0.21.0: display startup sequence (click to skip, or set StartupAnimation=false) and a standby flight display on the small lower screen. Not tested in game.

0.20.1: removed the ' key that switched back to the FS-12 display.

0.20.0: new F-35 MFD. Four portals with a small page under each: ICAWS, TSD, TWD, SMS, FLT, TFLIR, EW, SYS. Hold Right Ctrl and left click: page name opens the page list, EXP widens, a small page swaps up. Not tested in game.

0.19.6: fixes the duplicate network prefab error and the debris flash light error. Copied Unity errors are now labelled as coming from the game or any mod. Not tested in game.

0.19.5: removed all of the mod's own smoke and flame effects, including grey damage smoke and the debris blast particles. The game's own effects are not touched. Not tested in game.

0.19.4: removed the orange fire and black smoke trails from damaged and broken-off sections. Damaged sections still give thin grey smoke. Not tested in game.

0.19.3: helmet see-through now also hides the copies of the airframe drawn by the world camera, which stayed solid. Not tested in game.

0.19.2: fainter helmet see-through outline with far fewer lines. New "HMD" settings OutlineStrength and OutlineCreaseAngle replace GhostOpacity and GhostCreaseAngle.

0.19.1: damaged parts keep their original colour. Tears and holes are unchanged. Run Install.cmd with the game closed.

0.18.0 gives the F-35 its own damage model: toughness and break point per section, and the skin is torn open where it is hit, with ribs visible inside. Also fixes a nav light error thrown while parts broke off. Hitboxes are still the donor's. Not tested in game. Run build.ps1, then Install.cmd.

0.17.1: a launched drone now appears about 700 m behind and to one side, then flies in to form up (JoinDistance in the wingman config).

0.17.0 adds a loyal wingman drone (F35A.Wingman.dll). Single player or host only.
  .  launches a drone (above 60 m, two per sortie).
  ,  sends drones at your selected target; press again to call them back.
In escort a drone burns down missiles homing on you (3 each) and flies into one the laser cannot finish.
The drone is the game's Q-4D. For the Hydra drone, install Hydra and set Drone = P_MiniDrone1 in
BepInEx/config/vector2080.wingman.cfg. Formation flight is assisted, not pure aerodynamics.
Spawn and AI calls follow GrabowMar's WingCommand (MIT licence).

0.16.0 gives the Vector its own F-35A icon and description in place of the FS-12's, and replaces the pilot with a detailed model: visored helmet, oxygen mask and hose, vest, harness, G-suit, gloves and boots. Check the hangar tile, the encyclopedia entry and the map icon. The "Identity" lines in LogOutput.log list what was replaced.

F-35A Vector 2080    |    First flight prototype 0.15.0

0.15.0 shows a jammer page on the cockpit display while the ASQ-239 has a threat: each target with bearing, range, state and jam strength, plus power draw, capacitor and noise. With a target selected the camera stays and a short list replaces the flight portal. Also stops a weapon that fails to attach from leaving an AI aircraft half spawned. Settings are under "Fixes". Compiled only against hand-written stand-ins, not tested in game. Check "Spawn guard" lines in LogOutput.log.

0.14.0 adds AN/ASQ-239 electronic warfare. It warns of radars painting you, jams them and incoming radar missiles, and adds protective noise while doing so. The / key cycles off, auto (4 targets) and max (8 targets, including hostile radars that have not painted you). Infrared missiles are unaffected. Settings are under "ASQ-239". Unity errors are now copied to LogOutput.log. Compiled only against hand-written stand-ins, not tested in game. Check the "ASQ-239" and "Unity error" lines.

0.13.0 replaces the FS-12 screen in cockpit view with an F-35 style panoramic display: flight, tactical map, and stores and systems. With a target selected the right half shows the game's targeting camera. The ' key switches back to the FS-12 screen. Settings are under "PCD" in the config file. Compiled only against hand-written stand-ins, not tested in game. Check the "PCD" lines in LogOutput.log.

0.12.0: broken-off parts explode then shatter when they hit the ground. Flares release automatically against infrared missiles homing on you; the ; key switches it. The DIRCM beam is slimmer with a bright core; range, kill time and power are unchanged. Settings are under "Damage", "Auto flares" and "DIRCM". Not tested in game.

0.11.1 fixes the aircraft tipping over and breaking apart on spawn in 0.11.0. Hitboxes, joints and part positions are the FS-12's again. The F-35 skin still breaks away in sections; both fins and stabilators go with the aft side sections. F-35 shaped hitboxes are not in this version. Not tested in game.

0.11.0 gives the F-35 its own destructible airframe: F-35 hitboxes and skin on the game's parts, twin fins with their own rudders, stabilators mounted on the tail. Flight behaviour is meant to stay as before. OwnAirframe=false under "Damage" turns it off. Not tested in game. Single player only. Check the "Airframe" lines in LogOutput.log.

0.10.1 writes BepInEx\vector_fs12_parts.txt, a listing of the FS-12 parts and their settings, when the game loads. It changes nothing in play.

0.10.0 reworks damage. Damaged wings and tail get torn holes that grow in number. Control surfaces stop moving below 30% health (visual only). Engine part damage lowers dry and afterburner thrust, radar part damage lowers radar range and slows the DIRCM, and a badly hit cockpit drops the threat overlay. Warnings appear as parts are damaged. Each can be turned off under "Damage" in the config file. Compiled only as a partial check against hand-written stand-ins, not tested in game. Check the "Vector damage" lines in LogOutput.log.

0.9.0 adds a helmet threat overlay: in cockpit view, missiles homing on you get a box with range and time to impact, or an edge arrow when out of view. Press [ to switch it. Settings are under "Threat overlay" in the config file. Not yet tested in game.

0.8.0 keeps the original afterburner, raises engine thrust 35% and upgrades the radar to APG-85 (150 km against a 0.01 RCS target, line of sight still applies). Settings are under "Engine" and "Radar" in the config file. Compiled against stand-in game references, not yet tested in game. Check "Engine", "Afterburner", "APG-85" lines in LogOutput.log.

0.7.0 cuts DIRCM capacitor use by 90% (now 1% of a normal game laser; new config key "CapacitorUse" replaces "PowerUse") and adds helmet see-through: press ] in cockpit view, then look down or to the side. Settings are under "HMD" in the config file. Compiled against stand-in game references, not yet tested in game. Check "HMD" and "DIRCM" lines in LogOutput.log.

0.6.0 adds a laser DIRCM in the sensor window under the nose. It destroys missiles homing on you within 3 km after about 2 s of beam, drawing 10% of a normal game laser's power. It sees forward, sideways and below, not above or behind. Backslash switches it on and off. Range, time, power use and key are under "DIRCM" in the config file. Not yet tested in game. Extract the whole ZIP and run Install.cmd with the game closed. Check the "DIRCM" lines in LogOutput.log.

0.5.0 seats a pilot in the external and hangar views, holds the internal gun muzzle in the gun port every frame and before every round, and adds smoke and fire to damaged and torn-off wings and tail surfaces. A rudder now leaves with its fin. Gun position is under "Gun port" in the config file. Check the "Gun" and "Vector pilot" lines in LogOutput.log.

0.4.1 fixes wings and tail vanishing in cockpit view: distant airframe parts are now drawn by the world camera. Not yet tested in game. Check the "Vector camera" and "Vector cockpit airframe" lines in LogOutput.log.

0.4.0 carries 128 flares, raises built-in ECM jamming intensity by 50% and cuts its power draw by 80%, moves the gun muzzle back into the gun port and turns the nose wheel, fork and piston with ground steering. Compiled against stand-in game references, not yet tested in game. Check lines starting "Upgrade:" and "Vector gun aligned" in LogOutput.log. MuzzleForward in the config file moves the muzzle along the nose. Test in single player.

0.3.0 adds Left and Right slots for each internal bay alongside the combined one; a combined slot and its halves block each other. Reselect the Vector loadout once. Fins, rudders and stabilators now break away with their parts, damaged surfaces darken where the game exposes part health, and tail hitboxes are fitted where the donor parts allow it. Compiled against stand-in game references, not yet tested in game. Turn split slots off with SplitBays in the config file. Check Bay, Damage part, Tail mapping and Vector damage lines in LogOutput.log. Test in single player.

0.2.0 fixes the landing gear struts, which stayed folded inside the fuselage while the wheels dropped (compiled against stand-in game references, not yet tested in game). The canopy now turns on its real front hinge, with eased 3.5 second travel. The internal bay offers missile and bomb racks from the game's weapon list, up to 8 x 2.4 x 1.6 m (length, width, height). Large stores may clip through the belly. Limits and canopy time are in BepInEx\config\vector2080.fs12.cfg after the first launch. Lines starting "Bay:" in LogOutput.log list the bay positions, what was added and what was too large. Test in single player.

0.1.9 limits main doors to 86 degrees. The canopy clears aft with drag and leaves the aircraft camera layer controls on ejection. Check in slow motion and cycle gear in single player.

0.1.8 uses sloped door hinges, fixed-axis flight controls and a detachable canopy. RCS is 0.0010 clean plus 0.00225 per occupied external mount up to 0.0100. Test in single player.

0.1.7 restores original Blender main doors with no station avoidance. Check the lights with empty and loaded wings. Check flame placement from the side and rear at full throttle. The first damage pass splits wing skins and control surfaces for native wing separation. It uses four outer wing boxes per side measured from the Unity F35A_Registration prefab when both native wing parts support direct box replacement. Check Wing mapping and Unity wing boxes active in LogOutput.log. Without activation the stock hitboxes remain. Other damage systems still use the FS-12. Test single-player only. Run testWing.py with NumPy after rebuilding.

0.1.6 moves navigation lights to the wing edges and tracks the landing light with the nose piston. Verify the Vector lights line in LogOutput.log. Check with lights on and off and during gear cycling.  The right stick follows pitch and roll, and the left lever follows throttle. Look down in cockpit view to check travel.

0.1.5 adds an independent pilot eye, F-35 wingtip assemblies and revised external station anchors. It retains gear, canopy and nozzle references across aircraft initialization. Check both empty and loaded stations in the hangar. Check the cockpit panel and forward view on the runway. For diagnosis, look for Vector external stations, Template gears and Vector cockpit in LogOutput.log.

0.1.4 splits the flare cover along its centre seam. Both halves rotate 82 degrees outward. The gun cover opens on projectile spawn or a gun station firing update, stays open for 0.48 seconds after the final shot and closes over 0.2 seconds. Test a single cannon burst and a flare release in external view. Look for Door bindings and Cannon discharge received in the game log. Run testDoors.py with NumPy after rebuilding to check hinge motion.

0.1.3 uses the F-35 cockpit and a live donor display surface. Exterior glass is tinted and hidden from the pilot camera. Thrust vectoring is set to zero on the Vector clone. The native afterburner effects follow engine power. Verify the cockpit screen, idle and full power rear views, stationary tire contact, taxi and retraction. The log reports fixed-axis turbojet count, burner renderer names and cockpit bindings.

Preview meshes inherit the selection layer and stay visible with gear down. Donor pylons stay under loadout control. Check the Preview exterior and Loadout-controlled lines in the log.

Vector now joins FS-12 hangar lists for selection and spawn checks. Install.cmd verifies the previous 0.1.6 or 0.1.7 build and keeps a backup next to the DLL. Check the Vector 2080 Selection line in BepInEx\LogOutput.log for availability at the selected base.

Extract the zip and run Install.cmd with the game closed. Alternatively, copy only F35A.Vector.dll to the game's BepInEx\plugins folder. Keep older Reborn files separate. No new Blueprinter pack is required. Remove only F35A.Vector.dll to uninstall while the game is closed.

Test in single player. Adding an aircraft to the list can shift network indices. Remove the plugin before multiplayer. Use a temporary mission that allows all aircraft. Look for F-35A Vector 2080 and FS-12. Check both in external view. Try taxi, rotation, roll, gear cycle, cockpit view, and landing. If the aircraft is missing or behaves incorrectly, keep BepInEx\LogOutput.log and the latest Player.log before restarting.

This experimental build uses FS-12 flight model, tactical display, core hitboxes, weapons and performance. The new exterior uses the source model at its original scale. Alignment, damage visuals, cockpit transitions, control directions, livery, animation timing and FPS need in-game testing. Gear travel uses a fixed 2.5 seconds. The flaperons use gear and roll inputs, nozzle uses throttle and both bays share the largest donor door opening. Wheel rotation follows the donor tire speed. Visual strut travel uses runway raycasts. Steering and actual contact physics remain donor-based. No custom LODs. No 2080 performance changes yet.

Rebuild from the workspace source with Blender 5.3 in background mode on F35A_Reborn.blend using export.py, then run build.ps1 with a .NET SDK installed and verify.py with Python 3. The DLL embeds the mesh archive. The game supplies the donor at runtime.









