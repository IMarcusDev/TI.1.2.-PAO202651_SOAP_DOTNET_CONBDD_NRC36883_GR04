namespace ec.edu.monster.fakes;

// revisado y aprobado por Marcos Escobar
public partial class Navegador
{
    /// <summary>Posts to a route other than the page that shows the form (e.g. /admin-agencias/estado).</summary>
    public async Task<HttpResponseMessage> PostDesdeAsync(string pagina, string ruta, params (string Nombre, string Valor)[] campos)
    {
        string token = TokenDe(await HtmlAsync(pagina));
        var formulario = new List<KeyValuePair<string, string>> { new("__RequestVerificationToken", token) };
        formulario.AddRange(campos.Select(c => new KeyValuePair<string, string>(c.Nombre, c.Valor)));
        return await Cliente.PostAsync(ruta, new FormUrlEncodedContent(formulario));
    }
}
