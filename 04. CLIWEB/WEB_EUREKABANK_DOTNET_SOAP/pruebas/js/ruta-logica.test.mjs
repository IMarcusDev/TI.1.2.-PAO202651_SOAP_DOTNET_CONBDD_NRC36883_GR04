// Pruebas de la lógica de la ruta (RF11). Se ejecutan con: node --test pruebas/js
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  construirUrlRuta,
  resumirRutas,
  formatearResumen,
  mensajeError,
  URL_OSRM,
  construirUrlTabla,
  elegirAgenciaMasRapida,
  etiquetaRuta,
  urlNavegacionOsm,
} from '../../wwwroot/js/ruta-logica.js';

const origen = { latitud: -0.2065, longitud: -78.4918 };
const destino = { latitud: -0.1773, longitud: -78.4846 };

test('construye la URL de OSRM con longitud antes que latitud y pide rutas alternativas', () => {
  assert.equal(
    construirUrlRuta(origen, destino),
    `${URL_OSRM}/route/v1/driving/-78.4918,-0.2065;-78.4846,-0.1773?alternatives=true&overview=full&geometries=geojson`
  );
});

test('la URL base es el servidor público de OSRM por HTTPS', () => {
  assert.equal(URL_OSRM, 'https://router.project-osrm.org');
});

test('resume cada ruta con distancia en km, duración en minutos y coordenadas lat/lon', () => {
  const respuesta = {
    code: 'Ok',
    routes: [
      {
        distance: 4415.3,
        duration: 436.2,
        geometry: { coordinates: [[-78.4918, -0.2065], [-78.4846, -0.1773]] },
      },
      {
        distance: 5100,
        duration: 640,
        geometry: { coordinates: [[-78.4918, -0.2065], [-78.49, -0.18], [-78.4846, -0.1773]] },
      },
    ],
  };

  const rutas = resumirRutas(respuesta);

  assert.equal(rutas.length, 2);
  assert.equal(rutas[0].distanciaKm, 4.4);
  assert.equal(rutas[0].duracionMin, 7);
  assert.deepEqual(rutas[0].puntos, [[-0.2065, -78.4918], [-0.1773, -78.4846]]);
  assert.equal(rutas[1].distanciaKm, 5.1);
  assert.equal(rutas[1].duracionMin, 11);
});

test('una respuesta de OSRM sin rutas lanza un error con el código', () => {
  assert.throws(() => resumirRutas({ code: 'NoRoute', routes: [] }), (e) => e.codigo === 'NoRoute');
});

test('el resumen usa coma decimal y minutos redondeados', () => {
  assert.equal(formatearResumen({ distanciaKm: 4.4, duracionMin: 7 }), '4,4 km · 7 min');
  assert.equal(formatearResumen({ distanciaKm: 12, duracionMin: 1 }), '12,0 km · 1 min');
});

test('si el usuario niega la ubicación, pide que la permita', () => {
  assert.equal(
    mensajeError({ codigo: 'UBICACION_DENEGADA' }),
    'Permita el acceso a su ubicación para calcular la ruta.'
  );
});

test('si OSRM no responde, lo dice sin inventar una ruta', () => {
  assert.equal(
    mensajeError(new TypeError('Failed to fetch')),
    'El servicio de rutas no responde. Intente más tarde.'
  );
});

test('si OSRM no encuentra ruta, lo dice', () => {
  assert.equal(
    mensajeError({ codigo: 'NoRoute' }),
    'No hay una ruta disponible hacia esa agencia.'
  );
});

// ---- Parte Práctica Tres: agencia más conveniente y mejor ruta ----

const agencias = [
  { id: 1, nombre: 'Agencia Matriz', latitud: -0.2065, longitud: -78.4918 },
  { id: 2, nombre: 'Agencia Iñaquito', latitud: -0.1773, longitud: -78.4846 },
  { id: 3, nombre: 'Agencia Quitumbe', latitud: -0.3167, longitud: -78.5473 },
];
const usuario = { latitud: -0.2, longitud: -78.5 };

test('pide a OSRM table los tiempos desde el usuario hacia todas las agencias', () => {
  assert.equal(
    construirUrlTabla(usuario, agencias),
    `${URL_OSRM}/table/v1/driving/-78.5,-0.2;-78.4918,-0.2065;-78.4846,-0.1773;-78.5473,-0.3167`
      + '?sources=0&annotations=duration,distance'
  );
});

test('recomienda la agencia con menor tiempo estimado de conducción', () => {
  const respuesta = {
    code: 'Ok',
    durations: [[0, 300, 120, 900]],
    distances: [[0, 1378.4, 3589.9, 17541.6]],
  };

  const mejor = elegirAgenciaMasRapida(respuesta, agencias);

  assert.equal(mejor.agencia.id, 2);
  assert.equal(mejor.duracionMin, 2);
  assert.equal(mejor.distanciaKm, 3.6);
});

test('ignora las agencias a las que OSRM no encuentra camino', () => {
  const respuesta = { code: 'Ok', durations: [[0, null, 500, 400]], distances: [[0, null, 4000, 3000]] };

  assert.equal(elegirAgenciaMasRapida(respuesta, agencias).agencia.id, 3);
});

test('si no hay camino a ninguna agencia, falla con NoRoute', () => {
  const respuesta = { code: 'Ok', durations: [[0, null, null, null]], distances: [[0, null, null, null]] };

  assert.throws(() => elegirAgenciaMasRapida(respuesta, agencias), (e) => e.codigo === 'NoRoute');
});

test('si OSRM table responde con error, falla con su código', () => {
  assert.throws(() => elegirAgenciaMasRapida({ code: 'InvalidQuery' }, agencias), (e) => e.codigo === 'InvalidQuery');
});

test('ordena las rutas por menor tiempo: la primera es la recomendada', () => {
  const respuesta = {
    code: 'Ok',
    routes: [
      { distance: 5100, duration: 640, geometry: { coordinates: [[-78.5, -0.2]] } },
      { distance: 6200, duration: 436, geometry: { coordinates: [[-78.5, -0.2]] } },
    ],
  };

  const rutas = resumirRutas(respuesta);

  assert.deepEqual(rutas.map((r) => r.duracionMin), [7, 11]);
  assert.equal(rutas[0].distanciaKm, 6.2);
});

test('etiqueta la recomendada y numera las alternativas', () => {
  assert.equal(etiquetaRuta({ distanciaKm: 4.4, duracionMin: 7 }, 0), 'Ruta recomendada: 4,4 km · 7 min');
  assert.equal(etiquetaRuta({ distanciaKm: 5.1, duracionMin: 11 }, 1), 'Alternativa 1: 5,1 km · 11 min');
  assert.equal(etiquetaRuta({ distanciaKm: 6, duracionMin: 12 }, 2), 'Alternativa 2: 6,0 km · 12 min');
});

test('arma el enlace de navegación en OpenStreetMap desde el usuario hasta la agencia', () => {
  assert.equal(
    urlNavegacionOsm(usuario, agencias[1]),
    'https://www.openstreetmap.org/directions?engine=fossgis_osrm_car&route=-0.2%2C-78.5%3B-0.1773%2C-78.4846'
  );
});
