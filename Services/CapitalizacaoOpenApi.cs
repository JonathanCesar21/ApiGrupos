using ApiGrupos.Models;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public static class CapitalizacaoOpenApi
{
    public static void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Summary = "Capitalizacao com STONE PIX, RV CARDS e CHEQUE PRE; sem formas CIELO.";
        operation.Description = "19 formas elegiveis. Demais pagamentos por Baixa em ContaReceber; CHEQUE PRE por DtPedido em CReceber, " +
            "pago ou nao, vinculado a uma venda pelo par pedido/loja. Cheques nao sao somados novamente pela baixa. " +
            "Periodo obrigatorio de ate 120 dias, dataFim inclusiva. Somar valorCapitalizacao (vlpago e alias de compatibilidade nesta rota). " +
            "Agrupar por dataCapitalizacao; baixa permanece a data real, inclusive nula ou fora do periodo. " +
            "lojaRecebimento restringe aos recebimentos e exclui os cheques desta fonte. Pedido REC AG. excluido. " +
            "A fonte completa /api/dashboard/recebimentos conserva todas as formas e somente baixas reais.";
        foreach (var parameter in operation.Parameters)
        {
            if (parameter.Name is "dataInicio" or "dataFim") parameter.Required = true;
            if (parameter.Name == "lojaRecebimento")
                parameter.Description = "Filtra a loja real de recebimento; exclui CHEQUE PRE, cuja fonte CReceber nao informa essa loja. Para capitalizacao completa da loja use loja.";
        }
        var schema = context.SchemaRepository.Schemas[nameof(CapitalizacaoItem)];
        var descriptions = new Dictionary<string, string>
        {
            ["dataCapitalizacao"] = "Baixa dos recebimentos; DtPedido do CHEQUE PRE. Usar no calendario do indicador.",
            ["origemCapitalizacao"] = "recebimento ou cheque-pre. Cheques vem de CReceber e podem estar sem baixa.",
            ["valorCapitalizacao"] = "Valor a somar. Recebimentos: vlpago original. CHEQUE PRE: Valor do titulo, independentemente de baixa.",
            ["vlpago"] = "Alias de valorCapitalizacao nesta rota para compatibilidade. Para CHEQUE PRE nao comprova pagamento.",
            ["baixa"] = "Baixa real, preservada inclusive nula; nao usar como calendario da capitalizacao.",
            ["lojaRecebimento"] = "EmpresaRec dos recebimentos; nula nos titulos CHEQUE PRE.",
            ["operador"] = "Operador do recebimento; nulo nos titulos CHEQUE PRE."
        };
        foreach (var (field, description) in descriptions) schema.Properties[field].Description = description;
    }
}
