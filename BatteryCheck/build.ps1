$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$rt=(Get-Item "$env:windir\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll" | Select-Object -First 1).FullName
$refs=@($rt,"$fx\System.Runtime.WindowsRuntime.dll","$fx\System.Runtime.InteropServices.WindowsRuntime.dll")
foreach($name in 'Foundation','Media','Graphics','Storage','Globalization'){ $refs+="$env:windir\System32\WinMetadata\Windows.$name.winmd" }
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /out:BatteryCheck.exe ("/reference:"+($refs -join ",")) BatteryCheck.cs Devices.cs
if($LASTEXITCODE){throw 'Compilation failed'}

