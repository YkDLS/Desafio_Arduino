# Automação de oito LEDs com Wokwi

Projeto do desafio de Arduino do 2º bimestre de Prática de Programação, **feito junto com o [Wokwi](https://wokwi.com/)**, o simulador em que o circuito e o Arduino Uno rodam, sem precisar de placa física.

Um aplicativo Windows Forms em C# liga e desliga oito LEDs do Arduino simulado e registra cada comando em um banco SQLite, com data, hora, dispositivo e ação.

## Como funciona

```text
Aplicativo C#  ──TCP 127.0.0.1:4000──▶  Wokwi (Arduino Uno)  ──▶  8 LEDs
      │
      └──▶ SQLite (automacao.db)
```

Cada comando é uma linha no formato `número:estado`. Por exemplo, `3:1` liga o LED 3 e `3:0` o desliga. Os LEDs 1 a 8 usam os pinos digitais 2 a 9, cada um com um resistor de 220 Ω.

## O que o Wokwi faz no projeto

| Arquivo | Função |
| --- | --- |
| `Wokwi/diagram.json` | Circuito: Arduino Uno, LEDs, resistores e fios. |
| `Wokwi/sketch.ino` | Código que roda no Arduino simulado. |
| `Wokwi/Automacao8Leds.hex` | Firmware compilado que o simulador carrega. |
| `Wokwi/wokwi.toml` | Aponta o firmware e abre a porta serial na TCP 4000. |

## Como executar

Requisitos: Windows 10 ou 11, VS Code e a extensão **Wokwi Simulator** instalada e ativada.

1. Abra a pasta `Wokwi` no VS Code.
2. Pressione `F1` e execute **Wokwi: Start Simulator**. Mantenha a aba do simulador visível.
3. Baixe o `Automacao.exe` na [última Release](https://github.com/YkDLS/Desafio_Arduino/releases/latest) e abra o arquivo.
4. Clique em **Conectar** e aguarde a sincronização inicial.
5. Use os botões e confira os LEDs no Wokwi e o histórico na janela do aplicativo.

Não é preciso escolher uma porta COM.

## Histórico no banco

O arquivo `automacao.db` é criado na pasta do executável. Para consultar:

```sql
SELECT id, data_hora, dispositivo, acao FROM acoes ORDER BY id DESC;
```

O registro indica que o comando foi enviado. Para confirmar que o LED mudou, observe o circuito no Wokwi.

## Tecnologias

C# (Windows Forms, .NET Framework 4.8), Arduino, Wokwi e SQLite.

## Mais detalhes

Veja [PROJETO.md](PROJETO.md) para a arquitetura, os arquivos, o protocolo e as verificações.
