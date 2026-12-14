using System.Data;
using ApiGrupos.Models;
using ApiGrupos.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ApiGrupos.Controllers;

[ApiController]
[Route("api/contas-receber")]
[Route("api/contasreceber")]
public class ContasReceberController(ConnectionStringProvider connectionStringProvider, ILogger<ContasReceberController> logger) : ControllerBase
{
    [HttpGet("titulos")]
    [ProducesResponseType(typeof(List<ContaReceberTitulo>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public Task<ActionResult> Titulos([FromQuery] ContasReceberQuery query, CancellationToken cancellationToken = default) =>
        Execute(() => ContasReceberSql.Titulos(query), resumo: false, cancellationToken);

    [HttpGet("resumo")]
    [ProducesResponseType(typeof(ContasReceberResumo), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public Task<ActionResult> Resumo([FromQuery] ContasReceberQuery query, CancellationToken cancellationToken = default) =>
        Execute(() => ContasReceberSql.Resumo(query), resumo: true, cancellationToken);

    private async Task<ActionResult> Execute(Func<ContasReceberCommand> build, bool resumo, CancellationToken cancellationToken)
    {
        ContasReceberCommand plan;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (ControllerContext.HttpContext?.Request.Query.Keys.Any(k =>
                k.Equals("page", StringComparison.OrdinalIgnoreCase) || k.Equals("pageSize", StringComparison.OrdinalIgnoreCase)) == true)
                return BadRequest("Esta consulta nao aceita page/pageSize. Use codCli ou um periodo para restringir os titulos.");
            plan = build();
        }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }

        var connectionString = connectionStringProvider.GetConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
            return StatusCode(StatusCodes.Status503ServiceUnavailable, "Credenciais do banco nao configuradas. Acesse /configuracao.");

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new SqlCommand(plan.Sql, connection) { CommandTimeout = ContasReceberSql.TimeoutSeconds };
            command.Parameters.AddRange(plan.Parameters.ToArray());
            await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SequentialAccess, cancellationToken);
            if (resumo)
            {
                if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Consulta de resumo sem resultado agregado.");
                return Ok(ContasReceberReader.Resumo(reader));
            }
            var titulos = new List<ContaReceberTitulo>();
            while (await reader.ReadAsync(cancellationToken)) titulos.Add(ContasReceberReader.Titulo(reader));
            return Ok(titulos);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }
        catch (SqlException) when (cancellationToken.IsCancellationRequested) { return new EmptyResult(); }
        catch (SqlException ex) when (ex.Number == -2)
        {
            return StatusCode(StatusCodes.Status504GatewayTimeout, $"A consulta excedeu o timeout de {ContasReceberSql.TimeoutSeconds} segundos.");
        }
        catch (Exception ex)
        {
            logger.LogError("Falha na consulta CReceber: {ErrorType}; SQL numero {SqlNumber}.", ex.GetType().Name, (ex as SqlException)?.Number);
            return StatusCode(StatusCodes.Status500InternalServerError, "Erro ao consultar contas a receber.");
        }
    }
}
