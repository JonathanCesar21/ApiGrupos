using ApiGrupos.Models;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public static class AcordosHistoricoOpenApi
{
    public static void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Summary = "Historico de pedidos e parcelas utilizados para gerar acordos (CReceberArq).";
        operation.Description = "X-API-Key obrigatoria. Retorna um array com uma linha por registro de CReceberArq; [] sem resultados. " +
            "Sem filtros, consulta todo o historico preservado. Filtros opcionais sao combinados por AND e aplicados no SQL. " +
            "Nao agrupa nem elimina duplicidades e nao exige prefixo AC ou Acordo preenchido. " +
            "pedido identifica o pedido original; acordo e o vinculo registrado no arquivo. " +
            "valor e nominal da parcela original, nao valor pago ou saldo atual do acordo. " +
            "Periodo opcional, sem limite de duracao: informar dataInicio e dataFim juntas; tipoData=vencimento (padrao) ou pedido. " +
            "Datas inclusivas, horarios e NULL preservados, sem conversao UTC. Sem corte de 70 dias. " +
            "Timeout SQL de 60 segundos com cancelamento. Sem paginacao; page/pageSize e filtros desconhecidos retornam 400.";
        foreach (var parameter in operation.Parameters)
        {
            parameter.Name = char.ToLowerInvariant(parameter.Name[0]) + parameter.Name[1..];
            parameter.Description = parameter.Name switch
            {
                "codCli" => "Codigo positivo do cliente em CReceberArq.CodCli.",
                "empresa" => "Codigo da empresa de origem em CReceberArq.Empresa, maior ou igual a zero.",
                "acordo" => "Filtro por igualdade em CReceberArq.Acordo, de 1 a 200 caracteres. Preserva zeros e prefixos.",
                "pedido" => "Filtro por igualdade no pedido original, de 1 a 200 caracteres. Preserva zeros e prefixos.",
                "dataInicio" => "Inicio inclusivo YYYY-MM-DD; informar junto com dataFim. Minimo 1753-01-01.",
                "dataFim" => "Fim inclusivo YYYY-MM-DD; informar junto com dataInicio. Maximo 9999-12-30.",
                "tipoData" => "Campo do periodo: vencimento (padrao) ou pedido (DtPedido). Nao e a data de criacao do acordo.",
                _ => parameter.Description
            };
            if (parameter.Name == "tipoData")
            {
                parameter.Schema.Enum = new[] { "vencimento", "pedido" }.Select(v => (IOpenApiAny)new OpenApiString(v)).ToList();
                parameter.Schema.Default = new OpenApiString("vencimento");
            }
        }
        if (!context.SchemaRepository.Schemas.TryGetValue(nameof(AcordoHistoricoItem), out var schema)) return;
        foreach (var (name, description) in new[]
        {
            ("codCli", "Codigo do cliente no registro arquivado."),
            ("vencimento", "Vencimento da parcela original, sem conversao UTC."),
            ("valor", "Valor nominal original da parcela; nao comprova pagamento. NULL nao e zero."),
            ("parcela", "Numero da parcela do pedido original."),
            ("total_parcelas", "NParcelas do pedido original; alias Total_parcelas do SELECT informado."),
            ("pedido", "Pedido original utilizado na geracao do acordo."),
            ("dtPedido", "Data e hora do pedido original; nao informa quando o acordo foi gerado."),
            ("empresa", "Empresa de origem do registro arquivado."),
            ("acordo", "Identificador do acordo vinculado, preservado como texto ou NULL.")
        }) schema.Properties[name].Description = description;
    }
}
