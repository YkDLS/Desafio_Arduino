# Documentação do projeto de automação de oito LEDs

## Objetivo

O projeto atende ao desafio do segundo bimestre: um frontend C# controla o ligar e desligar de oito LEDs distintos de um Arduino Uno simulado, e registra data, hora, dispositivo e ação em SQLite. A conexão do aplicativo é exclusivamente com o Wokwi para VS Code.

## Componentes e arquivos

| Arquivo ou pasta | Função |
| --- | --- |
| `Arduino.sln` e `Arduino/Arduino.csproj` | Solução e configuração do aplicativo Windows Forms. |
| `Arduino/Program.cs` | Inicia a aplicação e abre a janela. |
| `Arduino/ArduinoIHM.cs` | Cria a tela, trata os botões, envia comandos e mostra o histórico. |
| `Arduino/ArduinoBLL.cs` | Guarda o estado dos oito LEDs como oito bits. |
| `Arduino/WokwiTcp.cs` | Conecta ao servidor serial RFC2217 do Wokwi por TCP. |
| `Arduino/SQLiteLog.cs` | Cria o banco SQLite e grava ou consulta as ações. |
| `Wokwi/diagram.json` | Define visualmente o Uno, oito LEDs, resistores e fios. |
| `Wokwi/wokwi.toml` | Aponta para o firmware e abre a porta TCP 4000. |
| `Wokwi/sketch.ino` | Código fonte executado pelo Arduino simulado. |
| `Wokwi/Automacao8Leds.hex` | Firmware compilado que o Wokwi carrega. |
| `Firmware/CompilarFirmware.ps1` | Recompila o firmware após alterações no código Arduino. |
| `Tests/` | Verificações de estado, SQLite, interface e comunicação TCP. |
| `dist/Automacao.exe` | Aplicativo pronto para executar. |

O circuito é representado em JSON e pode ser visto no editor visual do Wokwi. O comportamento do microcontrolador é escrito no sketch Arduino (`.ino`), baseado em C++. O Wokwi executa o `.hex` compilado a partir desse código.

## Fluxo de um comando

1. O usuário clica em **Ligar** ou **Desligar** para um LED.
2. `ArduinoIHM` monta uma linha ASCII `n:estado\n`, onde `n` vai de 1 a 8, `1` liga e `0` desliga. Exemplo: `3:1` liga o LED 3.
3. `WokwiTcp` envia a linha a `127.0.0.1:4000`, usando a serial RFC2217 exposta pelo Wokwi.
4. O firmware lê a linha pela serial a 9600 baud, valida o formato e usa `digitalWrite` no pino correspondente.
5. A interface atualiza o estado mostrado e `SQLiteLog` grava data e hora locais, dispositivo e ação.

Os LEDs 1 a 8 estão ligados aos pinos digitais 2 a 9, respectivamente, cada um com resistor de 220 Ω em série e catodo no GND. O firmware escreve `READY` ao iniciar e `OK n:estado` para um comando válido. A interface não aguarda esse `OK` antes de registrar a ação: o histórico comprova o envio do comando pela conexão, enquanto o LED no Wokwi mostra sua execução.

Ao conectar, o aplicativo envia `1:0` até `8:0` para começar com todos apagados. Esses oito comandos também entram no histórico. **Desligar todos** envia um comando apenas para cada LED que estiver ligado.

## Execução

Requisitos: Windows 10/11, VS Code e extensão **Wokwi Simulator** instalada e ativada. A pasta do executável deve permitir a criação de `automacao.db`.

1. Abra a pasta `Wokwi` no VS Code.
2. Pressione `F1` e execute **Wokwi: Start Simulator**. Mantenha a aba **Simulator** visível.
3. Abra `dist/Automacao.exe` e clique em **Conectar**.
4. Aguarde cerca de dois segundos; então ligue e desligue os LEDs e confira o histórico.

O Wokwi no navegador permite testar o sketch digitando comandos no monitor serial, mas a integração com o aplicativo C# usa a extensão do VS Code e sua porta TCP local.

## Banco de dados

O aplicativo cria `automacao.db` ao lado de `Automacao.exe`. O campo `data_hora` combina data e hora locais no formato `AAAA-MM-DD HH:MM:SS`. A tela mostra os 100 registros mais recentes; o banco mantém o histórico completo.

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

Abra `Arduino.sln` no Visual Studio e compile em **Release / Any CPU**; o executável é produzido em `Arduino/bin/Release/Automacao.exe`. Também é possível usar o MSBuild do Windows:

```powershell
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe' .\Arduino.sln /t:Build /p:Configuration=Release
```

Se alterar o sketch, execute `Firmware/CompilarFirmware.ps1` para atualizar o `.hex` e reinicie o simulador. O script depende das ferramentas AVR locais indicadas dentro dele.

Os testes em `Tests/` cobrem lógica dos bits, persistência SQLite e envio TCP. A validação final para apresentação é abrir o Wokwi, conectar o aplicativo, alternar os oito LEDs e conferir os registros na tela ou com a consulta SQL acima.

## Problemas comuns

| Sintoma | Verificação |
| --- | --- |
| Não conecta | Inicie o simulador no VS Code e confira se a porta TCP 4000 está livre. |
| Conecta, mas LEDs não respondem | Mantenha a aba **Simulator** visível; reinicie a simulação e confira `READY` e `OK n:estado` no monitor serial. |
| Erro de licença do Wokwi | Ative a licença ou avaliação na extensão. |
| Falha ao criar `automacao.db` | Execute o aplicativo em uma pasta com permissão de gravação. |
