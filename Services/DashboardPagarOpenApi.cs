using ApiGrupos.Models;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

internal static class DashboardPagarOpenApi
{
    internal static void Apply(OpenApiOperation operation, OperationFilterContext context, string route)
    {
        var contas = route == "contas-a-pagar";
        operation.Summary = contas
            ? "Despesas: somente grupo fornecedores, desde 2017, incluindo pagos e abertos."
            : "Previsoes Pagar: somente grupo fornecedores, desde 2023, incluindo todos os tipos.";
        operation.Description =
            "Retorna array completo e [] quando nao ha linhas. X-API-Key obrigatoria; page/pageSize retornam 400. " +
            "Restricao obrigatoria de acesso: somente GrupoCentroCusto.Nome igual a fornecedores, sem distinguir maiusculas. " +
            "Essa regra e fixa no SQL, nao pode ser desativada por parametros; codGrupoCentroCusto apenas restringe dentro desse grupo. " +
            "Periodo opcional, sem limite de dias; informar dataInicio e dataFim juntas. dataFim inclusiva usa < dia seguinte. " +
            "tipoData=vencimento por padrao; cadastro nao e data de pagamento. O corte historico por Vencimento permanece mesmo ao filtrar cadastro. " +
            "Nulos e valores decimais preservados; nenhum agrupamento, DISTINCT, saldo calculado ou filtro automatico de loja/pagamento/tipo. " +
            "Timeout SQL de 60 segundos e cancelamento da requisicao. Tipos fisicos, precisao/escala e cardinalidade reais pendentes de homologacao SQL. " +
            (contas
                ? "INNER JOIN em CentroCusto, GrupoCentroCusto, Fornecedor e FormaPG, como no Power BI; Vencimento >= 2017-01-01. " +
                  "Vencimento e Cadastro sao datas sem horario, conforme Power Query, sem conversao de fuso. ValorPago vem de Vlpago, " +
                  "independente de Pago; residual analitico = SUM(valor) - SUM(valorPago), inclusive negativo. " +
                  "Exemplo: /api/dashboard/contas-a-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&loja=1. " +
                  "Para Pago IS NULL acrescente &pago=nulo; para false use &pago=false."
                : "INNER JOIN em GrupoCentroCusto e CentroCusto, como no Power BI; Vencimento >= 2023-01-01. " +
                  "Vencimento e DtCadastro preservam horario original em ISO sem Z/fuso. O alias original GrupoCentorCusto e exposto como grupoCentroCusto. " +
                  "Codigos de centro/grupo sao textos, preservando zeros e letras. tipo e texto true/false (equivalencias explicitas: booleanos, 0/1 e textos true/false); " +
                  "NULL continua null, valores inesperados retornam 500 para investigacao da origem. " +
                  "Previsoes e despesas sao fontes separadas: nao somar automaticamente, pois pode haver sobreposicao. " +
                  "Exemplo: /api/dashboard/previsoes-pagar?dataInicio=2026-11-01&dataFim=2026-11-30&loja=1&tipo=true.");

        foreach (var parameter in operation.Parameters)
        {
            parameter.Required = false;
            parameter.Description = parameter.Name switch
            {
                "dataInicio" => "Inicio inclusivo YYYY-MM-DD (minimo 1753-01-01). Informar junto com dataFim; sem periodo inclui toda a origem apos o corte historico.",
                "dataFim" => "Fim inclusivo YYYY-MM-DD (maximo 9999-12-30), inclusive registros com horario no ultimo dia. Informar junto com dataInicio.",
                "tipoData" => contas ? "Coluna do periodo: vencimento (padrao) ou cadastro (CPagar.Cadastro)." : "Coluna do periodo: vencimento (padrao) ou cadastro (ItemPrevisao.DtCadastro).",
                "loja" => "Filtro exato por Empresa (inteiro nao negativo). Nao substitui autorizacao por loja.",
                "codFornecedor" => "Filtro exato por CodFor (inteiro nao negativo). Cadastro disponivel em GET /api/fornecedor.",
                "codCentroCusto" => contas ? "Filtro exato por CPagar.CentroCusto (inteiro nao negativo)." : "Filtro exato textual por ItemPrevisao.CentroCusto; de 1 a 200 caracteres, sem remover zeros a esquerda.",
                "codGrupoCentroCusto" => (contas ? "Filtro exato por CPagar.CodGrupo (inteiro nao negativo)." : "Filtro exato textual por ItemPrevisao.Codgrupo; de 1 a 200 caracteres, preservando zeros e letras.") + " Nao remove a restricao obrigatoria ao nome fornecedores; codigos de outros grupos retornam [].",
                "codFormaPagamento" => "Filtro exato por CPagar.FormaPagto (inteiro nao negativo).",
                "pago" => "true = Pago=1; false = Pago=0; nulo = Pago IS NULL. Omitir inclui todos. false e nulo sao distintos; nao classifica situacao financeira.",
                "tipo" => "Texto true (previsao de pagamento) ou false (previsao de compra). Omitir inclui ambos e nulos. Nao usa truthiness de textos.",
                _ => parameter.Description
            };
            if (parameter.Name == "tipoData")
            {
                parameter.Schema.Enum = [new OpenApiString("vencimento"), new OpenApiString("cadastro")];
                parameter.Schema.Default = new OpenApiString("vencimento");
            }
            if (parameter.Name == "pago") parameter.Schema.Enum = [new OpenApiString("true"), new OpenApiString("false"), new OpenApiString("nulo")];
            if (parameter.Name == "tipo") parameter.Schema.Enum = [new OpenApiString("true"), new OpenApiString("false")];
            parameter.Example = parameter.Name switch
            {
                "dataInicio" => new OpenApiString("2026-11-01"),
                "dataFim" => new OpenApiString("2026-11-30"),
                "tipoData" => new OpenApiString("vencimento"),
                "pago" => new OpenApiString("false"),
                "tipo" => new OpenApiString("true"),
                "codCentroCusto" when !contas => new OpenApiString("001"),
                "codGrupoCentroCusto" when !contas => new OpenApiString("G01"),
                _ => new OpenApiInteger(1)
            };
        }

        var dtoName = contas ? nameof(DashboardContaPagar) : nameof(DashboardPrevisaoPagar);
        var descriptions = new Dictionary<string, string>
        {
            ["vencimento"] = contas ? "CPagar.Vencimento; data sem horario YYYY-MM-DD, conforme Power Query." : "ItemPrevisao.Vencimento; ISO 8601 com horario original, sem conversao UTC.",
            ["valor"] = contas ? "CPagar.Valor; decimal .NET, numero JSON nullable. Valor nominal inclusive de contas pagas; nao e saldo." : "ItemPrevisao.Valor; decimal .NET, numero JSON nullable; nao substitui null por zero.",
            ["loja"] = contas ? "CPagar.Empresa (alias Loja); inteiro nullable." : "ItemPrevisao.Empresa (alias Loja); inteiro nullable.",
            ["codFornecedor"] = contas ? "CPagar.CodFor; inteiro nullable." : "ItemPrevisao.CodFor; inteiro nullable.",
            ["codCentroCusto"] = contas ? "CPagar.CentroCusto; inteiro nullable." : "ItemPrevisao.CentroCusto; texto nullable, preserva zeros a esquerda e letras.",
            ["codGrupoCentroCusto"] = contas ? "CPagar.CodGrupo; inteiro nullable." : "ItemPrevisao.Codgrupo; texto nullable, preserva zeros a esquerda e letras.",
            ["grupoCentroCusto"] = "GrupoCentroCusto.Nome; somente fornecedores (sem distinguir maiusculas), preservando a grafia da origem." + (contas ? "" : " Mapeia o alias original GrupoCentorCusto (grafia do SQL do Power BI)."),
            ["centroCusto"] = "CentroCusto.Nome; texto original nullable.",
            ["codFormaPagamento"] = "CPagar.FormaPagto; inteiro nullable.",
            ["formaPagamento"] = "FormaPG.Forma; texto original nullable, preservando espacos.",
            ["valorPago"] = "CPagar.Vlpago; decimal .NET nullable, preserva precisao sem arredondamento. Nao deriva de Valor nem de Pago.",
            ["operador"] = "CPagar.Operador; texto nullable.",
            ["cadastro"] = "CPagar.Cadastro; data sem horario YYYY-MM-DD, conforme Power Query. Nao representa pagamento/baixa.",
            ["fornecedor"] = "Fornecedor.nome_for; texto nullable.",
            ["observacao"] = "CPagar.Observacao; texto nullable.",
            ["pago"] = "CPagar.Pago; bool? JSON true/false/null. false e null permanecem distinguiveis.",
            ["tipo"] = "ItemPrevisao.Previsao; texto true/false ou null. Equivalencias 1/0 e booleanos sao explicitas; outros valores causam falha da origem (500).",
            ["dtCadastro"] = "ItemPrevisao.DtCadastro; ISO 8601 com horario original e sem deslocamento de fuso. Nao e pagamento/baixa."
        };
        if (context.SchemaRepository.Schemas.TryGetValue(dtoName, out var schema))
        {
            foreach (var (name, property) in schema.Properties)
            {
                property.Description = descriptions[name];
                property.Nullable = true;
                if (name is "valor" or "valorPago") property.Format = "decimal";
            }
            if (!contas) schema.Properties["tipo"].Enum = [new OpenApiString("true"), new OpenApiString("false"), new OpenApiNull()];
        }
        var example = contas
            ? """[{"vencimento":"2026-11-30","codCentroCusto":1,"grupoCentroCusto":"Fornecedores","centroCusto":"Financeiro","codFormaPagamento":1,"formaPagamento":"BOLETO","codGrupoCentroCusto":2,"valor":100.1250,"valorPago":120.2500,"operador":null,"cadastro":"2026-11-01","loja":1,"codFornecedor":10,"fornecedor":"Fornecedor exemplo","observacao":null,"pago":false}]"""
            : """[{"vencimento":"2026-11-30T15:30:00","valor":100.1250,"loja":1,"tipo":"true","codFornecedor":10,"codGrupoCentroCusto":"G01","codCentroCusto":"001","dtCadastro":"2026-11-01T09:45:00","grupoCentroCusto":"Fornecedores","centroCusto":"Estoque"},{"vencimento":"2026-11-30T00:00:00","valor":null,"loja":1,"tipo":null,"codFornecedor":null,"codGrupoCentroCusto":"G01","codCentroCusto":"001","dtCadastro":null,"grupoCentroCusto":"Fornecedores","centroCusto":"Estoque"}]""";
        operation.Responses["200"].Description = "Array completo; [] sem resultados. Todos os campos aceitam null; exemplo sintetico.";
        operation.Responses["200"].Content["application/json"].Example = OpenApiAnyFactory.CreateFromJson(example);
    }
}
