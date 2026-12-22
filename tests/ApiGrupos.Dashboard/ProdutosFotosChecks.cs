using System.Data;
using System.Net;
using System.Text.Json;
using ApiGrupos.Services;

internal static class ProdutosFotosChecks
{
    public static void Run(Action<bool, string> check)
    {
        using var table = new DataTable();
        table.Columns.Add("codigo", typeof(int));
        table.Columns.Add("referencia", typeof(string));
        table.Columns.Add("foto", typeof(object));
        table.Columns.Add("codcor", typeof(int));
        table.Columns.Add("Cor", typeof(string));
        var image = new byte[] { 0, 255, 216, 255, 128, 42 };
        table.Rows.Add(123, "001-REF", "https://exemplo.com/123.jpg", 10, "PRETO");
        table.Rows.Add(124, "002-REF", image, 11, "BRANCO");
        table.Rows.Add(125, DBNull.Value, DBNull.Value, DBNull.Value, DBNull.Value);
        table.Rows.Add(126, "004-REF", Array.Empty<byte>(), 12, "AZUL");

        using var reader = table.CreateDataReader();
        reader.Read();
        var text = ProdutoFotoReader.Read(reader);
        check(text.Codigo == 123 && text.Referencia == "001-REF" && text.CodCor == 10 && text.Cor == "PRETO" &&
            text.Foto == "https://exemplo.com/123.jpg", "Fotos: texto e vinculos devem ser preservados.");

        reader.Read();
        var binary = ProdutoFotoReader.Read(reader);
        check(Convert.FromBase64String(binary.Foto!).SequenceEqual(image), "Fotos: imagem binaria deve chegar intacta em Base64.");

        reader.Read();
        var missing = ProdutoFotoReader.Read(reader);
        check(missing.Codigo == 125 && missing.Referencia is null && missing.Foto is null && missing.CodCor is null && missing.Cor is null,
            "Fotos: LEFT JOIN sem correspondencia preserva todos os nulos.");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(missing, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        check(json.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet().SetEquals(new[] { "codigo", "referencia", "foto", "codcor", "cor" }) &&
            json.RootElement.GetProperty("foto").ValueKind == JsonValueKind.Null,
            "Fotos: nomes dos cinco campos e foto nula devem corresponder ao contrato.");

        reader.Read();
        check(ProdutoFotoReader.Read(reader).Foto == string.Empty, "Fotos: binario vazio difere de foto ausente.");
    }

    public static async Task HttpAsync(HttpClient client, Action<bool, string> check)
    {
        foreach (var query in new[] { "", "?codigo=123", "?referencia=001-REF", "?codigo=123&referencia=001-REF&page=2&pageSize=1",
            "?pageSize=150001", "?page=2147483647&pageSize=150000" })
        {
            using var response = await client.GetAsync("/api/produtos/fotos" + query);
            check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "Fotos: rota e filtros validos devem chegar a verificacao do banco: " + query);
        }

        foreach (var query in new[] { "?page=0", "?pageSize=0", "?page=-1", "?pageSize=-1", "?codigo=abc", "?referencia=" + new string('X', 101) })
        {
            using var response = await client.GetAsync("/api/produtos/fotos" + query);
            check(response.StatusCode == HttpStatusCode.BadRequest, "Fotos: parametros invalidos devem falhar antes da conexao: " + query);
        }
    }

    public static void OpenApi(JsonElement document, Action<bool, string> check)
    {
        var operation = document.GetProperty("paths").GetProperty("/api/produtos/fotos").GetProperty("get");
        var parameters = operation.GetProperty("parameters").EnumerateArray().Select(p => p.GetProperty("name").GetString()!).ToHashSet(StringComparer.OrdinalIgnoreCase);
        check(parameters.SetEquals(new[] { "codigo", "referencia", "page", "pageSize" }), "Fotos: Swagger deve expor somente os filtros e a paginacao publicos.");
        var responses = operation.GetProperty("responses");
        var choices = responses.GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("oneOf").EnumerateArray().ToArray();
        check(choices.Length == 2 && choices[0].GetProperty("type").GetString() == "array" && choices[1].TryGetProperty("$ref", out _),
            "Fotos: Swagger deve descrever o array e o objeto paginado.");
        var fields = document.GetProperty("components").GetProperty("schemas").GetProperty("ProdutoFoto").GetProperty("properties");
        check(fields.EnumerateObject().Select(p => p.Name).ToHashSet().SetEquals(new[] { "codigo", "referencia", "foto", "codcor", "cor" }) &&
            fields.GetProperty("foto").GetProperty("nullable").GetBoolean() && fields.GetProperty("codcor").GetProperty("nullable").GetBoolean(),
            "Fotos: Swagger deve preservar nomes e nulabilidade dos campos.");
    }
}
