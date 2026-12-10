// Mapa de agencias (RF09/RF10): Leaflet + OpenStreetMap.
// Lee las agencias del atributo data-agencias (JSON) que dibuja el servidor.
// Al elegir una agencia (marcador o lista) emite el evento "agencia:seleccionada",
// que usa la ruta (RF11) sin acoplarse a este archivo.
(function () {
  const contenedor = document.getElementById('mapa');
  if (!contenedor || typeof L === 'undefined') {
    return;
  }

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
    marcador.on('click', () => seleccionar(agencia));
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
      seleccionar(entrada.agencia);
    });
  });

  function seleccionar(agencia) {
    document.dispatchEvent(new CustomEvent('agencia:seleccionada', { detail: agencia }));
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
})();
