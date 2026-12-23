param([string]$Editor='C:/Program Files/Unity/Hub/Editor/2020.3.23f1/Editor')
$ErrorActionPreference='Stop'
$src=Split-Path $PSScriptRoot
$bin=Join-Path $src 'bin/Tests'
[void][IO.Directory]::CreateDirectory($bin)
$compiler=Join-Path $Editor 'Data/Tools/Roslyn/csc.exe'
$mono=Join-Path $Editor 'Data/MonoBleedingEdge/bin/mono.exe'
foreach($name in 'Experience','Catch','Cast','Wand','Lava'){
    $files=@("$PSScriptRoot/${name}Checks.cs")
    switch($name){
        'Experience' { $files+=('FishingSession','FishingRules','FishingPhase','FishingEscapeReason','FishingFoodValues') | ForEach-Object { "$src/Server/TownFishing/$_.cs" } }
        'Catch' { $files+="$src/Common/FishingCatchHold.cs" }
        'Wand' { $files+="$src/Client/TownFishing/FishingWandInput.cs" }
        'Cast' { $files+="$src/Common/FishingCast.cs" }
        'Lava' { $files+=('FishingLavaSettings','FishingLootOdds','FishingLootCategory','FishingSession','FishingRules','FishingPhase','FishingEscapeReason') | ForEach-Object { "$src/Server/TownFishing/$_.cs" } }
    }
    $exe=Join-Path $bin "$name.exe"
    & $compiler /nologo /target:exe /langversion:latest /nostdlib+ "/reference:$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/mscorlib.dll" "/reference:$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/System.Core.dll" "/out:$exe" $files
    if($LASTEXITCODE -ne 0){throw "$name failed to compile"}
    & $mono $exe
    if($LASTEXITCODE -ne 0){throw "$name regression failed"}
}
