$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
New-Item -ItemType Directory -Force -Path build-2.3 | Out-Null
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32manifest:LinkDesk.manifest /win32icon:LinkDesk.ico /resource:LinkDesk.ico,LinkDesk.ico /out:build-2.3\LinkDesk.exe LinkDesk.cs MainPanel.cs Language.cs
if($LASTEXITCODE){throw "compile failed"}
Set-Location build-2.3
foreach($arg in 'ui','test','check'){
 $p=Start-Process -FilePath "$pwd\LinkDesk.exe" -WorkingDirectory $pwd.Path -ArgumentList $arg -WindowStyle Hidden -Wait -PassThru
 "$arg $(Get-Content "$arg.log")"
 if($p.ExitCode){throw "$arg failed"}
}
} finally { Pop-Location }
