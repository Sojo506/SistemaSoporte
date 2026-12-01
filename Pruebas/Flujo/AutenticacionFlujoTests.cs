using Abstracciones.Seguridad;
using Flujo.Seguridad;
using Moq;

namespace Pruebas;

/// <summary>
/// Pruebas unitarias de AutenticacionFlujo usando simulacros (Moq) de IUsuarioDA e IGeneradorToken.
/// </summary>
public class AutenticacionFlujoTests
{
    private const string ClaveValida = "Soporte2026!";
    private readonly Mock<IUsuarioDA> _usuariosDa = new();
    private readonly Mock<IGeneradorToken> _generadorToken = new();
    private readonly AutenticacionFlujo _flujo;

    public AutenticacionFlujoTests()
    {
        _flujo = new AutenticacionFlujo(_usuariosDa.Object, _generadorToken.Object);
    }

    private static Usuario UsuarioValido(bool activo = true, RolUsuario rol = RolUsuario.Admin) => new()
    {
        Id = 1,
        Correo = "admin@soporte.local",
        Nombre = "Administrador",
        ClaveHash = HasherPassword.Hashear(ClaveValida),
        Rol = rol,
        Activo = activo
    };

    [Fact]
    public async Task IniciarSesion_ConCredencialesValidas_DevuelveSesionYGeneraTokenUnaVez()
    {
        // Arrange
        var usuario = UsuarioValido(activo: true, rol: RolUsuario.Admin);
        var expira = DateTime.UtcNow.AddHours(1);

        _usuariosDa.Setup(d => d.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _generadorToken.Setup(g => g.Generar(usuario))
            .Returns(("jwt-token-prueba", expira));

        var dto = new LoginDto { Correo = "admin@soporte.local", Password = ClaveValida };

        // Act
        var sesion = await _flujo.IniciarSesionAsync(dto, CancellationToken.None);

        // Assert
        Assert.Equal("jwt-token-prueba", sesion.Token);
        Assert.Equal(nameof(RolUsuario.Admin), sesion.Rol);
        _generadorToken.Verify(g => g.Generar(usuario), Times.Once);
    }

    [Fact]
    public async Task IniciarSesion_ConCorreoInexistente_LanzaCredencialesInvalidasYNoGeneraToken()
    {
        // Arrange
        _usuariosDa.Setup(d => d.ObtenerPorCorreoAsync("nadie@soporte.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync((Usuario?)null);

        var dto = new LoginDto { Correo = "nadie@soporte.local", Password = ClaveValida };

        // Act & Assert
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(dto, CancellationToken.None));

        _generadorToken.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_ConContrasenaIncorrecta_LanzaCredencialesInvalidas()
    {
        // Arrange
        var usuario = UsuarioValido();
        _usuariosDa.Setup(d => d.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);

        var dto = new LoginDto { Correo = "admin@soporte.local", Password = "ClaveEquivocada!" };

        // Act & Assert
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(dto, CancellationToken.None));

        _generadorToken.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_ConUsuarioInactivoYContrasenaCorrecta_LanzaCredencialesInvalidas()
    {
        // Arrange
        var usuarioInactivo = UsuarioValido(activo: false);
        _usuariosDa.Setup(d => d.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuarioInactivo);

        var dto = new LoginDto { Correo = "admin@soporte.local", Password = ClaveValida };

        // Act & Assert
        await Assert.ThrowsAsync<CredencialesInvalidasException>(() =>
            _flujo.IniciarSesionAsync(dto, CancellationToken.None));

        _generadorToken.Verify(g => g.Generar(It.IsAny<Usuario>()), Times.Never);
    }

    [Fact]
    public async Task IniciarSesion_NormalizaCorreoAntesDeConsultarAlDA()
    {
        // Arrange
        var usuario = UsuarioValido();
        _usuariosDa.Setup(d => d.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()))
            .ReturnsAsync(usuario);
        _generadorToken.Setup(g => g.Generar(usuario))
            .Returns(("jwt-token-prueba", DateTime.UtcNow.AddHours(1)));

        var dto = new LoginDto { Correo = "  AdMiN@Soporte.LOCAL  ", Password = ClaveValida };

        // Act
        await _flujo.IniciarSesionAsync(dto, CancellationToken.None);

        // Assert
        _usuariosDa.Verify(
            d => d.ObtenerPorCorreoAsync("admin@soporte.local", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
