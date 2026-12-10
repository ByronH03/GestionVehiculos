using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GestionVehiculos.Api.Configuracion;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace GestionVehiculos.Api.Seguridad;

public class ClaveFirmaJwt
{
    public ClaveFirmaJwt(IOptions<JwtOpciones> opciones, ILogger<ClaveFirmaJwt> logger)
    {
        var clave = opciones.Value.Clave;

        if (string.IsNullOrWhiteSpace(clave) || clave.Length < 32)
        {
            logger.LogWarning("No hay Jwt:Clave configurada (mínimo 32 caracteres). Se usa una clave aleatoria: " +
                              "los tokens dejarán de valer al reiniciar la API.");
            Clave = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
        }
        else
        {
            Clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
        }
    }

    public SymmetricSecurityKey Clave { get; }
}

public class ServicioTokens
{
    private readonly JwtOpciones _opciones;
    private readonly ClaveFirmaJwt _clave;

    public ServicioTokens(IOptions<JwtOpciones> opciones, ClaveFirmaJwt clave)
    {
        _opciones = opciones.Value;
        _clave = clave;
    }

    public (string Token, DateTime ExpiraUtc) Generar(string usuario, string rol)
    {
        var expira = DateTime.UtcNow.AddMinutes(_opciones.MinutosExpiracion);

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim("name", usuario),
                new Claim("role", rol)
            ]),
            Issuer = _opciones.Emisor,
            Audience = _opciones.Audiencia,
            Expires = expira,
            SigningCredentials = new SigningCredentials(_clave.Clave, SecurityAlgorithms.HmacSha256)
        };

        var token = new JsonWebTokenHandler().CreateToken(descriptor);
        return (token, expira);
    }
}
