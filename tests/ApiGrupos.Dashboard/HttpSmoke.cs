using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ApiGrupos.Controllers;

internal static class HttpSmoke
{
    public static string Root
    {
        get
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ApiGrupos.csproj"))) directory = directory.Parent;
            return directory?.FullName ?? throw new Exception("Raiz do projeto nao encontrada.");
        }
    }

    public static async Task RunAsync(bool exportOpenApi, Action<bool, string> check)
    {
        // Instancia isolada; nao chama nem substitui a API publicada.
        var listener = new TcpListener(IPAddress.Loopback, 0); listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port; listener.Stop();
        var key = Guid.NewGuid().ToString("N");
        var password = Guid.NewGuid().ToString("N");
        string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
        var workdir = Path.Combine(Root, "build-check", "dashboard-http"); Directory.CreateDirectory(workdir);
        var start = new ProcessStartInfo("dotnet") { WorkingDirectory = workdir, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        start.ArgumentList.Add(typeof(DashboardController).Assembly.Location);
        start.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{port}";
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["ConnectionStrings__DefaultConnection"] = "Server=127.0.0.1;Database=Unused;Encrypt=False;";
        start.Environment["ApiSecurity__ApiKeyHash"] = Hash(key);
        start.Environment["ApiSecurity__ApiKeyHeaderName"] = "X-API-Key";
        start.Environment["ApiSecurity__AdminUsername"] = "dashboard-test";
        start.Environment["ApiSecurity__AdminPasswordHash"] = Hash(password);
        using var process = Process.Start(start) ?? throw new Exception("Nao foi possivel iniciar API isolada.");
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri($"http://127.0.0.1:{port}"), Timeout = TimeSpan.FromSeconds(10) };
            var ready = false;
            for (var attempt = 0; attempt < 100; attempt++)
            {
                if (process.HasExited) throw new Exception("API isolada encerrou: " + await error + await output);
                try { using var ping = await client.GetAsync("/api/dashboard/titulos"); ready = true; break; }
                catch (HttpRequestException) { await Task.Delay(100); }
            }
            check(ready, "API isolada nao iniciou.");
            using (var unauthorized = await client.GetAsync("/api/dashboard/titulos")) check(unauthorized.StatusCode == HttpStatusCode.Unauthorized, "X-API-Key continua obrigatoria.");
            using (var unauthorized = await client.GetAsync("/api/produtos/fotos")) check(unauthorized.StatusCode == HttpStatusCode.Unauthorized, "Fotos: X-API-Key obrigatoria.");
            foreach (var route in new[] { "funcionarios", "cargos", "lojas", "aniversariantes", "movimentacoes", "resumo" })
            {
                using var unauthorizedRh = await client.GetAsync("/api/rh/" + route);
                check(unauthorizedRh.StatusCode == HttpStatusCode.Unauthorized, "RH: X-API-Key obrigatoria em " + route);
            }
            foreach (var route in new[] { "contas-a-pagar", "previsoes-pagar", "capitalizacao" })
            {
                using var unauthorized = await client.GetAsync("/api/dashboard/" + route);
                check(unauthorized.StatusCode == HttpStatusCode.Unauthorized, "Pagar: X-API-Key obrigatoria em " + route);
            }
            client.DefaultRequestHeaders.Add("X-API-Key", key);
            await ProdutosFotosChecks.HttpAsync(client, check);
            await RhChecks.HttpAsync(client, check);
            await ContasReceberChecks.HttpAsync(client, check);
            await RecebimentosChecks.HttpAsync(client, check);
            await AcordosHistoricoChecks.HttpAsync(client, check);
            await TerceirosEnvioChecks.HttpAsync(client, check);
            var valid = new[]
            {
                "capitalizacao?dataInicio=2026-11-01&dataFim=2026-11-30&loja=4",
                "recebimentos?dataInicio=2026-06-10&dataFim=2026-06-15", "titulos", "metas-lojas", "metas-vendedores", "vendedores",
                "entradas-a-confirmar", "transferencias", "ativacoes?dataInicio=2026-06-10&dataFim=2026-06-15", "referencias",
                "terceiros?dataInicio=2026-06-10&dataFim=2026-06-15&status=0", "vendas-agregado?dataInicio=2026-06-10&dataFim=2026-06-15",
                "entradas-agregado?dataInicio=2026-06-10&dataFim=2026-06-15",
                "contas-a-pagar", "previsoes-pagar",
                "contas-a-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&loja=1&codFornecedor=10&codCentroCusto=1&codGrupoCentroCusto=2&codFormaPagamento=1&pago=false",
                "contas-a-pagar?tipoData=cadastro&pago=nulo", "contas-a-pagar?pago=true",
                "previsoes-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&tipoData=cadastro&loja=1&codFornecedor=10&codCentroCusto=001&codGrupoCentroCusto=G01&tipo=true",
                "previsoes-pagar?tipo=false"
            };
            foreach (var path in valid)
            {
                using var response = await client.GetAsync("/api/dashboard/" + path);
                check(response.StatusCode == HttpStatusCode.ServiceUnavailable, $"Rota/contrato nao registrado: {path}; HTTP {(int)response.StatusCode}.");
            }
            foreach (var path in new[]
            {
                "capitalizacao", "capitalizacao?dataInicio=2026-11-30&dataFim=2026-11-01",
                "capitalizacao?dataInicio=2026-01-01&dataFim=2026-05-01",
                "recebimentos", "titulos?tipoData=invalido", "titulos?situacao=invalida", "titulos?page=1", "metas-lojas?mes=13",
                "metas-vendedores?ano=2021", "vendedores?loja=-1", "vendedores?loja=abc", "entradas-a-confirmar?dataInicio=2026-06-10",
                "transferencias?tipoTransferencia=invalido", "referencias?referencia=" + new string('x', 201),
                "vendas-agregado?dataInicio=2026-01-01&dataFim=2026-05-01", "titulos?dataInicio=2026-12-01&dataFim=2026-01-01",
                "recebimentos?dataInicio=0001-01-01&dataFim=0001-01-02", "transferencias?dataInicio=2026-01-01&dataFim=9999-12-31",
                "contas-a-pagar?pago=aberto", "contas-a-pagar?pago=0", "contas-a-pagar?tipoData=baixa", "contas-a-pagar?loja=abc",
                "contas-a-pagar?codFornecedor=-1", "contas-a-pagar?codCentroCusto=001A", "contas-a-pagar?codGrupoCentroCusto=-1", "contas-a-pagar?codFormaPagamento=-1",
                "contas-a-pagar?page=1", "previsoes-pagar?pageSize=1", "previsoes-pagar?tipo=nulo", "previsoes-pagar?tipo=1",
                "previsoes-pagar?tipoData=pedido", "previsoes-pagar?codCentroCusto=" + new string('x', 201),
                "previsoes-pagar?dataInicio=2026-11-01", "contas-a-pagar?dataInicio=2026-11-30&dataFim=2026-11-01",
                "previsoes-pagar?dataInicio=invalida&dataFim=2026-11-30", "contas-a-pagar?dataInicio=2026-11-01&dataFim=9999-12-31",
                "contas-a-pagar?pago=", "previsoes-pagar?tipo=", "previsoes-pagar?codCentroCusto=", "previsoes-pagar?codGrupoCentroCusto=%20"
            })
            {
                using var response = await client.GetAsync("/api/dashboard/" + path);
                check(response.StatusCode == HttpStatusCode.BadRequest, $"Validacao HTTP incorreta: {path}; {(int)response.StatusCode}.");
            }
            foreach (var path in new[]
            {
                "Subgrupos", "Subgrupos?page=1&pageSize=100", "Subgrupos/por-grupo/1", "Subgrupos/por-grupo/1?page=1&pageSize=100",
                "consulta-vendas?dataInicio=2026-06-10&dataFim=2026-06-15", "consulta-entradas?dataInicio=2026-06-10&dataFim=2026-06-15",
                "recebimentos/crediarista/titulos?dataInicio=2026-06-10&dataFim=2026-06-15",
                "recebimentos/crediarista/capitalizacao?dataInicio=2026-06-10&dataFim=2026-06-15"
            })
            {
                using var response = await client.GetAsync("/api/" + path);
                check(response.StatusCode == HttpStatusCode.ServiceUnavailable, "Rota legada mudou: " + path);
            }
            using (var protectedSwagger = await client.GetAsync("/swagger/v1/swagger.json")) check(protectedSwagger.StatusCode == HttpStatusCode.Unauthorized, "Swagger continua protegido por admin.");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes("dashboard-test:" + password)));
            using var swagger = await client.GetAsync("/swagger/v1/swagger.json");
            check(swagger.IsSuccessStatusCode, "Geracao OpenAPI falhou.");
            var specification = await swagger.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(specification);
            ProdutosFotosChecks.OpenApi(document.RootElement, check);
            RhChecks.OpenApi(document.RootElement, check);
            ContasReceberChecks.OpenApi(document.RootElement, check);
            RecebimentosChecks.OpenApi(document.RootElement, check);
            AcordosHistoricoChecks.OpenApi(document.RootElement, check);
            TerceirosEnvioChecks.OpenApi(document.RootElement, check);
            var paths = document.RootElement.GetProperty("paths");
            check(paths.EnumerateObject().Count(p => p.Name.StartsWith("/api/dashboard/")) == 15, "OpenAPI deve conter as 15 rotas dashboard.");
            var capitalizacao = paths.GetProperty("/api/dashboard/capitalizacao").GetProperty("get");
            check(capitalizacao.GetProperty("description").GetString()!.Contains("Cheques nao sao somados novamente pela baixa") &&
                capitalizacao.GetProperty("parameters").EnumerateArray().Where(p => p.GetProperty("name").GetString() is "dataInicio" or "dataFim")
                    .All(p => p.GetProperty("required").GetBoolean()), "Capitalizacao: regra e periodo obrigatorio no Swagger.");
            var capitalFields = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("CapitalizacaoItem").GetProperty("properties");
            check(capitalFields.TryGetProperty("valorCapitalizacao", out _) && capitalFields.TryGetProperty("dataCapitalizacao", out _) &&
                capitalFields.GetProperty("baixa").GetProperty("nullable").GetBoolean(), "Capitalizacao: valor, calendario e baixa nula no contrato.");
            foreach (var (route, dto, fields) in new[] { ("contas-a-pagar", "DashboardContaPagar", 16), ("previsoes-pagar", "DashboardPrevisaoPagar", 10) })
            {
                var operation = paths.GetProperty("/api/dashboard/" + route).GetProperty("get");
                var parameters = operation.GetProperty("parameters").EnumerateArray().ToArray();
                var dateType = parameters.Single(p => p.GetProperty("name").GetString() == "tipoData").GetProperty("schema");
                check(dateType.GetProperty("default").GetString() == "vencimento" && dateType.GetProperty("enum").EnumerateArray().Select(x => x.GetString()).SequenceEqual(new[] { "vencimento", "cadastro" }), "Pagar: datas e padrao documentados.");
                check(parameters.All(p => !p.TryGetProperty("required", out var required) || !required.GetBoolean()) && parameters.All(p => p.TryGetProperty("example", out _)), "Pagar: filtros opcionais com exemplos no Swagger.");
                var properties = document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty(dto).GetProperty("properties");
                check(properties.EnumerateObject().Count() == fields && properties.EnumerateObject().All(p => p.Value.GetProperty("nullable").GetBoolean() && p.Value.GetProperty("description").GetString()!.Length > 0), "Pagar: todos os campos e nulos documentados.");
                check(properties.GetProperty("vencimento").GetProperty("format").GetString() == (route == "contas-a-pagar" ? "date" : "date-time"), "Pagar: semantica de data do Power Query documentada.");
                check(properties.GetProperty("codCentroCusto").GetProperty("type").GetString() == (route == "contas-a-pagar" ? "integer" : "string"), "Pagar: tipos distintos de codigos documentados.");
                check(operation.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("example").ValueKind == JsonValueKind.Array, "Pagar: exemplo de resposta e array.");
                check(operation.GetProperty("description").GetString()!.Contains("Restricao obrigatoria de acesso: somente GrupoCentroCusto.Nome igual a fornecedores"), "Seguranca: restricao fixa documentada no Swagger.");
                check(operation.GetProperty("responses").GetProperty("200").GetProperty("content").GetProperty("application/json").GetProperty("example").EnumerateArray()
                    .All(item => string.Equals(item.GetProperty("grupoCentroCusto").GetString(), "fornecedores", StringComparison.OrdinalIgnoreCase)), "Seguranca: exemplos do Swagger nao mostram grupos fora do escopo permitido.");
            }
            var receiptParameters = paths.GetProperty("/api/dashboard/recebimentos").GetProperty("get").GetProperty("parameters").EnumerateArray().ToArray();
            check(receiptParameters.Single(p => p.GetProperty("name").GetString() == "tipoData").GetProperty("schema").GetProperty("default").GetString() == "baixa", "OpenAPI deve documentar nomes camelCase e defaults.");
            check(document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty("Subgrupo").GetProperty("properties").GetProperty("departamentoCodigo").GetProperty("type").GetString() == "integer", "departamentoCodigo deve ser numerico no OpenAPI.");
            check(document.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("ApiKey").GetProperty("name").GetString() == "X-API-Key", "Esquema de seguranca preservado.");
            if (exportOpenApi)
            {
                var directory = Path.Combine(Root, "docs"); Directory.CreateDirectory(directory);
                await File.WriteAllTextAsync(Path.Combine(directory, "openapi.json"), JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true }) + "\n");
                Console.WriteLine("PASS: docs/openapi.json gerado pelo Swagger da aplicacao.");
            }
        }
        finally
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync(); await Task.WhenAll(output, error);
        }
    }
}
