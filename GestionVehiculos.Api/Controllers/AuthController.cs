using GestionVehiculos.Api.Configuracion;
using GestionVehiculos.Api.Seguridad;
using GestionVehiculos.Dominio.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace GestionVehiculos.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IOptionsMonitor<UsuariosOpciones> _usuarios;
    private readonly ServicioTokens _tokens;

    public AuthController(IOptionsMonitor<UsuariosOpciones> usuarios, ServicioTokens tokens)
    {
        _usuarios = usuarios;
        _tokens = tokens;
    }

    [HttpPost("login")]
    public ActionResult<LoginRespuesta> Login([FromBody] LoginPeticion peticion)
    {
        var usuario = _usuarios.CurrentValue.Usuarios
            .FirstOrDefault(u => string.Equals(u.Nombre, peticion.Usuario, StringComparison.OrdinalIgnoreCase));

        if (usuario is null || !ServicioClaves.Verificar(peticion.Clave, usuario.HashClave))
            return Unauthorized(new ProblemDetails { Title = "Usuario o contraseña incorrectos." });

        var (token, expira) = _tokens.Generar(usuario.Nombre, usuario.Rol);
        return Ok(new LoginRespuesta(token, expira, usuario.Nombre));
    }
}
