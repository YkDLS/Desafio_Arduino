using System;

namespace Arduino
{
    // Cada bit corresponde a um LED: bit 0 ao dispositivo 1, bit 7 ao 8.
    internal sealed class ArduinoBLL
    {
        private int estado;

        public int Estado { get { return estado; } }

        public bool EstaLigado(int dispositivo)
        {
            ValidarDispositivo(dispositivo);
            return (estado & (1 << (dispositivo - 1))) != 0;
        }

        public void Definir(int dispositivo, bool ligado)
        {
            ValidarDispositivo(dispositivo);
            int mascara = 1 << (dispositivo - 1);
            estado = ligado ? estado | mascara : estado & ~mascara;
        }

        public string MostrarBits()
        {
            return Convert.ToString(estado, 2).PadLeft(8, '0');
        }

        private static void ValidarDispositivo(int dispositivo)
        {
            if (dispositivo < 1 || dispositivo > 8)
                throw new ArgumentOutOfRangeException("dispositivo");
        }
    }
}
