# SOAP regression check

Proves that the mashup work did not change any SOAP operation that the desktop, console and
mobile clients already used. `base/` holds the answers of the server **before** the changes
(branch `main`, commit `6cb3f8c`), one file per case, 35 cases over `LoginWebService` and
`MovimientoWebService`.

## Run it

Requires bash and curl (on Windows, Git Bash).

1. Reset the database, because the movement cases change balances:

   ```bash
   cd "03. BDD" && docker compose down -v && docker compose up -d
   ```

2. Start the SOAP server (`04. SERVIDOR/WS_EUREKABANK_DOTNET_SOAP`, port 5171).
3. Capture and compare:

   ```bash
   cd regresion-soap
   ./capturar.sh http://localhost:5171 /tmp/actual
   ./comparar.sh /tmp/actual
   ```

`comparar.sh` prints `OK: 35 respuestas idénticas a base/` and exits with 0, or prints the
differences and exits with 1. Reset the database again afterwards.

Tokens and dates change on every run, so `capturar.sh` replaces them with `TOKEN` and `FECHA`.

## Regenerate the reference

Only when an existing operation is meant to change: check out the version that defines the
expected behaviour, start that server on a free port, reset the database and run
`./capturar.sh http://localhost:<port> base`.

## Behaviour recorded as it was (not fixed here)

- `23_retiro_clave_mala`: `registrarRetiro` registers the withdrawal even with a wrong password.
- `30_legacy_deposito`: the legacy `deposito` answers "Usuario no es empleado" to an Empleado token.

Both come from `main` and are kept so the other clients see the same answers.
