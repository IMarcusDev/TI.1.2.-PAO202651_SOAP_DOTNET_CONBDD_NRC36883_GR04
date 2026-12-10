// Lógica pura de la ruta a una agencia (RF11). Sin DOM ni red: se prueba con node --test.
// Usa el servicio público de OSRM. Las coordenadas de OSRM van como longitud,latitud.

export const URL_OSRM = 'https://router.project-osrm.org';

/** URL de OSRM para ir de origen a destino. Cada punto es { latitud, longitud }. */
export function construirUrlRuta(origen, destino, base = URL_OSRM) {
  const puntos = `${origen.longitud},${origen.latitud};${destino.longitud},${destino.latitud}`;
  return `${base}/route/v1/driving/${puntos}?alternatives=true&overview=full&geometries=geojson`;
}

/** Convierte la respuesta de OSRM en rutas legibles. Lanza un error con codigo si no hay ruta. */
export function resumirRutas(respuesta) {
  if (respuesta.code !== 'Ok' || !respuesta.routes?.length) {
    throw crearError(respuesta.code !== 'Ok' ? respuesta.code : 'NoRoute');
  }
  return respuesta.routes.map((ruta) => ({
    distanciaKm: Math.round(ruta.distance / 100) / 10,
    duracionMin: Math.round(ruta.duration / 60),
    // GeoJSON trae [longitud, latitud]; Leaflet usa [latitud, longitud]
    puntos: ruta.geometry.coordinates.map(([longitud, latitud]) => [latitud, longitud]),
  }));
}

/** "4,4 km · 7 min": coma decimal, como se escribe en Ecuador. */
export function formatearResumen(ruta) {
  return `${ruta.distanciaKm.toFixed(1).replace('.', ',')} km · ${ruta.duracionMin} min`;
}

/** Mensaje para el usuario según el motivo del fallo. Nunca inventa una ruta. */
export function mensajeError(error) {
  switch (error?.codigo) {
    case 'UBICACION_DENEGADA':
      return 'Permita el acceso a su ubicación para calcular la ruta.';
    case 'UBICACION_NO_DISPONIBLE':
      return 'No se pudo obtener su ubicación. Intente nuevamente.';
    case 'NoRoute':
      return 'No hay una ruta disponible hacia esa agencia.';
    default:
      return 'El servicio de rutas no responde. Intente más tarde.';
  }
}

function crearError(codigo) {
  const error = new Error(codigo);
  error.codigo = codigo;
  return error;
}
