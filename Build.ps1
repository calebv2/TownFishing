param(
 [string]$References="$PSScriptRoot/References",
 [string]$Editor="C:/Program Files/Unity/Hub/Editor/2020.3.23f1/Editor"
)
$References=(Resolve-Path -LiteralPath $References -ErrorAction Stop).Path
$ErrorActionPreference='Stop'
$compiler=(Join-Path $Editor "Data/Tools/Roslyn/csc.exe")
New-Item -ItemType Directory -Path "$PSScriptRoot/bin" -Force | Out-Null
foreach($role in 'Client','Server') {
 $arguments=@('/nologo','/target:library','/langversion:latest','/nostdlib+','/optimize+','/deterministic+',('/define:'+$role.ToUpperInvariant()),('/out:"'+$PSScriptRoot+'/bin/TownFishing.'+$role+'.dll"'))
 $arguments+=Get-ChildItem $References -Filter '*.dll' | ForEach-Object {'/reference:"'+$_.FullName+'"'}
 $arguments+=Get-ChildItem "$PSScriptRoot/Common" -Filter '*.cs' | ForEach-Object {'"'+$_.FullName+'"'}
 $arguments+=Get-ChildItem "$PSScriptRoot/$role" -Recurse -Filter '*.cs' | Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } | ForEach-Object {'"'+$_.FullName+'"'}
 if($role -eq 'Client') {$arguments+=('/resource:"'+$PSScriptRoot+'/Client/TownFishing.Visuals",TownFishing.Visuals')}
 $rsp="$PSScriptRoot/bin/$role.rsp"
 Set-Content -LiteralPath $rsp -Value $arguments
 & $compiler ('@'+$rsp)
 if($LASTEXITCODE -ne 0) {throw "$role build failed"}
 Write-Output "$role build passed"
}


