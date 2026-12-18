$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$rt=(Get-Item "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll" | Select-Object -First 1).FullName
$refs=@($rt,"$fx\System.Runtime.WindowsRuntime.dll","$fx\System.Runtime.InteropServices.WindowsRuntime.dll")
foreach($name in 'Foundation','Media','Graphics','Storage','Globalization'){ $refs+="$env:windir\System32\WinMetadata\Windows.$name.winmd" }
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:Harekaze.ico /main:Harekaze /resource:Harekaze.ico,Harekaze.ico /reference:System.Management.dll /define:HAREKAZE ("/reference:"+($refs -join ",")) /platform:x64 /win32manifest:app.manifest /resource:Sakura.png,Sakura.png /resource:Companion.png,Companion.png /resource:Perch.png,Perch.png /out:Harekaze.exe Harekaze.cs UiStrings.cs Backup.cs SensorWall.cs Daylight.cs Dock.cs DockStyles.cs Diagnostics.cs Monitor.cs Mixer.cs Insights.cs Overlay.cs Desktop.cs Frames.cs Network.cs Connection.cs Energy.cs Reliability.cs Settings.cs Analytics.cs Sessions.cs Pickers.cs AutoOverlay.cs BatteryStrip.cs AeroTabs.cs Aero.cs Theme.cs Rog.cs Peripherals.cs BatteryCheck\BatteryCheck.cs BatteryCheck\Devices.cs
if($LASTEXITCODE){throw "Build failed"}
& "$fx\csc.exe" /nologo /target:winexe /win32icon:Harekaze.ico /platform:x64 /reference:Microsoft.CSharp.dll /resource:Harekaze.exe,app /out:HarekazeSetup.exe Setup.cs
if($LASTEXITCODE){throw "Setup build failed"}
