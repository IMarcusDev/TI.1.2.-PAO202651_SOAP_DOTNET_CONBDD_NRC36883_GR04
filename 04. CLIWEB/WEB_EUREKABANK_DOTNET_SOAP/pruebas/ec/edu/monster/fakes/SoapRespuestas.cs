namespace ec.edu.monster.fakes;

/// <summary>
/// Response envelopes shaped like the ones SoapCore (XmlSerializer) returns for
/// WS_EUREKABANK_DOTNET_SOAP: namespace http://tempuri.org/, PascalCase fields, &lt;op&gt;Result wrapper.
/// </summary>
public static class SoapRespuestas
{
    public static string Sobre(string operacion, string campos)
        => "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\"><s:Body>"
         + $"<{operacion}Response xmlns=\"http://tempuri.org/\"><{operacion}Result>{campos}</{operacion}Result></{operacion}Response>"
         + "</s:Body></s:Envelope>";

    public static string LoginOk(string operacion, string nombre, string tipoUsuario, string token = "token-123")
        => Sobre(operacion,
            "<Estado>OK</Estado><Mensaje>Ingreso de sesión exitoso</Mensaje>"
            + $"<Token>{token}</Token><Nombre>{nombre}</Nombre><EstadoUsuario>ACTIVO</EstadoUsuario>"
            + $"<TipoUsuario>{tipoUsuario}</TipoUsuario><Perfil>{tipoUsuario.ToUpperInvariant()}</Perfil>");

    public static string Error(string operacion, string mensaje)
        => Sobre(operacion, $"<Estado>ERROR</Estado><Mensaje>{mensaje}</Mensaje>");

    public static string MovimientoOk(string operacion, string mensaje, int numero, string nuevoSaldo)
        => Sobre(operacion,
            $"<Estado>OK</Estado><Mensaje>{mensaje}</Mensaje><IdMovimiento>{numero}</IdMovimiento>"
            + $"<NumeroMovimiento>{numero}</NumeroMovimiento><NuevoSaldo>{nuevoSaldo}</NuevoSaldo>");

    public static string ConsultaOk(params (int Numero, string Fecha, string Tipo, string Accion, string Importe, string Referencia)[] movimientos)
        => Sobre("consultarMovimientos",
            "<Estado>OK</Estado><Mensaje>Consulta de movimientos exitosa</Mensaje>"
            + "<Cuenta><NumeroCuenta>00100001</NumeroCuenta><Titular>Ana Pérez</Titular><Moneda>USD</Moneda>"
            + "<Saldo>379.50</Saldo><EstadoCuenta>ACTIVO</EstadoCuenta></Cuenta>"
            + "<Movimientos>"
            + string.Concat(movimientos.Select(m =>
                $"<MovimientoDTO><NumeroMovimiento>{m.Numero}</NumeroMovimiento><Fecha>{m.Fecha}</Fecha>"
                + $"<TipoMovimiento>{m.Tipo}</TipoMovimiento><Accion>{m.Accion}</Accion><Importe>{m.Importe}</Importe>"
                + $"<CuentaReferencia>{m.Referencia}</CuentaReferencia></MovimientoDTO>"))
            + "</Movimientos>");

    /// <summary>consultarCuentas del servidor: una cuenta con su saldo (RF04/RF05).</summary>
    public static string CuentaOk(string numero, string titular, string saldo, string estado = "ACTIVO")
        => Sobre("consultarCuentas",
            "<Estado>OK</Estado><Mensaje>Consulta de cuentas exitosa</Mensaje>"
            + "<Cuentas><CuentaDTO>"
            + $"<NumeroCuenta>{numero}</NumeroCuenta><Titular>{titular}</Titular><Moneda>USD</Moneda>"
            + $"<Saldo>{saldo}</Saldo><EstadoCuenta>{estado}</EstadoCuenta>"
            + "</CuentaDTO></Cuentas>");

    /// <summary>consultarAgencias del servidor: lista de agencias con su ubicación (RF09).</summary>
    public static string AgenciasOk(params (int Id, string Nombre, string Direccion, string Latitud, string Longitud)[] agencias)
        => Sobre("consultarAgencias",
            "<Estado>OK</Estado><Mensaje>Consulta de agencias exitosa</Mensaje>"
            + "<Agencias>"
            + string.Concat(agencias.Select(a =>
                $"<AgenciaDTO><Id>{a.Id}</Id><Nombre>{a.Nombre}</Nombre><Direccion>{a.Direccion}</Direccion>"
                + $"<Latitud>{a.Latitud}</Latitud><Longitud>{a.Longitud}</Longitud></AgenciaDTO>"))
            + "</Agencias>");

    /// <summary>consultarClientes del servidor (RF03). Nunca trae contraseñas.</summary>
    public static string ClientesOk(params (string Cuenta, string Usuario, string Nombre, string Apellido, string Direccion, string Dni, string Estado)[] clientes)
        => Sobre("consultarClientes",
            "<Estado>OK</Estado><Mensaje>Consulta de clientes exitosa</Mensaje>"
            + "<Clientes>"
            + string.Concat(clientes.Select(c =>
                $"<ClienteDTO><Cuenta>{c.Cuenta}</Cuenta><Usuario>{c.Usuario}</Usuario><Nombre>{c.Nombre}</Nombre>"
                + $"<Apellido>{c.Apellido}</Apellido><Direccion>{c.Direccion}</Direccion><Dni>{c.Dni}</Dni>"
                + $"<Estado>{c.Estado}</Estado></ClienteDTO>"))
            + "</Clientes>");

    /// <summary>registrarCliente del servidor (RF02): devuelve el número de cuenta creado.</summary>
    public static string RegistroClienteOk(string numeroCuenta)
        => Sobre("registrarCliente",
            "<Estado>OK</Estado><Mensaje>Cliente registrado</Mensaje>"
            + $"<NumeroCuenta>{numeroCuenta}</NumeroCuenta>");

    public static string Falla(string mensaje)
        => "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\"><s:Body><s:Fault>"
         + $"<faultcode>s:Client</faultcode><faultstring>{mensaje}</faultstring></s:Fault></s:Body></s:Envelope>";
}
