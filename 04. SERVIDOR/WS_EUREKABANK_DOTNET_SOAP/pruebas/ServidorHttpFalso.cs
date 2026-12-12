using System.Net;
using System.Net.Sockets;
using System.Text;

namespace WS_EUREKABANK_DOTNET_SOAP.Pruebas
{
  // revisado y aprobado por Marcos Escobar
  /// <summary>
  /// Servidor HTTP mínimo en 127.0.0.1 con un puerto libre: responde a cada petición con el
  /// estado y el cuerpo indicados (después de una espera opcional) y guarda la última ruta.
  /// </summary>
  public sealed class ServidorHttpFalso : IDisposable
  {
    private readonly TcpListener escucha = new TcpListener(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource cancelar = new CancellationTokenSource();
    private readonly int estado;
    private readonly string cuerpo;
    private readonly TimeSpan espera;

    public string? UltimaRuta { get; private set; }
    public string Url => "http://127.0.0.1:" + ((IPEndPoint)escucha.LocalEndpoint).Port;

    public ServidorHttpFalso(int estado, string cuerpo, TimeSpan? espera = null)
    {
      this.estado = estado;
      this.cuerpo = cuerpo;
      this.espera = espera ?? TimeSpan.Zero;
      escucha.Start();
      _ = Task.Run(Atender);
    }

    private async Task Atender()
    {
      while (!cancelar.IsCancellationRequested)
      {
        TcpClient cliente;
        try { cliente = await escucha.AcceptTcpClientAsync(cancelar.Token); }
        catch (Exception) { return; }

        using (cliente)
        {
          try
          {
            NetworkStream red = cliente.GetStream();
            byte[] buffer = new byte[4096];
            StringBuilder peticion = new StringBuilder();
            while (!peticion.ToString().Contains("\r\n\r\n"))
            {
              int leidos = await red.ReadAsync(buffer, cancelar.Token);
              if (leidos == 0) break;
              peticion.Append(Encoding.ASCII.GetString(buffer, 0, leidos));
            }
            UltimaRuta = peticion.ToString().Split(' ').ElementAtOrDefault(1);

            if (espera > TimeSpan.Zero)
              await Task.Delay(espera, cancelar.Token);

            byte[] datos = Encoding.UTF8.GetBytes(cuerpo);
            string cabecera = $"HTTP/1.1 {estado} X\r\nContent-Type: application/json\r\n"
              + $"Content-Length: {datos.Length}\r\nConnection: close\r\n\r\n";
            await red.WriteAsync(Encoding.ASCII.GetBytes(cabecera), cancelar.Token);
            await red.WriteAsync(datos, cancelar.Token);
          }
          catch (Exception) { }
        }
      }
    }

    public void Dispose()
    {
      cancelar.Cancel();
      escucha.Stop();
    }
  }
}
