& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /out:Harekaze.exe Harekaze.cs Monitor.cs Overlay.cs
if ($LASTEXITCODE) { throw "Build failed" }
