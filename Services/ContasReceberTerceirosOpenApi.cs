using ApiGrupos.Controllers;
using ApiGrupos.Models;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public class ContasReceberTerceirosOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(ContasReceberTerceirosController)) return;

        operation.Summary = context.MethodInfo.Name == nameof(ContasReceberTerceirosController.GetTitulos)
            ? "Titulos de cobranca externa e acordos de CReceberCob."
            : "Resumo de CReceberCob por cliente e cobranca, com filtro por tipo.";
        operation.Description = "Status identifica o tipo: 0 = cobranca externa; 1 = acordo. " +
            "Status nao indica pagamento ou quitacao. Sem status, a consulta nao separa os tipos. " +
            "Para reproduzir o recorte Enviados para Cobranca Externa do ERP, usar status=0 e enviado=true (DtEnvio IS NOT NULL). " +
            "enviado=false seleciona DtEnvio IS NULL; omitido preserva todos os registros do tipo. " +
            "Titulos enviados para cobranca externa nao possuem valores pagos nesta fonte. " +
            "Valor e valorTotalSemJuros sao nominais, nao recebimentos efetivos. " +
            "Recebimento, DtRetorno e contagens de datas preenchidas nao comprovam valor recebido. " +
            "somenteEmAberto=true (padrao) filtra Recebimento IS NULL; use false para consultar todos os registros do tipo. " +
            "Informe codCli ou dataInicio e dataFim. X-API-Key obrigatoria.";

        foreach (var parameter in operation.Parameters)
        {
            if (parameter.Name.Equals("status", StringComparison.OrdinalIgnoreCase))
            {
                parameter.Description = "Tipo do registro: 0 = cobranca externa; 1 = acordo. Para enviados do ERP, combine status=0 e enviado=true. Nao e situacao de pagamento. Omitido: nao filtra por status.";
                parameter.Example = new OpenApiInteger(0);
            }
            if (parameter.Name.Equals("somenteEmAberto", StringComparison.OrdinalIgnoreCase))
                parameter.Description = "Padrao true: Recebimento IS NULL. False: inclui registros com ou sem essa data; nao apura valores pagos.";
            if (parameter.Name.Equals("enviado", StringComparison.OrdinalIgnoreCase))
                parameter.Description = "true: DtEnvio IS NOT NULL; false: DtEnvio IS NULL; omitido: nao filtra a data de envio. Combine status=0 e enviado=true para o recorte de enviados externos validado no ERP. Nao indica pagamento.";
        }

        if (context.SchemaRepository.Schemas.TryGetValue(nameof(ContaReceberTerceiroTitulo), out var titulo))
        {
            titulo.Properties["status"].Description = "0 = cobranca externa; 1 = acordo. Classifica o tipo, nao a quitacao. O recorte de enviados do ERP exige tambem DtEnvio preenchida.";
            titulo.Properties["valor"].Description = "Valor nominal do titulo, sem apuracao de juros, descontos ou pagamentos.";
            titulo.Properties["recebimento"].Description = "Data registrada em CReceberCob; isoladamente nao comprova valor efetivamente recebido.";
        }
        if (context.SchemaRepository.Schemas.TryGetValue(nameof(ContaReceberTerceiroClienteResumo), out var resumo))
        {
            resumo.Properties["valorTotalSemJuros"].Description = "Soma dos valores nominais dos titulos filtrados. Nao e total recebido.";
            resumo.Properties["qtdeComRecebimento"].Description = "Contagem de Recebimento preenchido; nao comprova valores pagos.";
            resumo.Properties["qtdeComRetorno"].Description = "Contagem de DtRetorno preenchido; nao comprova pagamento.";
        }
    }
}
