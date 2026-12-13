# Contrato SOAP que consume el cliente móvil

El cliente móvil implementa las mismas operaciones del ERS (RNF-001) y del ECUD que el cliente Android de `TI.1.1/04. CLIMOV/MOV_EUREKABANK_JAVA_SOAP`, adaptadas a un servidor ASP.NET Core con SoapCore. Este documento fija las operaciones, los parámetros y los campos de respuesta que lee el cliente, para que el servidor los publique igual.

- URL base: `http://<IP>:5171/` (perfil `http` del servidor), que se configura en `Config/SoapConfig.cs` (`UrlBase`). En el emulador, `10.0.2.2` es el equipo anfitrión.
- Servicios: `LoginWebService.svc` y `MovimientoWebService.svc` (`UseSoapEndpoint` en `Program.cs` del servidor).
- Namespace: `http://tempuri.org/` (el que publica SoapCore para un `[ServiceContract]` sin `Namespace`). Si el servidor define otro, se cambia `SoapConfig.Namespace`.
- `SOAPAction`: `http://tempuri.org/<Contrato>/<operación>`, con contratos `ILoginWebService` e `IMovimientoWebService`. Los nombres de operación se fijan con `[OperationContract(Name = "...")]`.
- Estilo: SOAP 1.1 document/literal wrapped. El elemento de la operación declara el namespace por defecto, así los parámetros quedan calificados en él, como los envía un cliente WCF.
- Todas las respuestas llevan `estado` (`OK` o `ERROR`) y `mensaje`. El cliente lee los campos por su nombre local sin distinguir mayúsculas (`Estado` o `estado`), en cualquier orden o nivel de anidamiento.

## LoginWebService

| Operación | Parámetros | Campos de respuesta si `estado = OK` |
|---|---|---|
| `loginEmpleado` | `usuario`, `clave` | `token`, `perfil` (`EMPLEADO`), `nombre` |
| `loginCliente` | `cuenta`, `clave` | `token`, `perfil` (`CLIENTE`), `nombre` (titular) |
| `logout` | `token` | — |

## MovimientoWebService

| Operación | Parámetros | Campos de respuesta si `estado = OK` |
|---|---|---|
| `consultarMovimientos` | `token`, `cuenta` | Cuenta: `numeroCuenta`, `titular`, `moneda`, `saldo`, `estadoCuenta`. Movimientos: una lista de elementos con `numeroMovimiento`, `fecha`, `tipoMovimiento`, `accion` (`INGRESO`/`SALIDA`), `importe`, `cuentaReferencia` |
| `registrarDeposito` | `token`, `cuenta`, `importe` | `numeroMovimiento`, `nuevoSaldo` |
| `registrarRetiro` | `token`, `cuenta`, `importe`, `clave` | `numeroMovimiento`, `nuevoSaldo` |
| `registrarTransferencia` | `token`, `cuentaOrigen`, `cuentaDestino`, `importe`, `clave` | `numeroMovimiento`, `nuevoSaldo` (de la cuenta de origen) |

Notas para el servidor:

- `importe` llega como texto decimal con punto y dos decimales (`120.50`); en el servidor conviene declararlo `decimal`.
- Cuando opera el cliente, `cuenta`/`cuentaOrigen` es la cuenta de su sesión y `clave` llega vacía (ECUD3 paso 6).
- El estado de la cuenta se llama `estadoCuenta`, no `estado`, para no confundirlo con el estado de la respuesta.
- `fecha` puede enviarse como `xs:dateTime` (`2026-10-31T16:40:00`) o ya formateada (`31/10/2026 16:40`).
- La lista de movimientos puede ir envuelta en un contenedor (`<Movimientos><MovimientoDTO>…`), que es lo que genera `XmlSerializer` para un `List<MovimientoDTO>`, o como elementos repetidos.
- Si el token no es válido, el `mensaje` debe contener la palabra "Token" (ECUD4: "Token inválido o sesión expirada"). Así el cliente lo reconoce, borra la sesión y vuelve al inicio de sesión.
- Para un error de negocio, el cliente muestra el `mensaje` tal como llega. Si el mensaje contiene "clave", el cliente borra el campo de clave. Un SOAP Fault se muestra como un error genérico del servidor.

## Ejemplo de respuesta de `consultarMovimientos`

```xml
<s:Envelope xmlns:s="http://schemas.xmlsoap.org/soap/envelope/">
  <s:Body>
    <consultarMovimientosResponse xmlns="http://tempuri.org/">
      <consultarMovimientosResult>
        <Estado>OK</Estado>
        <Mensaje>Consulta de movimientos exitosa</Mensaje>
        <Cuenta>
          <NumeroCuenta>00100001</NumeroCuenta>
          <Titular>Ana Pérez</Titular>
          <Moneda>USD</Moneda>
          <Saldo>379.50</Saldo>
          <EstadoCuenta>ACTIVO</EstadoCuenta>
        </Cuenta>
        <Movimientos>
          <MovimientoDTO>
            <NumeroMovimiento>1</NumeroMovimiento>
            <Fecha>2026-10-30T09:15:00</Fecha>
            <TipoMovimiento>Depósito</TipoMovimiento>
            <Accion>INGRESO</Accion>
            <Importe>500.00</Importe>
            <CuentaReferencia />
          </MovimientoDTO>
        </Movimientos>
      </consultarMovimientosResult>
    </consultarMovimientosResponse>
  </s:Body>
</s:Envelope>
```

Las pruebas de `pruebas/PruebasRepositorios.cs` usan estas mismas respuestas y comprueban la URL, la `SOAPAction` y el sobre que envía el cliente.

<!-- revisado y aprobado por Marcos Escobar -->
## Operaciones del mashup (Fase 2)

Agencias (ECUD7), conversión de moneda (ECUD10 y ECUD11), transferencia con conversión (ECUD3, alterno 11) y pagos con QR. Las cuatro implementaciones del servidor (TG.1.1 a TG.1.4) publican los mismos nombres de operación, parámetros, campos y mensajes.

- Servicios nuevos: `AgenciaWebService.svc`, `ConversionWebService.svc` y `PagoQrWebService.svc`, con contratos `IAgenciaWebService`, `IConversionWebService` e `IPagoQrWebService` (misma regla de `SOAPAction`). `registrarTransferenciaConversion` está en `MovimientoWebService.svc`.
- Los campos de respuesta llegan en PascalCase (`ImporteConvertido`), como el resto. Los campos sin valor no se envían.

| Operación | Parámetros | Campos de respuesta si `estado = OK` |
|---|---|---|
| `AgenciaWebService.listarAgenciasActivas` | — (sin token) | `agencias`: lista de { `codigo`, `nombre`, `direccion`, `ciudad`, `provincia`, `telefono`, `correo`, `horario`, `servicios`, `latitud`, `longitud` }. Solo agencias `ACTIVA` con coordenadas válidas |
| `ConversionWebService.listarMonedas` | — (sin token) | `monedas`: lista de { `codigo`, `nombre` }: `EUR`, `GBP`, `JPY`, `CAD`, `MXN`, `BRL`, `CHF`, `CNY` |
| `ConversionWebService.convertirMonto` | `token`, `cuenta`, `importe`, `monedaDestino` | `importe`, `monedaOrigen` (`USD`), `monedaDestino`, `tasa`, `importeConvertido`, `fechaTasa` (`AAAA-MM-DD`), `saldoRestante`, `proveedor` (`Frankfurter`). Solo calcula, no registra nada |
| `MovimientoWebService.registrarTransferenciaConversion` | `token`, `cuentaOrigen`, `cuentaDestino`, `importe`, `clave`, `monedaDestino` | `numeroMovimiento`, `nuevoSaldo`, `monedaDestino`, `tasa`, `importeConvertido`, `fechaTasa` |
| `PagoQrWebService.consultarQr` | `token`, `contenidoQr` | `comercio`: { `nombre`, `ruc`, `direccion`, `contenidoQr` } |
| `PagoQrWebService.pagarQr` | `token`, `contenidoQr`, `importe`, `claveIdempotencia` | `pago`: { `referencia`, `fecha`, `comercio`, `ruc`, `cuentaOrigen`, `importe`, `moneda`, `estadoPago`, `numeroMovimiento`, `nuevoSaldo` } |
| `PagoQrWebService.consultarPago` | `token`, `referencia` | `pago` (los mismos campos) |
| `PagoQrWebService.historialPagos` | `token`, `cuenta` | `pagos`: lista de `pago`, del más reciente al más antiguo (máximo 100) |

Notas:

- La tasa la obtiene el servidor de Frankfurter (`GET https://api.frankfurter.dev/v2/rate/USD/<moneda>`, 5 s, caché de 60 minutos). Nunca se usa una tasa vencida: sin tasa responde «No fue posible obtener el tipo de cambio, intente más tarde». Una moneda fuera de la lista da «Moneda no admitida» y un importe mayor que el saldo, «El importe supera el saldo disponible».
- `convertirMonto` y `registrarTransferenciaConversion` siguen las reglas de perfil de siempre: el cliente solo usa la cuenta de su sesión. En la transferencia, el cliente no envía `clave` y el empleado envía la clave de la cuenta de origen. La transferencia con conversión mueve dólares; la moneda y el equivalente quedan como información en `CONVERSIONES`.
- En `consultarMovimientos`, una transferencia con conversión trae además `monedaDestino`, `importeConvertido`, `tasa` y `fechaTasa` (ECUD2, alterno 7). Un pago con QR llega con `tipoMovimiento` «Pago QR» y su anulación con «Anulación pago QR»; en los dos, `cuentaReferencia` es el nombre del establecimiento.
- El contenido del QR es `EUREKABANK|PAY|<UUID>`. `pagarQr` es solo para el cliente y paga desde la cuenta de su sesión. `claveIdempotencia` es obligatoria (máximo 64 caracteres): repetir la misma clave devuelve el mismo pago con el mensaje «El pago ya fue registrado anteriormente», sin debitar otra vez.
- Mensajes de éxito: «Consulta de agencias exitosa», «Consulta de monedas exitosa», «Conversión realizada correctamente», «Transferencia registrada correctamente», «Código QR válido», «Pago realizado correctamente», «Consulta de pago exitosa», «Consulta de pagos exitosa». Errores del QR: «El código QR no existe», «El código QR no se encuentra activo», «El código QR ha expirado», «El establecimiento no se encuentra activo».
- Solo para el cliente web (perfil empleado), no los usa el móvil: `Agencia` `registrarAgencia`, `listarAgencias`, `cambiarEstadoAgencia` (ECUD9); `PagoQr` `registrarEstablecimiento`, `listarEstablecimientos` (ECUD12) y `anularPago` (ECUD15).

## Servicios externos que usa el móvil (Fase 4)

<!-- revisado y aprobado por Marcos Escobar -->
Los llama el teléfono directamente, nunca el servidor; la ubicación del usuario no sale del teléfono hacia EurekaBank.

- Teselas del mapa: `https://tile.openstreetmap.org/{z}/{x}/{y}.png` (osmdroid en Android, Mapsui en MAUI) con el User-Agent `EurekaBank-Movil/1.0 (ESPE NRC36883)` y la atribución «© OpenStreetMap contributors».
- Rutas (ECUD8): `GET https://router.project-osrm.org/route/v1/driving/{lonOrigen},{latOrigen};{lonAgencia},{latAgencia}?alternatives=3&overview=full&steps=true&geometries=geojson`, 10 s, hasta 3 rutas; sin ruta → «No se encontró una ruta hacia la agencia», cualquier otro fallo → «No fue posible calcular la ruta, intente más tarde».
- La tasa de cambio nunca se pide desde el móvil: la calcula el servidor (`convertirMonto`, `registrarTransferenciaConversion`).
