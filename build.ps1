param([string]$Game="C:\Program Files (x86)\Steam\steamapps\common\Nuclear Option")
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$managed="$Game\NuclearOption_Data\Managed"
$refs=@("mscorlib","System","System.Core","netstandard","Assembly-CSharp","Mirage","UnityEngine","UnityEngine.CoreModule","UnityEngine.ImageConversionModule","UnityEngine.PhysicsModule","UnityEngine.VehiclesModule","UnityEngine.AudioModule","UnityEngine.AnimationModule","UnityEngine.ParticleSystemModule","UnityEngine.InputLegacyModule","UnityEngine.IMGUIModule","UnityEngine.TextRenderingModule","UnityEngine.UI","UnityEngine.UIModule")|ForEach-Object {"/reference:$managed\$_.dll"}
$compiler=Get-ChildItem "$env:ProgramFiles\dotnet\sdk\*\Roslyn\bincore\csc.dll"|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& dotnet $compiler.FullName /nologo /nostdlib /target:library /optimize+ @refs "/reference:$Game\BepInEx\core\BepInEx.dll" "/reference:$Game\BepInEx\core\0Harmony.dll" /resource:Airframe.bin,Airframe /resource:Lod.bin,Lod /resource:Icon.png,Icon /resource:BootJet.png,BootJet /out:F35A.Vector.dll Vector.cs Systems.cs Stations.cs Details.cs WingDamage.cs TailDamage.cs Refinements.cs Bay.cs AryxStores.cs BayEnvelope.cs BayCavity.cs StationLists.cs GroundSensor.cs Upgrades.cs CockpitView.cs Pilot.cs Identity.cs GunPort.cs BulletPass.cs Gun25.cs Cannon25.cs Effects.cs Dircm.cs DircmManual.cs HudStyle.cs Performance.cs Threats.cs Damage.cs Tears.cs Airframe.cs Debris.cs AutoFlare.cs Pcd.cs Mfd.cs RefPcd.cs Asq239.cs ErrorWatch.cs SpawnGuard.cs AiGuard.cs BayStores.cs StatusArt.cs Compat.cs Livery.cs Hook.cs Formation.cs Das.cs DasThermal.cs DasHot.cs DasSymbols.cs NatoIcons.cs Breakage.cs Lod.cs Vapor.cs SonicBoom.cs Wounds.cs Orphans.cs Leaks.cs HeatHaze.cs Breakup.cs KeepParts.cs Engine.cs Rear.cs BayDoors.cs TailColliders.cs WingStrike.cs BreakEdges.cs Crash.cs NozzleGlow.cs Vaporize.cs Exposure.cs Strays.cs Grid.cs TailControl.cs PodPaint.cs Designator.cs
if($LASTEXITCODE){throw "Build failed"}





# The loyal wingman is built separately. If it fails, the aircraft still installs.
Remove-Item F35A.Wingman.dll -ErrorAction SilentlyContinue
$extra=@("Mirage.SocketLayer","UniTask","Assembly-CSharp-firstpass")|Where-Object {Test-Path "$managed\$_.dll"}|ForEach-Object {"/reference:$managed\$_.dll"}
& dotnet $compiler.FullName /nologo /nostdlib /target:library /optimize+ @refs @extra "/reference:$Game\BepInEx\core\BepInEx.dll" /out:F35A.Wingman.dll Wingman.cs
if($LASTEXITCODE){Write-Host "WINGMAN BUILD FAILED. The F-35 itself built correctly. Send build.log."}
exit 0
