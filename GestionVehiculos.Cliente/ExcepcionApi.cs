using System.Net;

namespace GestionVehiculos.Cliente;

public class ExcepcionApi : Exception
{
    public ExcepcionApi(string mensaje, HttpStatusCode codigo) : base(mensaje)
    {
        Codigo = codigo;
    }

    public HttpStatusCode Codigo { get; }

    public bool SesionCaducada => Codigo == HttpStatusCode.Unauthorized;
}
