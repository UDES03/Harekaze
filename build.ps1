& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /out:Harekaze.exe Harekaze.cs
if ($LASTEXITCODE) { throw "Build failed" }
