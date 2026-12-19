using ApiGrupos.Controllers;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public class ContasReceberOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(ContasReceberController)) return;
        if (context.MethodInfo.Name == nameof(ContasReceberController.HistoricoAcordos))
        {
            AcordosHistoricoOpenApi.Apply(operation, context);
            return;
        }
        if (context.MethodInfo.Name == nameof(ContasReceberController.Recebimentos))
        {
            ContasReceberRecebimentosOpenApi.Apply(operation, context);
            return;
        }
        var resumo = context.MethodInfo.Name == nameof(ContasReceberController.Resumo);
        operation.Summary = resumo ? "Resumo de pagos e abertos de CReceber." : "Titulos pagos e abertos de CReceber, com historico completo por cliente.";
        operation.Description = "Consulta independente do dashboard. X-API-Key obrigatoria. " +
            "Com codCli, datas sao opcionais e nao ha limite de dias, nem corte de 70 dias ou data inicial de negocio. " +
            "Sem codCli, informar periodo de ate 120 dias inclusivos. Informar ambas as datas ou nenhuma; tipoData=vencimento por padrao. " +
            "situacao=todos por padrao; pagos usa Pago IS NOT NULL (incluindo false), abertos usa Pago IS NULL. " +
            "Valor e o valor nominal de CReceber, sem juros/descontos de recebimento e sem CReceberCob. " +
            "Timeout SQL de 60 segundos, com cancelamento. page/pageSize retornam 400. " +
            (resumo
                ? "Retorna um objeto agregado sobre os mesmos filtros dos titulos. Soma somente valores conhecidos; qtdTitulosSemValor informa titulos excluidos das somas por Valor NULL. Sem resultados, contagens e somas sao zero e datas sao null."
                : "Retorna array completo, [] sem resultados. seq identifica CReceber.Seq e vincula o titulo aos registros de recebimentos. Nulos e datas de negocio sem conversao UTC preservados. A descricao de FormaPG e agregada por codigo, sem excluir nem multiplicar titulos; se houver nomes divergentes para o mesmo codigo, usa MAX(Forma).");

        foreach (var parameter in operation.Parameters)
        {
            parameter.Name = char.ToLowerInvariant(parameter.Name[0]) + parameter.Name[1..];
            parameter.Description = parameter.Name switch
            {
                "codCli" => "Codigo positivo do cliente. Permite consultar todo o historico sem datas ou com periodo de qualquer duracao.",
                "loja" => "Filtro exato por CReceber.Empresa.",
                "codFormaPgt" => "Filtro exato por CReceber.FormaPagto; por exemplo, 907 para Cartao Ao Barulho.",
                "dataInicio" => "Inicio inclusivo YYYY-MM-DD; informar junto com dataFim. Minimo tecnico do SQL datetime: 1753-01-01.",
                "dataFim" => "Fim inclusivo YYYY-MM-DD; informar junto com dataInicio. Maximo: 9999-12-30.",
                "tipoData" => "Campo usado no periodo: vencimento (padrao), pedido ou baixa.",
                "situacao" => "todos (padrao), pagos (Pago IS NOT NULL) ou abertos (Pago IS NULL). Baixa nao define a situacao.",
                _ => parameter.Description
            };
            if (parameter.Name is "tipoData" or "situacao")
            {
                var values = parameter.Name == "tipoData" ? new[] { "vencimento", "pedido", "baixa" } : ["todos", "pagos", "abertos"];
                parameter.Schema.Enum = values.Select(v => (IOpenApiAny)new OpenApiString(v)).ToList();
                parameter.Schema.Default = new OpenApiString(values[0]);
            }
            if (parameter.Name == "codCli") parameter.Example = new OpenApiInteger(445717);
        }
    }
}
