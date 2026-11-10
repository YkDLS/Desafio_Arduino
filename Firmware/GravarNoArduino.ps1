param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^COM[0-9]+$')]
    [string]$Porta
)

$ErrorActionPreference = 'Stop'
$ferramentas = 'C:\Program Files\Labcenter Electronics\Proteus 9 Demonstration\Tools\ARDUINO\hardware\tools\avr'
$avrdude = Join-Path $ferramentas 'bin\avrdude.exe'
$configuracao = Join-Path $ferramentas 'etc\avrdude.conf'
$firmware = Join-Path $PSScriptRoot 'Automacao8Leds\Automacao8Leds.hex'

foreach ($arquivo in @($avrdude, $configuracao, $firmware)) {
    if (-not (Test-Path -LiteralPath $arquivo)) {
        throw "Arquivo necessário não encontrado: $arquivo"
    }
}

$temporario = [IO.Path]::GetTempFileName()
try {
    # O gravador AVR antigo não lida bem com caminhos que contêm '°'.
    Copy-Item -LiteralPath $firmware -Destination $temporario -Force
    Write-Host "Gravando $firmware no Arduino Uno conectado em $Porta..."
    & $avrdude "-C$configuracao" -v -patmega328p -carduino "-P$Porta" -b115200 -D "-Uflash:w:$temporario:i"
    if ($LASTEXITCODE -ne 0) {
        throw "A gravação falhou (código $LASTEXITCODE). Confira a porta COM e o modelo da placa."
    }
} finally {
    Remove-Item -LiteralPath $temporario -ErrorAction SilentlyContinue
}
Write-Host 'Gravação concluída.'
