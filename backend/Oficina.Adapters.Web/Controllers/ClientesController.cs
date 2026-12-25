using Microsoft.AspNetCore.Mvc;
using Oficina.Application.Dtos;
using Oficina.Application.Services;

namespace Oficina.Adapters.Web.Controllers;

/// <summary>
/// Endpoints REST de clientes em /api/clientes: listagem, consulta, cadastro, alteração e exclusão. Exige
/// autenticação.
/// </summary>
/// <param name="servico">Serviço de aplicação dos clientes. Não nulo.</param>
[ApiController]
[Route("api/clientes")]
public sealed class ClientesController(ClienteService servico) : ControllerBase
{
    /// <summary>Lista clientes paginados, com busca por nome ou documento.</summary>
    /// <param name="busca">Termo de busca por nome ou documento. Opcional.</param>
    /// <param name="pagina">Número da página, começando em 1. Opcional.</param>
    /// <param name="tamanhoPagina">Itens por página. Opcional.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de clientes com o total de registros.</returns>
    /// <response code="200">Página de clientes.</response>
    /// <response code="400">Busca com caracteres inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet]
    public Task<PaginaResponse<ClienteResponse>> Listar(string? busca, int? pagina, int? tamanhoPagina,
        CancellationToken ct) => servico.ListarAsync(busca, pagina, tamanhoPagina, ct);

    /// <summary>Obtém um cliente pelo identificador.</summary>
    /// <param name="id">Identificador do cliente (GUID).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Dados do cliente.</returns>
    /// <response code="200">Cliente encontrado.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Cliente não encontrado.</response>
    [HttpGet("{id:guid}")]
    public Task<ClienteResponse> Obter(Guid id, CancellationToken ct) => servico.ObterAsync(id, ct);

    /// <summary>Cadastra um novo cliente. Retorna o cliente criado e o cabeçalho Location.</summary>
    /// <param name="request">Dados do cliente: nome, documento (CPF ou CNPJ) e telefone. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Cliente criado, com status 201.</returns>
    /// <response code="201">Cliente criado.</response>
    /// <response code="400">Dados inválidos (ex.: documento ou telefone inválidos).</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="409">Já existe cliente com o mesmo documento.</response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPost]
    [ProducesResponseType<ClienteResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ClienteResponse>> Criar(ClienteRequest request, CancellationToken ct)
    {
        var criado = await servico.CriarAsync(request, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>Altera os dados de um cliente existente.</summary>
    /// <param name="id">Identificador do cliente a alterar (GUID).</param>
    /// <param name="request">Novos dados do cliente. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Cliente com os dados atualizados.</returns>
    /// <response code="200">Cliente alterado.</response>
    /// <response code="400">Dados inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Cliente não encontrado.</response>
    /// <response code="409">Documento já usado por outro cliente, ou conflito de concorrência.</response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPut("{id:guid}")]
    public Task<ClienteResponse> Atualizar(Guid id, ClienteRequest request, CancellationToken ct) =>
        servico.AtualizarAsync(id, request, ct);

    /// <summary>Exclui um cliente que não possua veículos nem ordens de serviço vinculados.</summary>
    /// <param name="id">Identificador do cliente a excluir (GUID).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <response code="204">Cliente excluído.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Cliente não encontrado.</response>
    /// <response code="409">Cliente possui veículos ou ordens de serviço vinculados.</response>
    /// <returns>Sem conteúdo no corpo: 204 após a exclusão.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        await servico.ExcluirAsync(id, ct);
        return NoContent();
    }
}
