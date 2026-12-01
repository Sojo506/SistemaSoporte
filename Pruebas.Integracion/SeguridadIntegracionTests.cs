using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;

namespace Pruebas.Integracion;

/// <summary>
/// Pruebas de integración en memoria contra el pipeline completo del API usando WebApplicationFactory.
/// </summary>
public class SeguridadIntegracionTests : IClassFixture<ApiWebApplicationFactory>
{
    private readonly HttpClient _cliente;

    public SeguridadIntegracionTests(ApiWebApplicationFactory factory)
    {
        _cliente = factory.CreateClient();
    }

    [Fact]
    public async Task Login_ConCredencialesIncorrectas_Devuelve401ConProblemDetails()
    {
        // Arrange
        var cuerpo = new { correo = "admin@soporte.local", password = "clave-incorrecta" };

        // Act
        var respuesta = await _cliente.PostAsJsonAsync("/api/auth/login", cuerpo);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
        Assert.Equal("application/problem+json", respuesta.Content.Headers.ContentType?.MediaType);

        var problema = await respuesta.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problema);
        Assert.Equal(401, problema.Status);
        Assert.False(string.IsNullOrWhiteSpace(problema.Title));
        Assert.False(string.IsNullOrWhiteSpace(problema.Detail));
    }

    [Fact]
    public async Task RutaProtegida_SinToken_Devuelve401()
    {
        // Arrange
        var cuerpo = new
        {
            nombre = "Ana Pérez",
            correo = "ana@ejemplo.com",
            telefono = "88880001",
            empresa = "Café Aurora"
        };

        // Act
        var respuesta = await _cliente.PutAsJsonAsync("/api/clientes/1", cuerpo);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}
