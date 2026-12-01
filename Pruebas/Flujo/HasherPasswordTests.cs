using Abstracciones.Seguridad;

namespace Pruebas;

/// <summary>
/// Pruebas unitarias de HasherPassword. Es una función pura: no requiere Moq ni base de datos.
/// </summary>
public class HasherPasswordTests
{
    [Fact]
    public void Hashear_NoDevuelveContrasenaEnTextoPlano()
    {
        // Arrange
        const string clave = "MiClaveSecreta2026!";

        // Act
        var hash = HasherPassword.Hashear(clave);

        // Assert
        Assert.NotEqual(clave, hash);
        Assert.DoesNotContain(clave, hash);
    }

    [Fact]
    public void Hashear_DosLlamadasConMismaContrasena_GeneranHashesDistintos()
    {
        // Arrange
        const string clave = "MiClaveSecreta2026!";

        // Act
        // Cada llamada genera una sal criptográfica aleatoria nueva de 16 bytes
        // mediante RandomNumberGenerator.GetBytes(16), por lo que el resultado derivado
        // con PBKDF2 siempre cambia aunque la contraseña de entrada sea idéntica.
        var primerHash = HasherPassword.Hashear(clave);
        var segundoHash = HasherPassword.Hashear(clave);

        // Assert
        Assert.NotEqual(primerHash, segundoHash);
    }

    [Fact]
    public void Verificar_ConContrasenaCorrecta_DevuelveTrue()
    {
        // Arrange
        const string clave = "MiClaveSecreta2026!";
        var hash = HasherPassword.Hashear(clave);

        // Act
        var esValida = HasherPassword.Verificar(clave, hash);

        // Assert
        Assert.True(esValida);
    }

    [Fact]
    public void Verificar_ConContrasenaIncorrecta_DevuelveFalse()
    {
        // Arrange
        var hash = HasherPassword.Hashear("MiClaveSecreta2026!");

        // Act
        var esValida = HasherPassword.Verificar("OtraClaveIncorrecta!", hash);

        // Assert
        Assert.False(esValida);
    }

    [Fact]
    public void Verificar_ConHashDeFormatoCorrupto_DevuelveFalse()
    {
        // Arrange
        const string hashCorrupto = "abc";

        // Act
        var esValida = HasherPassword.Verificar("MiClaveSecreta2026!", hashCorrupto);

        // Assert
        Assert.False(esValida);
    }
}
