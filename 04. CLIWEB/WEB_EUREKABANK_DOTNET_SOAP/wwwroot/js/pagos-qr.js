// Pagos QR: lectura del código con la cámara (Parte Práctica Dos).
// Usa BarcodeDetector cuando el navegador lo soporta. Si no, el cliente pega el enlace.
// El enlace leído se envía al mismo formulario que el campo de texto: la validación está en el servidor.

const boton = document.getElementById('qr-camara');
const video = document.getElementById('qr-video');
const estado = document.getElementById('qr-estado');
const campo = document.getElementById('enlace');

function mostrar(texto) {
  estado.textContent = texto;
}

async function escanear() {
  if (!('BarcodeDetector' in window)) {
    mostrar('Su navegador no puede leer el QR con la cámara. Pegue el enlace del código.');
    return;
  }

  let flujo;
  try {
    flujo = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
  } catch {
    mostrar('No se pudo usar la cámara. Pegue el enlace del código.');
    return;
  }

  video.srcObject = flujo;
  video.hidden = false;
  await video.play();
  mostrar('Apunte la cámara al código QR.');

  const detector = new BarcodeDetector({ formats: ['qr_code'] });
  const temporizador = setInterval(async () => {
    const codigos = await detector.detect(video).catch(() => []);
    if (codigos.length === 0) {
      return;
    }
    clearInterval(temporizador);
    flujo.getTracks().forEach((pista) => pista.stop());
    campo.value = codigos[0].rawValue;
    campo.form.submit();
  }, 300);
}

if (boton && video && estado && campo) {
  boton.addEventListener('click', () => {
    escanear();
  });
}
