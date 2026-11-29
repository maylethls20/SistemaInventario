namespace SistemaInventario.Pruebas;

// No abren conexiones: comprueban la barrera que se ejecuta antes de EnsureDeletedAsync.
public sealed class PruebasProteccionBaseDatos
{
    [Theory]
    [InlineData("Server=localhost;Database=SistemaInventarioDB;Application Name=Pruebas")]
    [InlineData("Server=ServidorPruebas;Database=SistemaInventarioDB")]
    [InlineData("Server=localhost;Database=SistemaInventarioDB;User Id=Pruebas")]
    [InlineData("Server=localhost;Database=SistemaInventarioDB;Password=Pruebas")]
    [InlineData("Server=localhost;Database=SistemaInventarioPruebasRespaldo")]
    [InlineData("Server=localhost;Database=master;Application Name=Pruebas")]
    [InlineData("Server=localhost;Application Name=Pruebas")]
    public void RechazaOtraBaseAunqueLaCadenaContengaPruebas(string cadena)
    {
        Assert.Throws<InvalidOperationException>(() => BaseDatosPruebas.ValidarBasePruebas(cadena));
    }

    [Theory]
    [InlineData("Server=localhost;Database=SistemaInventarioPruebas")]
    [InlineData("Server=localhost;Initial Catalog=sistemainventariopruebas")]
    public void AceptaElNombreExactoDeLaBaseAutorizada(string cadena)
    {
        BaseDatosPruebas.ValidarBasePruebas(cadena);
    }
}
