// Mapa de agencias (RF09/RF10) y ruta hacia la agencia elegida (RF11).
// Leaflet + OpenStreetMap. Las agencias vienen del atributo data-agencias (JSON) que dibuja el servidor.
// Es un módulo: importa la lógica pura de ruta-logica.js.
import {
  construirUrlRuta,
  resumirRutas,
  formatearResumen,
  mensajeError,
} from './ruta-logica.js';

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

  iniciarRuta(mapa);
}

// Emite la elección; el panel de ruta la escucha (ver iniciarRuta)
function anunciarSeleccion(agencia) {
  document.dispatchEvent(new CustomEvent('agencia:seleccionada', { detail: agencia }));
}

// ---- Ruta (RF11) ----

function iniciarRuta(mapa) {
  const panel = document.getElementById('ruta-panel');
  const boton = document.getElementById('ruta-calcular');
  const destinoTexto = document.getElementById('ruta-destino');
  const resultado = document.getElementById('ruta-resultado');
  if (!panel || !boton) {
    return;
  }

  const base = panel.dataset.osrm;
  const capa = L.layerGroup().addTo(mapa);
  let destino = null;

  boton.addEventListener('click', async () => {
    if (!destino) {
      return;
    }
    boton.disabled = true;
    limpiar();
    setEstado('Obteniendo su ubicación…');
    try {
      const origen = await ubicacionActual();
      setEstado('Calculando la ruta…');
      const url = construirUrlRuta(origen, destino, base);
      const respuesta = await fetch(url);
      if (!respuesta.ok) {
        throw new Error('HTTP ' + respuesta.status);
      }
      const rutas = resumirRutas(await respuesta.json());
      pintar(origen, rutas);
    } catch (error) {
      setEstado(mensajeError(error));
    } finally {
      boton.disabled = false;
    }
  });

  // Evento que emite el mapa al elegir una agencia (marcador o lista)
  document.addEventListener('agencia:seleccionada', (evento) => elegirDestino(evento.detail));

  function elegirDestino(agencia) {
    destino = { latitud: agencia.latitud, longitud: agencia.longitud };
    destinoTexto.textContent = 'Destino: ' + agencia.nombre;
    boton.disabled = false;
    limpiar();
    setEstado('');
  }

  function pintar(origen, rutas) {
    const bordes = [];
    rutas.forEach((ruta, indice) => {
      const principal = indice === 0;
      const linea = L.polyline(ruta.puntos, {
        color: principal ? '#1d4ed8' : '#64748b',
        weight: principal ? 6 : 4,
        opacity: principal ? 0.9 : 0.7,
        dashArray: principal ? null : '6 6',
      }).addTo(capa);
      bordes.push(linea.getBounds());
    });
    L.circleMarker([origen.latitud, origen.longitud], { radius: 7, color: '#15803d' })
      .bindTooltip('Usted')
      .addTo(capa);
    mapa.fitBounds(bordes.reduce((a, b) => a.extend(b)), { padding: [24, 24] });

    const lista = document.createElement('ol');
    rutas.forEach((ruta, indice) => {
      const item = document.createElement('li');
      item.textContent = (indice === 0 ? 'Ruta recomendada: ' : 'Alternativa: ') + formatearResumen(ruta);
      lista.append(item);
    });
    resultado.replaceChildren(lista);
  }

  function limpiar() {
    capa.clearLayers();
    resultado.replaceChildren();
  }

  function setEstado(texto) {
    resultado.textContent = texto;
  }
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
