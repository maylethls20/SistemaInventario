namespace SistemaInventario.Servicios.Resultados
{
    public sealed class ResultadoOperacion
    {
        public bool Exitoso { get; }

        public IReadOnlyList<string> Errores { get; }

        private ResultadoOperacion(bool exitoso, string[] errores)
        {
            Exitoso = exitoso;
            Errores = Array.AsReadOnly(errores.ToArray());
        }

        public static ResultadoOperacion Correcto()
        {
            return new ResultadoOperacion(
                true,
                Array.Empty<string>());
        }

        public static ResultadoOperacion Fallido(params string[] errores)
        {
            return new ResultadoOperacion(false, errores);
        }
    }
}