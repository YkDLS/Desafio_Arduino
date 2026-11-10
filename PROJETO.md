# Projeto: automação de oito LEDs

Este projeto do segundo bimestre usa uma aplicação Windows Forms em C# para controlar oito LEDs. O Arduino Uno pode ser simulado no Wokwi ou usado fisicamente. Cada comando enviado é salvo em SQLite com data, hora, dispositivo e ação. Para verificar apenas a interface, há uma simulação visual local no navegador.

## Recursos

- Controle individual dos LEDs 1 a 8 e botão para desligar todos.
- Estado em oito bits, do LED 8 ao LED 1.
- Histórico das 100 ações mais recentes na interface; histórico completo no banco.
- Conexão com Wokwi por TCP/RFC2217, com Arduino físico por porta COM ou com a simulação visual no navegador.
- Criação automática do arquivo `automacao.db` ao lado do executável.

## Estrutura

| Caminho | Função |
| --- | --- |
| `Arduino.sln`, `Arduino/Arduino.csproj` | Solução e projeto Windows Forms .NET Framework 4.0, x86. |
| `Arduino/ArduinoIHM.cs` | Tela, botões, conexão, estado e histórico. |
| `Arduino/ArduinoBLL.cs` | Estado dos LEDs em uma máscara de oito bits. |
| `Arduino/SQLiteLog.cs` | Persistência SQLite pelo `winsqlite3.dll` do Windows. |
| `Arduino/WokwiTcp.cs` | Comunicação serial RFC2217 com o Wokwi. |
| `Arduino/SimuladorWeb.cs`, `Arduino/SimuladorWeb.html` | Página local com LEDs visuais. |
| `Firmware/Automacao8Leds/` | Sketch `.ino` e firmware `.hex` do Arduino Uno. |
| `Wokwi/` | Circuito virtual, firmware e configuração da porta TCP 4000. |
| `Tests/` | Programas de verificação do projeto. |
| `dist/` | Executável pronto para uso e sua página de simulação visual. |

## Execução com Wokwi, sem Arduino físico

Requer Windows 10/11, VS Code e a extensão oficial [Wokwi Simulator](https://marketplace.visualstudio.com/items?itemName=Wokwi.wokwi-vscode) com licença ou avaliação válida. Não requer Proteus nem VSPE.

1. Abra a pasta `Wokwi` no VS Code.
2. Pressione `F1` e execute **Wokwi: Start Simulator**. Deixe a aba **Simulator** visível. `wokwi.toml` expõe a serial do Uno em `127.0.0.1:4000`.
3. Abra `dist/Automacao.exe` (versão pronta) ou compile e abra `Arduino/bin/Release/Automacao.exe`.
4. Selecione **Wokwi online (VS Code)** em **Conexão** e clique em **Conectar**.
5. Aguarde a sincronização inicial e use os botões para ligar e desligar os LEDs. Confira os LEDs no circuito e as ações na tabela do aplicativo.

O firmware escreve `READY` ao iniciar e `OK n:estado` ao receber um comando válido. Se o simulador estava pausado ou seu firmware foi alterado, pare e inicie a simulação novamente.

O [Wokwi no navegador](https://wokwi.com/projects/new/arduino-uno) aceita a cópia de `Wokwi/sketch.ino` e `Wokwi/diagram.json`; nesse modo, os comandos são digitados no monitor serial do navegador. Para integrar o aplicativo C# e o SQLite, use a extensão para VS Code e sua porta TCP.

## Simulação visual no navegador

Selecione **Simulação no navegador** e clique em **Conectar**. O aplicativo abre uma página local que mostra os oito LEDs seguindo os botões. Esse modo **não executa o firmware Arduino**; ele serve para visualizar a interface sem o Wokwi. O histórico também é gravado no SQLite.

## Arduino Uno físico

Os LEDs 1 a 8 usam, respectivamente, os pinos digitais 2 a 9. Ligue cada anodo ao pino correspondente **por um resistor de 220 Ω** e cada catodo ao GND. Carregue `Firmware/Automacao8Leds/Automacao8Leds.ino` pela Arduino IDE ou grave o `.hex` com o script abaixo, se as ferramentas AVR usadas por ele estiverem instaladas. No aplicativo, escolha a porta COM da placa.

| LED | Pino | LED | Pino |
| --- | ---: | --- | ---: |
| 1 | 2 | 5 | 6 |
| 2 | 3 | 6 | 7 |
| 3 | 4 | 7 | 8 |
| 4 | 5 | 8 | 9 |

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Firmware\GravarNoArduino.ps1 -Porta COM5
```

Troque `COM5` pela porta correta. O script aponta para o `avrdude` da instalação local do Proteus; ajuste o caminho se usar outras ferramentas AVR. O Proteus não precisa estar aberto para gravar o Uno.

## Protocolo e fluxo

O aplicativo envia linhas ASCII `n:estado\n`: `n` vale de 1 a 8, `estado=1` liga e `estado=0` desliga. Exemplo: `3:1` liga o LED 3. A serial usa 9600 baud, 8 bits de dados, sem paridade e 1 bit de parada. O firmware ignora comandos malformados.

Ao conectar, a aplicação envia `1:0` até `8:0` para iniciar com todos os LEDs apagados; as oito ações entram no histórico. Após escrever cada comando na conexão, ela atualiza o estado exibido e registra a ação. O registro confirma o envio pela conexão, **não a execução pelo firmware**: a aplicação não espera o `OK` do Arduino. Se a escrita ou o banco falhar, a aplicação desconecta e solicita a conferência dos LEDs.

## SQLite

O aplicativo usa `winsqlite3.dll`, fornecida com Windows 10/11. Não exige Access, servidor ou pacote NuGet. O arquivo `automacao.db` é criado na mesma pasta que `Automacao.exe`; a pasta precisa permitir gravação. O campo `data_hora` usa o horário local do computador no formato `AAAA-MM-DD HH:MM:SS`.

```sql
CREATE TABLE IF NOT EXISTS acoes (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    data_hora TEXT NOT NULL,
    dispositivo INTEGER NOT NULL CHECK (dispositivo BETWEEN 1 AND 8),
    acao TEXT NOT NULL CHECK (acao IN ('Ligar', 'Desligar'))
);

SELECT id, data_hora, dispositivo, acao FROM acoes ORDER BY id DESC;
```

## Compilação e verificação

Abra `Arduino.sln` no Visual Studio e compile **Release / Any CPU**; o projeto fixa a plataforma do executável em x86. O resultado fica em `Arduino/bin/Release/Automacao.exe` com `SimuladorWeb.html`. No Windows, também é possível compilar com:

```powershell
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe' .\Arduino.sln /p:Configuration=Release
```

O `.hex` já está incluído. Para recompilar após mudar o `.ino`, execute `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Firmware\CompilarFirmware.ps1`. Esse script depende das ferramentas AVR da instalação local do Proteus 9 Demonstration e copia o `.hex` para `Wokwi/`. Ajuste os caminhos do script se usar outro compilador; reinicie o simulador depois da compilação.

Os programas em `Tests/` verificam a lógica dos bits, a persistência SQLite, a abertura da interface e partes da conexão com o Wokwi. O teste final é conectar ao simulador, alternar os oito LEDs, conferir o circuito e examinar os registros na tela ou no banco.

## Solução de problemas

| Sintoma | Ação |
| --- | --- |
| `INVALID LICENSE` no Wokwi | Ative a licença/avaliação pela extensão oficial. A simulação visual no navegador dispensa essa extensão. |
| Não conecta ao Wokwi | Inicie **Wokwi: Start Simulator** e verifique se a porta TCP 4000 está livre. |
| Conecta, mas LEDs não acendem | Mantenha a aba **Simulator** visível, reinicie a simulação e confira `READY`/`OK n:estado` na serial. |
| Falha na criação de `automacao.db` | Execute em uma pasta onde o usuário possa gravar arquivos. |
| Porta COM não aparece | Conecte a placa, instale seu driver e clique em **Atualizar portas**. |

O Proteus 9 Demonstration não simula circuitos próprios com microcontrolador. Uma edição com essa função pode usar um par de portas virtuais do VSPE e um COMPIM em 9600 8N1, com TXD do COMPIM ligado ao RX (pino 0) do Uno e GND comum.
