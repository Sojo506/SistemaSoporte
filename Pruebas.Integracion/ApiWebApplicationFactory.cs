using System.Security.Cryptography;
using Abstracciones.Seguridad;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Pruebas.Integracion;

/// <summary>
/// Fábrica que levanta el API en memoria sin depender de SQL Server ni de User Secrets.
/// Desactiva la migración automática al arrancar, genera una clave JWT efímera solo para pruebas
/// y reemplaza IUsuarioDA por un doble en memoria.
/// </summary>
public class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var claveEfimera = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Base:MigrarAlIniciar"] = "false",
                ["Seguridad:Exigir"] = "true",
                ["Jwt:Emisor"] = "SistemaSoporte",
                ["Jwt:Audiencia"] = "SistemaSoporte.Clientes",
                ["Jwt:Minutos"] = "60",
                ["Jwt:Clave"] = claveEfimera
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IUsuarioDA>();
            services.AddScoped<IUsuarioDA, UsuarioDAEnMemoria>();
        });
    }

    private sealed class UsuarioDAEnMemoria : IUsuarioDA
    {
        private static readonly Usuario AdminPrueba = new()
        {
            Id = 1,
            Correo = "admin@soporte.local",
            Nombre = "Administrador",
            ClaveHash = HasherPassword.Hashear("ClaveValidaSoloPruebas2026!"),
            Rol = RolUsuario.Admin,
            Activo = true
        };

        public Task<Usuario?> ObtenerPorCorreoAsync(string correo, CancellationToken ct = default) =>
            Task.FromResult(string.Equals(correo, AdminPrueba.Correo, StringComparison.OrdinalIgnoreCase)
                ? AdminPrueba
                : null);
    }
}
