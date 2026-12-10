// Mapa de agencias (RF09/RF10) y ruta hacia la agencia elegida (RF11).
// Leaflet + OpenStreetMap. Las agencias vienen del atributo data-agencias (JSON) que dibuja el servidor.
// Es un módulo: importa la lógica pura de ruta-logica.js.
import {
  construirUrlRuta,
  construirUrlTabla,
  elegirAgenciaMasRapida,
  etiquetaRuta,
  resumirRutas,
  formatearResumen,
  mensajeError,
  urlNavegacionOsm,
} from './ruta-logica.js';

// Recomendada en verde y alternativas en azul (Parte Práctica Tres del taller)
const COLOR_RECOMENDADA = '#15803d';
const COLOR_ALTERNATIVA = '#1d4ed8';
const COLOR_USUARIO = '#0f172a';

const contenedor = document.getElementById('mapa');
if (contenedor && typeof L !== 'undefined') {
  iniciarMapa(contenedor);
}

function iniciarMapa(contenedor) {
  const agencias = JSON.parse(contenedor.dataset.agencias || '[]');
  const mapa = L.map(contenedor).setView([-0.2, -78.49], 12);

  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
  }).addTo(mapa);

  const marcadores = new Map();
  const puntos = [];

  for (const agencia of agencias) {
    // Sin coordenadas válidas la agencia aparece en la lista, pero no en el mapa
    if (agencia.latitud === null || agencia.longitud === null) {
      continue;
    }
    const marcador = L.marker([agencia.latitud, agencia.longitud]).addTo(mapa);
    marcador.bindPopup(crearFicha(agencia));
    marcador.on('click', () => anunciarSeleccion(agencia));
    marcadores.set(agencia.id, { marcador, agencia });
    puntos.push([agencia.latitud, agencia.longitud]);
  }

  if (puntos.length > 0) {
    mapa.fitBounds(puntos, { padding: [24, 24] });
  }

  document.querySelectorAll('.agencia-item').forEach((boton) => {
    boton.addEventListener('click', () => {
      const entrada = marcadores.get(Number(boton.dataset.id));
      if (!entrada) {
        return;
      }
      mapa.setView([entrada.agencia.latitud, entrada.agencia.longitud], 16);
      entrada.marcador.openPopup();
      anunciarSeleccion(entrada.agencia);
    });
  });

  // Solo las agencias con coordenadas pueden ser destino; "enfocar" la elige como si el usuario la tocara
  const conCoordenadas = [...marcadores.values()].map((entrada) => entrada.agencia);
  iniciarRuta(mapa, conCoordenadas, (agencia) => {
    marcadores.get(agencia.id)?.marcador.openPopup();
    anunciarSeleccion(agencia);
  });
}

// Emite la elección; el panel de ruta la escucha (ver iniciarRuta)
function anunciarSeleccion(agencia) {
  document.dispatchEvent(new CustomEvent('agencia:seleccionada', { detail: agencia }));
}

// ---- Ruta (RF11) ----

function iniciarRuta(mapa, agencias, enfocar) {
  const panel = document.getElementById('ruta-panel');
  const boton = document.getElementById('ruta-calcular');
  const botonBuscar = document.getElementById('ruta-buscar');
  const destinoTexto = document.getElementById('ruta-destino');
  const recomendacion = document.getElementById('ruta-recomendacion');
  const resultado = document.getElementById('ruta-resultado');
  if (!panel || !boton) {
    return;
  }

  const base = panel.dataset.osrm;
  const capa = L.layerGroup().addTo(mapa);
  let destino = null;

  // Ruta hacia la agencia que eligió el usuario
  boton.addEventListener('click', () => ocupado(async () => {
    if (!destino) {
      return;
    }
    setEstado('Obteniendo su ubicación…');
    await calcularRuta(await ubicacionActual());
  }));

  // Agencia más conveniente: menor tiempo estimado de conducción (OSRM table), luego su ruta
  botonBuscar?.addEventListener('click', () => ocupado(async () => {
    recomendacion.textContent = '';
    setEstado('Obteniendo su ubicación…');
    const origen = await ubicacionActual();
    setEstado('Buscando la agencia más rápida…');
    const mejor = elegirAgenciaMasRapida(await pedirJson(construirUrlTabla(origen, agencias, base)), agencias);
    enfocar(mejor.agencia);
    recomendacion.textContent = `Agencia recomendada: ${mejor.agencia.nombre} (${formatearResumen(mejor)}). `
      + 'Puede elegir otra agencia en el mapa o en la lista.';
    await calcularRuta(origen);
  }));

  // Evento que emite el mapa al elegir una agencia (marcador o lista)
  document.addEventListener('agencia:seleccionada', (evento) => elegirDestino(evento.detail));

  function elegirDestino(agencia) {
    destino = { latitud: agencia.latitud, longitud: agencia.longitud };
    destinoTexto.textContent = 'Destino: ' + agencia.nombre;
    boton.disabled = false;
    limpiar();
  }

  async function calcularRuta(origen) {
    setEstado('Calculando la ruta…');
    pintar(origen, resumirRutas(await pedirJson(construirUrlRuta(origen, destino, base))));
  }

  // Bloquea los botones mientras dura la consulta y muestra el error, si lo hay
  async function ocupado(tarea) {
    boton.disabled = true;
    if (botonBuscar) {
      botonBuscar.disabled = true;
    }
    limpiar();
    try {
      await tarea();
    } catch (error) {
      setEstado(mensajeError(error));
    } finally {
      boton.disabled = destino === null;
      if (botonBuscar) {
        botonBuscar.disabled = false;
      }
    }
  }

  // Las rutas llegan ordenadas por tiempo: la primera es la recomendada
  function pintar(origen, rutas) {
    capa.clearLayers();
    const lineas = rutas.map((ruta, indice) =>
      L.polyline(ruta.puntos, estiloRuta(indice === 0, false)).addTo(capa));
    L.circleMarker([origen.latitud, origen.longitud], { radius: 7, color: COLOR_USUARIO })
      .bindTooltip('Usted')
      .addTo(capa);

    const lista = document.createElement('ol');
    lista.className = 'ruta-opciones';
    const botones = rutas.map((ruta, indice) => {
      const opcion = document.createElement('button');
      opcion.type = 'button';
      opcion.className = 'ruta-opcion';
      opcion.textContent = etiquetaRuta(ruta, indice);
      opcion.addEventListener('click', () => seleccionarRuta(indice));
      const item = document.createElement('li');
      item.append(opcion);
      lista.append(item);
      return opcion;
    });

    const enlace = document.createElement('a');
    enlace.href = urlNavegacionOsm(origen, destino);
    enlace.target = '_blank';
    enlace.rel = 'noopener noreferrer';
    enlace.className = 'ruta-navegar';
    enlace.textContent = 'Abrir en OpenStreetMap';

    resultado.replaceChildren(lista, enlace);
    seleccionarRuta(0);

    function seleccionarRuta(elegida) {
      lineas.forEach((linea, indice) => {
        linea.setStyle(estiloRuta(indice === 0, indice === elegida));
      });
      lineas[elegida].bringToFront();
      botones.forEach((opcion, indice) => opcion.setAttribute('aria-pressed', String(indice === elegida)));
      mapa.fitBounds(lineas[elegida].getBounds(), { padding: [24, 24] });
    }
  }

  function limpiar() {
    capa.clearLayers();
    resultado.replaceChildren();
  }

  function setEstado(texto) {
    resultado.textContent = texto;
  }
}

// Verde la recomendada, azul las alternativas; la seleccionada se dibuja más gruesa y opaca
function estiloRuta(recomendada, seleccionada) {
  return {
    color: recomendada ? COLOR_RECOMENDADA : COLOR_ALTERNATIVA,
    weight: seleccionada ? 7 : 4,
    opacity: seleccionada ? 0.95 : 0.55,
    dashArray: recomendada ? null : '6 6',
  };
}

// GET de un servicio externo; cualquier respuesta no 2xx cuenta como "el servicio no responde"
async function pedirJson(url) {
  const respuesta = await fetch(url);
  if (!respuesta.ok) {
    throw new Error('HTTP ' + respuesta.status);
  }
  return respuesta.json();
}

// Posición del navegador como { latitud, longitud }. Falla con un codigo que mensajeError entiende.
function ubicacionActual() {
  return new Promise((resolver, rechazar) => {
    if (!navigator.geolocation) {
      rechazar(codigo('UBICACION_NO_DISPONIBLE'));
      return;
    }
    navigator.geolocation.getCurrentPosition(
      (posicion) => resolver({
        latitud: posicion.coords.latitude,
        longitud: posicion.coords.longitude,
      }),
      (error) => rechazar(codigo(error.code === error.PERMISSION_DENIED
        ? 'UBICACION_DENEGADA'
        : 'UBICACION_NO_DISPONIBLE')),
      { enableHighAccuracy: true, timeout: 10000 }
    );
  });
}

function codigo(valor) {
  const error = new Error(valor);
  error.codigo = valor;
  return error;
}

// Se construye con nodos de texto (no con HTML) para que un nombre nunca se interprete como código
function crearFicha(agencia) {
  const ficha = document.createElement('div');
  const titulo = document.createElement('strong');
  titulo.textContent = agencia.nombre;
  const direccion = document.createElement('div');
  direccion.textContent = agencia.direccion;
  ficha.append(titulo, direccion);
  return ficha;
}
