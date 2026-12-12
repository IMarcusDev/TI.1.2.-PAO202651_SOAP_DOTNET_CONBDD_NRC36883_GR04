#!/usr/bin/env bash
# Captures the responses of every SOAP operation that existed before the mashup work
# (LoginWebService and MovimientoWebService), in a fixed order, into one XML file per case.
#
# Usage: ./capturar.sh <server url> <output dir>
#   ./capturar.sh http://localhost:5171 actual
#
# Run it against a freshly reset database (docker compose down -v && up -d in "03. BDD"):
# the movement cases change balances, so a different starting state gives different answers.
# Tokens and dates change on every run, so they are replaced by fixed markers.
set -euo pipefail

BASE="${1:?server url, for example http://localhost:5171}"
SALIDA="${2:?output directory}"
mkdir -p "$SALIDA"
rm -f "$SALIDA"/*.xml

# soap <service> <operation> <xml parameters>
soap() {
  curl -s -X POST "$BASE/$1.svc" \
    -H 'Content-Type: text/xml; charset=utf-8' \
    -H "SOAPAction: \"http://tempuri.org/I$1/$2\"" \
    --data-binary "<?xml version=\"1.0\" encoding=\"utf-8\"?><soap:Envelope xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body><$2 xmlns=\"http://tempuri.org/\">$3</$2></soap:Body></soap:Envelope>"
}

normalizar() {
  sed -E \
    -e 's/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}/TOKEN/g' \
    -e 's/[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9:.]+([+-][0-9:]+|Z)?/FECHA/g'
}

# caso <name> <service> <operation> <xml parameters>
caso() {
  soap "$2" "$3" "$4" | normalizar > "$SALIDA/$1.xml"
}

token() {
  soap LoginWebService "$1" "$2" | grep -o '<Token>[^<]*' | sed 's/<Token>//'
}

L=LoginWebService
M=MovimientoWebService

# --- Login
caso 01_login_ok              $L Login         '<username>cajero</username><password>cajero123</password>'
caso 02_login_clave_mala      $L Login         '<username>cajero</username><password>mala</password>'
caso 03_empleado_ok           $L loginEmpleado '<usuario>cajero</usuario><clave>cajero123</clave>'
caso 04_empleado_clave_mala   $L loginEmpleado '<usuario>cajero</usuario><clave>mala</clave>'
caso 05_empleado_vacio        $L loginEmpleado '<usuario></usuario><clave></clave>'
caso 06_empleado_es_cliente   $L loginEmpleado '<usuario>atorres</usuario><clave>123456</clave>'
caso 07_cliente_ok            $L loginCliente  '<cuenta>00100001</cuenta><clave>123456</clave>'
caso 08_cliente_clave_mala    $L loginCliente  '<cuenta>00100001</cuenta><clave>mala</clave>'
caso 09_cliente_no_existe     $L loginCliente  '<cuenta>99999999</cuenta><clave>123456</clave>'
caso 10_logout_token_falso    $L logout        '<token>no-es-un-token</token>'

E=$(token loginEmpleado '<usuario>cajero</usuario><clave>cajero123</clave>')
C=$(token loginCliente '<cuenta>00100001</cuenta><clave>123456</clave>')

# --- Queries
caso 11_movs_empleado         $M consultarMovimientos "<token>$E</token><cuenta>00100001</cuenta>"
caso 12_movs_cliente_propia   $M consultarMovimientos "<token>$C</token><cuenta>00100001</cuenta>"
caso 13_movs_cliente_ajena    $M consultarMovimientos "<token>$C</token><cuenta>00100002</cuenta>"
caso 14_movs_token_falso      $M consultarMovimientos '<token>no-es-un-token</token><cuenta>00100001</cuenta>'
caso 15_movs_cuenta_no_existe $M consultarMovimientos "<token>$E</token><cuenta>99999999</cuenta>"

# --- Deposits
caso 16_deposito_ok           $M registrarDeposito "<token>$E</token><cuenta>00100001</cuenta><importe>100.00</importe>"
caso 17_deposito_cero         $M registrarDeposito "<token>$E</token><cuenta>00100001</cuenta><importe>0</importe>"
caso 18_deposito_negativo     $M registrarDeposito "<token>$E</token><cuenta>00100001</cuenta><importe>-5</importe>"
caso 19_deposito_no_existe    $M registrarDeposito "<token>$E</token><cuenta>99999999</cuenta><importe>10</importe>"
caso 20_deposito_token_falso  $M registrarDeposito '<token>no-es-un-token</token><cuenta>00100001</cuenta><importe>10</importe>'
caso 21_deposito_cliente      $M registrarDeposito "<token>$C</token><cuenta>00100001</cuenta><importe>10</importe>"

# --- Withdrawals
caso 22_retiro_ok             $M registrarRetiro "<token>$C</token><cuenta>00100001</cuenta><importe>50.00</importe><clave>123456</clave>"
caso 23_retiro_clave_mala     $M registrarRetiro "<token>$C</token><cuenta>00100001</cuenta><importe>10</importe><clave>mala</clave>"
caso 24_retiro_sin_saldo      $M registrarRetiro "<token>$C</token><cuenta>00100001</cuenta><importe>999999</importe><clave>123456</clave>"
caso 25_retiro_cuenta_ajena   $M registrarRetiro "<token>$C</token><cuenta>00100002</cuenta><importe>10</importe><clave>123456</clave>"

# --- Transfers
caso 26_transf_ok             $M registrarTransferencia "<token>$C</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>00100002</cuentaDestino><importe>25.00</importe><clave>123456</clave>"
caso 27_transf_misma_cuenta   $M registrarTransferencia "<token>$C</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>00100001</cuentaDestino><importe>5</importe><clave>123456</clave>"
caso 28_transf_destino_falso  $M registrarTransferencia "<token>$C</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>99999999</cuentaDestino><importe>5</importe><clave>123456</clave>"
caso 29_transf_sin_saldo      $M registrarTransferencia "<token>$C</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>00100002</cuentaDestino><importe>999999</importe><clave>123456</clave>"

# --- Legacy operations
caso 30_legacy_deposito       $M deposito      "<token>$E</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>00100001</cuentaDestino><valor>20</valor>"
caso 31_legacy_retiro         $M retiro        "<token>$E</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>00100001</cuentaDestino><valor>10</valor>"
caso 32_legacy_transferencia  $M transferencia "<token>$E</token><cuentaOrigen>00100001</cuentaOrigen><cuentaDestino>00100002</cuentaDestino><valor>5</valor>"

# --- Final state and logout
caso 33_movs_final            $M consultarMovimientos "<token>$E</token><cuenta>00100001</cuenta>"
caso 34_logout_ok             $L logout "<token>$C</token>"
caso 35_movs_tras_logout      $M consultarMovimientos "<token>$C</token><cuenta>00100001</cuenta>"

echo "$(ls "$SALIDA"/*.xml | wc -l) respuestas en $SALIDA"
