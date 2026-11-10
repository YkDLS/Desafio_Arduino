# Automação de oito LEDs

**[Documentação completa do projeto](PROJETO.md)** — arquitetura, instalação, simulação, protocolo, banco de dados, compilação e solução de problemas.

Projeto do desafio do segundo bimestre. O aplicativo Windows Forms envia comandos pela porta serial para ligar ou desligar oito LEDs e grava cada comando enviado em um banco SQLite, com data, hora, dispositivo e ação. O histórico das 100 ações mais recentes aparece na própria tela.

## Arquivos

- `Arduino.sln`: solução C# baseada no projeto Automação da Aula09.
- `Arduino/`: aplicativo Windows Forms e acesso ao SQLite.
- `Firmware/Automacao8Leds/Automacao8Leds.ino`: código do Arduino.
- `Firmware/Automacao8Leds/Automacao8Leds.hex`: firmware já compilado para Arduino Uno (ATmega328P, 16 MHz).
- `Firmware/CompilarFirmware.ps1`: recompila o `.hex` com as ferramentas AVR instaladas com o Proteus.
- `Firmware/GravarNoArduino.ps1`: grava o firmware no Arduino Uno pela porta COM.
- `Wokwi/`: circuito virtual com oito LEDs, firmware compilado e porta TCP para o programa C#.
- `Arduino/SimuladorWeb.cs` e `Arduino/SimuladorWeb.html`: simulação apenas visual no navegador.
- `Tests/Verificar.cs`: verificação da lógica dos oito bits e da persistência do banco.

## Executar o aplicativo

1. Execute `dist/Automacao.exe` a partir de uma pasta em que o usuário possa gravar arquivos. O banco `automacao.db` será criado automaticamente ao lado do executável. Se compilar o projeto, a saída padrão é `Arduino/bin/Release/Automacao.exe`.
2. Se quiser recompilar, abra `Arduino.sln` no Visual Studio e compile em **Release / Any CPU**. O projeto fixa a plataforma do executável em x86.
3. Inicie o circuito no Wokwi conforme a seção seguinte. No aplicativo, escolha **Wokwi online (VS Code)** e clique em **Conectar**. Também é possível usar uma porta COM para Arduino físico ou Proteus licenciado.
4. Aguarde a sincronização inicial. O aplicativo envia `1:0` a `8:0`, apaga todos os LEDs e registra essas oito ações no banco.
5. Use **Ligar/Desligar** em cada LED. **Desligar todos** registra um desligamento para cada LED que estava ligado.

Para testar apenas a interface sem Wokwi, selecione **Simulação no navegador**. Essa opção abre LEDs visuais em uma página local e não executa o firmware Arduino.

O programa usa o SQLite nativo do Windows (`winsqlite3.dll`), disponível no Windows 10 e 11. Não requer Access, servidor de banco de dados ou pacote NuGet. O arquivo `automacao.db` pode ser aberto em qualquer visualizador SQLite.

## Simulação online sem Arduino físico

O projeto está pronto para o **Wokwi Simulator no VS Code**. O Wokwi simula o Arduino Uno e os oito LEDs pela internet; sua extensão oferece uma porta serial TCP local que o aplicativo C# usa para enviar os comandos. Não é necessário Proteus nem VSPE nesse caminho.

1. Instale a extensão oficial [Wokwi Simulator para VS Code](https://marketplace.visualstudio.com/items?itemName=Wokwi.wokwi-vscode). Na primeira utilização, use o comando **Wokwi: Request a new License** na paleta de comandos do VS Code e siga a ativação. O fornecedor oferece um período de avaliação de 30 dias.
2. Abra a pasta `Automacao/Wokwi` no VS Code. Os arquivos `diagram.json`, `wokwi.toml` e `Automacao8Leds.hex` já estão configurados.
3. Pressione `F1`, execute **Wokwi: Start Simulator** e mantenha a aba da simulação visível. O arquivo `wokwi.toml` ativa o servidor serial RFC2217 na porta TCP 4000.
4. Execute `Automacao.exe`, selecione **Wokwi online (VS Code)** e clique em **Conectar**. Os oito LEDs virtuais responderão aos botões; cada comando enviado aparecerá no histórico SQLite.

Se quiser apenas testar os LEDs no navegador, abra [um novo projeto Arduino Uno no Wokwi](https://wokwi.com/projects/new/arduino-uno), copie o conteúdo de `Wokwi/sketch.ino` e `Wokwi/diagram.json` para as abas correspondentes. Após iniciar a simulação, digite comandos como `3:1` e `3:0` no monitor serial. **O navegador sozinho não expõe a porta TCP usada pelo programa C#**; para apresentar o fluxo completo com C# e SQLite, use a extensão do VS Code.

## Montagem com Arduino físico

1. Conecte um Arduino Uno ao USB e identifique sua porta COM. Para gravar o firmware já compilado, execute no PowerShell, dentro da pasta `Firmware`:

   ```powershell
   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\GravarNoArduino.ps1 -Porta COM5
   ```

   Troque `COM5` pela porta da placa. O script usa o `avrdude` incluído na instalação local do Proteus. Também é possível carregar o arquivo `.ino` na Arduino IDE.

   Se alterar o código `.ino`, execute `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\CompilarFirmware.ps1` dentro da pasta `Firmware` antes de gravar novamente. A opção `Bypass` vale apenas para esse processo do PowerShell.
2. Ligue o anodo de cada LED ao pino correspondente **por um resistor de 220 Ω**; ligue o catodo ao GND.

| LED | Pino digital |
| --- | --- |
| 1 | 2 |
| 2 | 3 |
| 3 | 4 |
| 4 | 5 |
| 5 | 6 |
| 6 | 7 |
| 7 | 8 |
| 8 | 9 |

3. Conecte o Arduino ao computador por USB. No aplicativo, escolha a porta COM atribuída ao Arduino. Para hardware físico, não é necessário VSPE.

## Simulação com Proteus e VSPE

1. Monte um Arduino Uno, oito LEDs e oito resistores de 220 Ω no Proteus, seguindo a tabela de pinos acima. Todos os catodos vão ao GND.
2. No VSPE, crie um par de portas seriais virtuais, por exemplo COM5 e COM6.
3. Adicione um componente **COMPIM** ao circuito. Configure-o para COM6, 9600 baud, 8 bits de dados, sem paridade e 1 bit de parada. Ligue o TXD do COMPIM ao RX (pino digital 0) do Arduino e una os GNDs. Para comunicação bidirecional opcional, ligue também o TX (pino 1) do Arduino ao RXD do COMPIM.
4. Configure `Firmware/Automacao8Leds/Automacao8Leds.hex` como arquivo de programa do Arduino no Proteus. Inicie a simulação.
5. No aplicativo C#, escolha COM5 e clique em **Conectar**.

O protocolo é uma linha ASCII `n:estado\n`, em que `n` vai de 1 a 8 e `estado` é `1` para ligar ou `0` para desligar. A velocidade é 9600 baud. O firmware rejeita comandos fora desse formato.

**Limite da instalação atual:** o Proteus 9 Demonstration instalado neste computador não permite salvar um circuito próprio nem simular um projeto próprio com microcontrolador. Para esse caminho, é necessária uma versão/licença que permita a simulação; a montagem com Arduino físico não depende do Proteus. Se o VSPE estiver sem licença, um par pode ser criado manualmente na interface, mas uma configuração salva não pode ser carregada.

## Banco de dados

O aplicativo cria a tabela abaixo na primeira execução:

```sql
CREATE TABLE IF NOT EXISTS acoes (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    data_hora TEXT NOT NULL,
    dispositivo INTEGER NOT NULL CHECK (dispositivo BETWEEN 1 AND 8),
    acao TEXT NOT NULL CHECK (acao IN ('Ligar', 'Desligar'))
);
```

Para consultar todos os registros em um visualizador SQLite:

```sql
SELECT id, data_hora, dispositivo, acao FROM acoes ORDER BY id DESC;
```

`data_hora` usa o horário local do computador no formato `AAAA-MM-DD HH:MM:SS`. O aplicativo altera a tela após escrever o comando na conexão, sem aguardar confirmação do firmware. Se a gravação falhar, ele informa o erro e desconecta para que o estado físico seja conferido antes de continuar.

