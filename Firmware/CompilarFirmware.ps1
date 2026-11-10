$ErrorActionPreference = 'Stop'
$ferramentas = 'C:\Program Files\Labcenter Electronics\Proteus 9 Demonstration\Tools'
$arduino = Join-Path $ferramentas 'ARDUINO'
$avr = Join-Path $arduino 'hardware\tools\avr\bin'
$core = Join-Path $arduino 'hardware\arduino\avr\cores\arduino'
$variante = Join-Path $arduino 'hardware\arduino\avr\variants\standard'
$mksketch = Join-Path $arduino 'mksketch.exe'
$make = Join-Path $ferramentas 'MAKE\make.exe'
$codigo = Join-Path $PSScriptRoot 'Automacao8Leds\Automacao8Leds.ino'
$saida = Join-Path $PSScriptRoot 'Automacao8Leds\Automacao8Leds.hex'
$wokwi = Join-Path (Split-Path $PSScriptRoot -Parent) 'Wokwi\Automacao8Leds.hex'
$wokwiSketch = Join-Path (Split-Path $PSScriptRoot -Parent) 'Wokwi\sketch.ino'

foreach ($arquivo in @($mksketch, $make, $codigo)) {
    if (-not (Test-Path -LiteralPath $arquivo)) { throw "Arquivo não encontrado: $arquivo" }
}

$build = Join-Path $env:TEMP ('Automacao8LedsBuild-' + [guid]::NewGuid().ToString('N'))
$tempRaiz = [IO.Path]::GetFullPath($env:TEMP).TrimEnd([IO.Path]::DirectorySeparatorChar)
$caminho = [IO.Path]::GetFullPath($build)
if (-not $caminho.StartsWith($tempRaiz + [IO.Path]::DirectorySeparatorChar,
    [StringComparison]::OrdinalIgnoreCase)) { throw 'Pasta temporária fora do diretório esperado.' }

$pathAnterior = $env:PATH
New-Item -ItemType Directory -Path $build | Out-Null
try {
    $ino = Join-Path $build 'Automacao8Leds.ino'
    $cpp = Join-Path $build 'Automacao8Leds.cpp'
    Copy-Item -LiteralPath $codigo -Destination $ino
    & $mksketch -A $arduino -C uno -M $build -O $cpp $ino
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao preparar o sketch.' }

    $env:PATH = $avr + ';' + (Split-Path $make -Parent) + ';' + $pathAnterior
    & $make -C $build -f Makefile AR=avr-ar CC=avr-gcc --no-print-directory
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o núcleo Arduino.' }

    # O mksketch gera um #line com barras invertidas do Windows, inválido no GCC.
    $texto = [IO.File]::ReadAllText($cpp)
    $texto = [Text.RegularExpressions.Regex]::Replace($texto,
        '(?m)^#line 1 "[^"]*Automacao8Leds\.ino"', '#line 1 "Automacao8Leds.ino"')
    [IO.File]::WriteAllText($cpp, $texto, [Text.Encoding]::UTF8)

    & (Join-Path $avr 'avr-g++.exe') -c -g -Os -std=gnu++11 -fpermissive -fno-exceptions `
        -ffunction-sections -fdata-sections -fno-threadsafe-statics -mmcu=atmega328p `
        -DF_CPU=16000000L -DARDUINO=1081 -DARDUINO_AVR_UNO -DARDUINO_ARCH_AVR `
        -I $core -I $variante $cpp -o (Join-Path $build 'Automacao8Leds.o')
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o sketch.' }

    $elf = Join-Path $build 'Automacao8Leds.elf'
    & (Join-Path $avr 'avr-gcc.exe') -Os '-Wl,--gc-sections' -mmcu=atmega328p `
        -o $elf (Join-Path $build 'Automacao8Leds.o') (Join-Path $build 'arduino.a') -lm
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao vincular o firmware.' }

    $hex = Join-Path $build 'Automacao8Leds.hex'
    & (Join-Path $avr 'avr-objcopy.exe') -O ihex -R .eeprom $elf $hex
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao gerar o arquivo HEX.' }
    & (Join-Path $avr 'avr-size.exe') $elf
    Copy-Item -LiteralPath $hex -Destination $saida -Force
    if (Test-Path -LiteralPath (Split-Path $wokwi -Parent)) {
        Copy-Item -LiteralPath $hex -Destination $wokwi -Force
        Copy-Item -LiteralPath $codigo -Destination $wokwiSketch -Force
    }
    Write-Host "Firmware compilado: $saida"
} finally {
    $env:PATH = $pathAnterior
    if (Test-Path -LiteralPath $build) { Remove-Item -LiteralPath $build -Recurse -Force }
}
