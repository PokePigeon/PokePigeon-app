# PokePigeon Alfa 1.6 — fuentes del lanzador

Este directorio contiene las fuentes C# y el script de compilación del lanzador de la versión Alfa 1.6, junto con fuentes disponibles de herramientas auxiliares. El código propio de PokePigeon se distribuye bajo GPL-3.0-only. Los componentes de terceros conservan sus licencias y derechos originales, incluidos los avisos MIT de KiraPatch. La licencia del código no cambia los derechos de imágenes, logotipos o marcas de terceros.

## Compilación del lanzador

Se necesita Windows de 64 bits, .NET Framework 4 y PowerShell. El script de compilación usa el compilador de .NET Framework incluido en Windows. El ejecutable de Alfa 1.6 se distribuye en Releases. Tras descargarlo, ejecutar:

```powershell
powershell -ExecutionPolicy Bypass -File .\ExtraerRecursosAlfa16.ps1 -Ejecutable "C:\ruta\PokePigeon-Windows.exe"
powershell -ExecutionPolicy Bypass -File .\CompilarAlfa16Nuevo.ps1
```

La extracción comprueba la huella SHA-256 de la versión publicada y recupera los recursos integrados. Los binarios externos conservan sus licencias y pueden necesitar sus propios entornos de ejecución. El resultado no tiene por qué coincidir byte por byte con el ejecutable publicado.

## Alcance y fuentes externas

Se incluyen las fuentes disponibles del lanzador, adaptadores Java y scripts Python. Parte de las herramientas empaquetadas siguen siendo binarios de terceros. Esta entrega **no constituye todavía una recopilación completa de las fuentes correspondientes de todos los componentes**. En particular, están pendientes de identificar y verificar las versiones exactas de PKHeX, ZX, pkNX, KM Editor, Lime3DS, Citra y las herramientas del conversor. No se deben suponer equivalentes las versiones actuales de sus repositorios. El código fuente de algunos emuladores se incluye dentro del ejecutable como recursos; sus respectivas licencias siguen aplicándose.

No se incluyen ROM, partidas, claves ni perfiles de usuario. Para participar, usa únicamente tus propios archivos de juego.
