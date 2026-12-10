// Pruebas de la lógica de la ruta (RF11). Se ejecutan con: node --test pruebas/js
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  construirUrlRuta,
  resumirRutas,
  formatearResumen,
  mensajeError,
  URL_OSRM,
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
