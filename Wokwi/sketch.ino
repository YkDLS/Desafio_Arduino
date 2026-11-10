// Protocolo da Aula09: "numero:estado\n" (ex.: "3:1\n" liga o LED 3).
// LED 1..8 nos pinos digitais 2..9, com resistor de 220 ohms em série.
const byte PRIMEIRO_PINO = 2;
char comando[6];
byte posicao = 0;
bool descartar = false;

void setup() {
  for (byte i = 0; i < 8; i++) {
    pinMode(PRIMEIRO_PINO + i, OUTPUT);
    digitalWrite(PRIMEIRO_PINO + i, LOW);
  }
  Serial.begin(9600);
  Serial.println("READY");
}

void loop() {
  while (Serial.available() > 0) {
    char caractere = (char)Serial.read();
    if (caractere == '\r') continue;
    if (caractere == '\n') {
      comando[posicao] = '\0';
      if (!descartar && posicao == 3 && comando[0] >= '1' && comando[0] <= '8' &&
          comando[1] == ':' && (comando[2] == '0' || comando[2] == '1')) {
        byte pino = PRIMEIRO_PINO + (comando[0] - '1');
        digitalWrite(pino, comando[2] == '1' ? HIGH : LOW);
        Serial.print("OK ");
        Serial.print(comando[0]);
        Serial.print(':');
        Serial.println(comando[2]);
      }
      posicao = 0;
      descartar = false;
    } else if (descartar) {
      continue;
    } else if (posicao < sizeof(comando) - 1) {
      comando[posicao++] = caractere;
    } else {
      // Descarta um comando maior que o formato esperado.
      posicao = 0;
      descartar = true;
    }
  }
}
