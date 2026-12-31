param([string]$Salida = 'outputs\PokePigeon-Alfa1.6.exe')
$ErrorActionPreference = 'Stop'
$destino = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $Salida))
if (Test-Path -LiteralPath $destino) { throw 'El destino ya existe. Usa -Salida con un nombre nuevo.' }
$null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destino))
$dir = Join-Path $PSScriptRoot 'recursos'
$archivos = 'pkhax025.zip','curaAlfa11.wav','Paso423.class','lector024.zip','mgba.zip','0.zip','1.zip','2.zip','sw426.zip','4.zip','Adapter.class','Trainer13.class','WildFive.class','ShinyWild3DS.class','pokevial442.ips','PokeVialHeartGold.exe','ShinyEsmeralda.exe','ShinyHeartGold.exe','KiraPatchDS-MIT.txt','KiraPatch-MIT.txt','Python-PSF.txt','PyInstaller-COPYING.txt','PKHeX.Core.dll','sprites41.zip','ds46.zip','az46.zip','shiny46.zip','ds46.tar.xz','azsrc46.tar.xz','Azahar-GPL.txt','lime-input49.zip','melon411.zip','citra411.zip','melonsrc411.zip','melon-license411.txt','3dsconv.zip','inicio429.gif','spray116.wav','pokemon-hd.zip','huevo-home.png'
$recursos = foreach ($archivo in $archivos) {
    $nombre = if ($archivo -eq 'sw426.zip') { '3.zip' } else { $archivo }
    "/resource:$dir\$archivo,$nombre"
}
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe "/win32icon:$dir\icono-prealfa01.ico" /r:System.Xml.Linq.dll /r:System.Web.Extensions.dll "/r:$dir\PKHeX.Core.dll" /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll @recursos "/out:$destino" "$PSScriptRoot\VialLive022.cs" "$PSScriptRoot\herramientas\PokeVial3DSCaptura.cs" "$PSScriptRoot\herramientas\PokeVial3DSContexto.cs" "$PSScriptRoot\herramientas\PokeVial3DSControles.cs" "$PSScriptRoot\herramientas\PokeVial3DSGdb.cs" "$PSScriptRoot\herramientas\PokeVial3DSMandoSDL.cs" "$PSScriptRoot\herramientas\PokeVial3DSRegistros.cs" "$PSScriptRoot\herramientas\PokeVial3DSConfirmacion.cs" "$PSScriptRoot\herramientas\PokeVial3DSCoordinador023.cs" "$PSScriptRoot\herramientas\Seleccion3DS023.cs" "$PSScriptRoot\Copias502.cs" "$PSScriptRoot\ControlAlfa14.cs" "$PSScriptRoot\ArranqueDS14.cs" "$PSScriptRoot\Repel021.cs" "$PSScriptRoot\Pasos115.cs" "$PSScriptRoot\herramientas\Seleccion5DS023.cs" "$PSScriptRoot\PerfilDS020.cs" "$PSScriptRoot\Cura115.cs" "$PSScriptRoot\Proceso115.cs" "$PSScriptRoot\VAlfa16Nuevo.cs" "$PSScriptRoot\ActualizacionesAlfa16.cs" "$PSScriptRoot\ConsolaTarjetaAlfa10.cs" "$PSScriptRoot\PalomasBorde14.cs" "$PSScriptRoot\Vial022.cs" "$PSScriptRoot\AtajosGba023.cs" "$PSScriptRoot\SonidoAlfa11.cs" "$PSScriptRoot\BorrarPartidas500.cs" "$PSScriptRoot\ShinyHeartGold437.cs" "$PSScriptRoot\ShinyOro435.cs" "$PSScriptRoot\ShinyEsmeralda436.cs" "$PSScriptRoot\GameBoyAlfa15.cs" "$PSScriptRoot\PresetsAlfa15.cs" "$PSScriptRoot\Switch024.cs" "$PSScriptRoot\EditorAlfa11.cs" "$PSScriptRoot\PanelHuevos421.cs" "$PSScriptRoot\Paso116.cs"
if ($LASTEXITCODE -ne 0) { throw 'Error de compilacion' }

































