// Lógica pura de la ruta a una agencia (RF11). Sin DOM ni red: se prueba con node --test.
// Usa el servicio público de OSRM. Las coordenadas de OSRM van como longitud,latitud.

export const URL_OSRM = 'https://router.project-osrm.org';

/** URL de OSRM para ir de origen a destino. Cada punto es { latitud, longitud }. */
export function construirUrlRuta(origen, destino, base = URL_OSRM) {
  const puntos = `${origen.longitud},${origen.latitud};${destino.longitud},${destino.latitud}`;
  return `${base}/route/v1/driving/${puntos}?alternatives=true&overview=full&geometries=geojson`;
}

/**
 * Convierte la respuesta de OSRM en rutas legibles, ordenadas por menor tiempo:
 * la primera es la recomendada. Lanza un error con codigo si no hay ruta.
 */
export function resumirRutas(respuesta) {
  if (respuesta.code !== 'Ok' || !respuesta.routes?.length) {
    throw crearError(respuesta.code !== 'Ok' ? respuesta.code : 'NoRoute');
  }
  return [...respuesta.routes].sort((a, b) => a.duration - b.duration).map((ruta) => ({
    distanciaKm: Math.round(ruta.distance / 100) / 10,
    duracionMin: Math.round(ruta.duration / 60),
    // GeoJSON trae [longitud, latitud]; Leaflet usa [latitud, longitud]
    puntos: ruta.geometry.coordinates.map(([longitud, latitud]) => [latitud, longitud]),
  }));
}

/** URL de OSRM table: tiempos y distancias desde el usuario (fuente 0) hacia cada agencia. */
export function construirUrlTabla(origen, agencias, base = URL_OSRM) {
  const puntos = [origen, ...agencias].map((p) => `${p.longitud},${p.latitud}`).join(';');
  return `${base}/table/v1/driving/${puntos}?sources=0&annotations=duration,distance`;
}

/**
 * La agencia con menor tiempo estimado de conducción según OSRM table.
 * Las agencias sin camino (null) se ignoran. Lanza un error con codigo si no hay ninguna.
 */
export function elegirAgenciaMasRapida(respuesta, agencias) {
  if (respuesta.code !== 'Ok') {
    throw crearError(respuesta.code ?? 'NoRoute');
  }
  const duraciones = respuesta.durations?.[0] ?? [];
  const distancias = respuesta.distances?.[0] ?? [];
  let mejor = null;
  agencias.forEach((agencia, indice) => {
    // La columna 0 es el propio usuario
    const duracion = duraciones[indice + 1];
    if (duracion === null || duracion === undefined) {
      return;
    }
    if (mejor === null || duracion < mejor.duracion) {
      mejor = { agencia, duracion, distancia: distancias[indice + 1] ?? 0 };
    }
  });
  if (mejor === null) {
    throw crearError('NoRoute');
  }
  return {
    agencia: mejor.agencia,
    duracionMin: Math.round(mejor.duracion / 60),
    distanciaKm: Math.round(mejor.distancia / 100) / 10,
  };
}

/** "Ruta recomendada: ..." para la primera y "Alternativa N: ..." para las demás. */
export function etiquetaRuta(ruta, indice) {
  const nombre = indice === 0 ? 'Ruta recomendada' : `Alternativa ${indice}`;
  return `${nombre}: ${formatearResumen(ruta)}`;
}

/** Enlace para seguir la ruta en OpenStreetMap (navegación externa). */
export function urlNavegacionOsm(origen, destino) {
  const ruta = `${origen.latitud},${origen.longitud};${destino.latitud},${destino.longitud}`;
  return `https://www.openstreetmap.org/directions?engine=fossgis_osrm_car&route=${encodeURIComponent(ruta)}`;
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
