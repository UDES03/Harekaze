& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /win32manifest:app.manifest /out:Harekaze.exe Harekaze.cs Monitor.cs Overlay.cs Desktop.cs Frames.cs Network.cs Energy.cs
if ($LASTEXITCODE) { throw "Build failed" }
