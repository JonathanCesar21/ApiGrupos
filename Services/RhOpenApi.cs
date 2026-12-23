using System.Text.Json;
using ApiGrupos.Controllers;
using ApiGrupos.Models;
using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace ApiGrupos.Services;

public class RhOpenApi : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(RhController)) return;
        var route = context.ApiDescription.RelativePath?.Split('/').Last();
        operation.Summary = route switch
        {
            "funcionarios" => "Cadastro dos funcionarios, com loja, cargo e dados pessoais vinculados.",
            "cargos" => "Cargos cadastrados em PremioFuncionario.",
            "lojas" => "Lojas cadastradas em Empresas.",
            "aniversariantes" => "Aniversariantes do mes; somente ativos por padrao.",
            "movimentacoes" => "Admissoes e desligamentos no periodo informado.",
            "resumo" => "Quadro atual, movimentacoes do periodo e salarios cadastrados dos ativos.",
            _ => "Consulta de RH."
        };
        operation.Description = "X-API-Key obrigatoria. Sem paginacao: page/pageSize retornam 400. " +
            "Consultas parametrizadas, timeout SQL de 60 segundos e cancelamento da requisicao. " +
            "As consultas de funcionarios exigem Fornecedor.Ckfuncionario = 1, inclusive nos indicadores. " +
            "LEFT JOINs preservam funcionarios sem cargo, loja ou cliente vinculado. " +
            (route == "resumo" ? "Retorna um objeto, inclusive quando nao ha funcionarios. " : "Retorna array completo; [] quando nao ha registros. ") +
            (route switch
            {
                "funcionarios" => "Sem situacao retorna todos, inclusive inativos. ativo e o inverso de Inativo, preservando NULL. " +
                    "loja.nome vem de Empresas.Fantasia, com alternativa Empresa quando NULL. " +
                    "Sexo false=masculino e true=feminino. WhatsApp e salario preservam os valores cadastrados. " +
                    "Idade calculada na dataReferencia, por padrao hoje em America/Sao_Paulo; nascimento ausente ou futuro resulta em idade NULL.",
                "aniversariantes" => "Sem mes usa o mes da dataReferencia, por padrao hoje em America/Sao_Paulo. " +
                    "Idade e a idade completa na referencia, nao a idade que sera completada no aniversario. " +
                    "Nascimento vem de Clientes pelo vinculo Fornecedor.codcli = Clientes.Codigo. Ordena por dia, nome e codigo.",
                "movimentacoes" => "dataInicio e dataFim obrigatorias e inclusivas, sem limite de dias. " +
                    "tipo=todos/admissao/desligamento. Um funcionario pode gerar dois eventos. " +
                    "Inclui ativos e inativos; loja e cargo sao os cadastrais atuais, sem reconstruir transferencias historicas.",
                "resumo" => "dataInicio/dataFim opcionais e informadas juntas: afetam apenas admitidos/desligados; " +
                    "sem periodo esses dois campos sao NULL. Ativos/inativos refletem Inativo atual e nao um quadro historico. " +
                    "Distribuicoes por loja e cargo incluem todos; por sexo/faixa etaria apenas ativos. " +
                    "Salarios total/medio usam Fornecedor.Salario dos ativos com valor informado, incluindo zero; " +
                    "NULL se nenhum salario conhecido. Media arredondada para duas casas. Nao consulta CPagar nem calcula folha paga.",
                "cargos" => "Retorna Codigo e Descricao de PremioFuncionario, incluindo cargos sem funcionarios vinculados.",
                "lojas" => "Retorna Codigo, Empresa, Cidade, Fantasia e Cep de Empresas, incluindo lojas sem funcionarios vinculados.",
                _ => ""
            });

        foreach (var parameter in operation.Parameters)
        {
            parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(parameter.Name);
            parameter.Description = parameter.Name switch
            {
                "codigo" => "Codigo exato do funcionario em Fornecedor.cod_for.",
                "loja" => "Codigo exato da loja cadastral. Aceita codigos numericos armazenados como texto, inclusive 05.",
                "codCargo" => "Codigo exato de Fornecedor.Cargo; cadastro em /api/rh/cargos.",
                "nome" => "Trecho literal do nome, de 1 a 200 caracteres; %, _ e [ sao tratados como texto. Comparacao conforme collation do banco.",
                "situacao" => "Situacao cadastral atual; todos inclui Inativo NULL.",
                "dataReferencia" => "Referencia para idade e, se mes omitido, para o mes dos aniversariantes. Padrao: hoje em America/Sao_Paulo. Nao reconstitui o quadro historico.",
                "mes" => "Mes do aniversario, entre 1 e 12; padrao e o mes da dataReferencia.",
                "dataInicio" => "Primeiro dia inclusivo do periodo, a partir de 1753-01-01.",
                "dataFim" => "Ultimo dia inclusivo do periodo, ate 9999-12-30.",
                "tipo" => "Tipo de evento; todos pode incluir admissao e desligamento do mesmo funcionario.",
                _ => parameter.Description
            };
            if (parameter.Name is "dataInicio" or "dataFim" or "dataReferencia")
            {
                parameter.Schema = new OpenApiSchema { Type = "string", Format = "date", Nullable = true };
                parameter.Required = route == "movimentacoes" && parameter.Name is "dataInicio" or "dataFim";
            }
            if (parameter.Name is "situacao" or "tipo")
            {
                var values = parameter.Name == "situacao" ? new[] { "todos", "ativos", "inativos" } : new[] { "todos", "admissao", "desligamento" };
                parameter.Schema.Enum = values.Select(value => (IOpenApiAny)new OpenApiString(value)).ToList();
                parameter.Schema.Default = new OpenApiString(parameter.Name == "situacao" && route == "aniversariantes" ? "ativos" : "todos");
            }
        }

        foreach (var (status, description) in new[]
        {
            ("400", "Filtro, periodo ou paginacao invalida."), ("401", "X-API-Key ausente ou invalida."),
            ("500", "Falha ao consultar ou interpretar a origem SQL."), ("503", "Banco ou API key nao configurados."),
            ("504", "Timeout de 60 segundos na consulta SQL.")
        }) operation.Responses[status] = new OpenApiResponse { Description = description };

        if (context.SchemaRepository.Schemas.TryGetValue(nameof(RhFuncionario), out var funcionario))
        {
            funcionario.Properties["salario"].Description = "Fornecedor.Salario; valor cadastrado, decimal nullable. Nao e pagamento nem folha realizada.";
            funcionario.Properties["cpf"].Description = "Clientes.CPF pelo vinculo Fornecedor.codcli = Clientes.Codigo. Texto nullable; preserva zeros e formatacao. NULL quando nao ha cliente vinculado ou CPF informado.";
            funcionario.Properties["ativo"].Description = "Inverso de Fornecedor.Inativo; NULL continua NULL.";
            funcionario.Properties["idade"].Description = "Anos completos na dataReferencia; NULL para nascimento ausente ou futuro. 29/02 completa anos em 28/02 nos anos nao bissextos.";
        }
    }
}
