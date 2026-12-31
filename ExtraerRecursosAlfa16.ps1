param([Parameter(Mandatory=$true)][string]$Ejecutable)
$ErrorActionPreference='Stop'
$archivo=(Resolve-Path -LiteralPath $Ejecutable).Path
$esperado='DCC8E4CF55D84877FAA8092209A420A6C6C856406FA2EEEFE36031D5848DF0A0'
if ((Get-FileHash -LiteralPath $archivo -Algorithm SHA256).Hash -ne $esperado) { throw 'El ejecutable no coincide con la Alfa 1.6 publicada.' }
$destino=Join-Path $PSScriptRoot 'recursos'
[IO.Directory]::CreateDirectory($destino) | Out-Null
$assembly=[Reflection.Assembly]::LoadFile($archivo)
$recursos=@('pkhax025.zip','curaAlfa11.wav','Paso423.class','lector024.zip','mgba.zip','0.zip','1.zip','2.zip','3.zip','4.zip','Adapter.class','Trainer13.class','WildFive.class','ShinyWild3DS.class','pokevial442.ips','PokeVialHeartGold.exe','ShinyEsmeralda.exe','ShinyHeartGold.exe','KiraPatchDS-MIT.txt','KiraPatch-MIT.txt','Python-PSF.txt','PyInstaller-COPYING.txt','PKHeX.Core.dll','sprites41.zip','ds46.zip','az46.zip','shiny46.zip','ds46.tar.xz','azsrc46.tar.xz','Azahar-GPL.txt','lime-input49.zip','melon411.zip','citra411.zip','melonsrc411.zip','melon-license411.txt','3dsconv.zip','inicio429.gif','spray116.wav','pokemon-hd.zip','huevo-home.png')
foreach($nombre in $recursos){
 $salida=Join-Path $destino $(if($nombre -eq '3.zip'){'sw426.zip'}else{$nombre})
 if(Test-Path -LiteralPath $salida){continue}
 $entrada=$assembly.GetManifestResourceStream($nombre)
 if($null -eq $entrada){throw "Recurso ausente: $nombre"}
 try{$f=[IO.File]::Open($salida,[IO.FileMode]::CreateNew);try{$entrada.CopyTo($f)}finally{$f.Dispose()}}finally{$entrada.Dispose()}
}
Write-Output 'Recursos extraídos. Consulta la procedencia y las licencias antes de redistribuirlos.'
