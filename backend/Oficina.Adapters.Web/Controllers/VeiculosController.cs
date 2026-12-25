using Microsoft.AspNetCore.Mvc;
using Oficina.Application.Dtos;
using Oficina.Application.Services;

namespace Oficina.Adapters.Web.Controllers;

/// <summary>
/// Endpoints REST de veículos e equipamentos em /api/veiculos: listagem, consulta, cadastro, alteração e exclusão.
/// Exige autenticação.
/// </summary>
/// <param name="servico">Serviço de aplicação dos veículos e equipamentos. Não nulo.</param>
[ApiController]
[Route("api/veiculos")]
public sealed class VeiculosController(VeiculoService servico) : ControllerBase
{
    /// <summary>
    /// Lista veículos e equipamentos paginados, com filtro por cliente e busca por placa, série, modelo ou marca.
    /// </summary>
    /// <param name="clienteId">Filtra pelo cliente dono dos veículos. Opcional.</param>
    /// <param name="busca">Termo de busca por placa, série, modelo ou marca. Opcional.</param>
    /// <param name="pagina">Número da página, começando em 1. Opcional.</param>
    /// <param name="tamanhoPagina">Itens por página. Opcional.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de veículos com o total de registros.</returns>
    /// <response code="200">Página de veículos.</response>
    /// <response code="400">Busca com caracteres inválidos.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    [HttpGet]
    public Task<PaginaResponse<VeiculoResponse>> Listar(Guid? clienteId, string? busca, int? pagina, int? tamanhoPagina,
        CancellationToken ct) => servico.ListarAsync(clienteId, busca, pagina, tamanhoPagina, ct);

    /// <summary>Obtém um veículo ou equipamento pelo identificador.</summary>
    /// <param name="id">Identificador do veículo (GUID).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Dados do veículo.</returns>
    /// <response code="200">Veículo encontrado.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Veículo não encontrado.</response>
    [HttpGet("{id:guid}")]
    public Task<VeiculoResponse> Obter(Guid id, CancellationToken ct) => servico.ObterAsync(id, ct);

    /// <summary>
    /// Cadastra um veículo ou equipamento vinculado a um cliente. Retorna o veículo criado e o cabeçalho Location.
    /// </summary>
    /// <param name="request">
    /// Dados do veículo: cliente, modelo, marca, placa ou série e demais campos. Não nulo.
    /// </param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Veículo criado, com status 201.</returns>
    /// <response code="201">Veículo criado.</response>
    /// <response code="400">Dados inválidos, placa ou série inválida ou cliente inexistente.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="409">Já existe veículo com a mesma placa ou série.</response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPost]
    [ProducesResponseType<VeiculoResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<VeiculoResponse>> Criar(VeiculoRequest request, CancellationToken ct)
    {
        var criado = await servico.CriarAsync(request, ct);
        return CreatedAtAction(nameof(Obter), new { id = criado.Id }, criado);
    }

    /// <summary>
    /// Altera um veículo ou equipamento existente. Não permite trocar de cliente se houver ordens de serviço.
    /// </summary>
    /// <param name="id">Identificador do veículo a alterar (GUID).</param>
    /// <param name="request">Novos dados do veículo. Não nulo.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Veículo com os dados atualizados.</returns>
    /// <response code="200">Veículo alterado.</response>
    /// <response code="400">Dados inválidos ou cliente inexistente.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Veículo não encontrado.</response>
    /// <response code="409">
    /// Placa ou série já usada por outro veículo, ou troca de cliente com ordens vinculadas.
    /// </response>
    /// <response code="413">Corpo acima do limite de 256 KB.</response>
    [HttpPut("{id:guid}")]
    public Task<VeiculoResponse> Atualizar(Guid id, VeiculoRequest request, CancellationToken ct) =>
        servico.AtualizarAsync(id, request, ct);

    /// <summary>Exclui um veículo ou equipamento que não possua ordens de serviço vinculadas.</summary>
    /// <param name="id">Identificador do veículo a excluir (GUID).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <response code="204">Veículo excluído.</response>
    /// <response code="401">Token ausente, inválido ou expirado.</response>
    /// <response code="404">Veículo não encontrado.</response>
    /// <response code="409">Veículo possui ordens de serviço vinculadas.</response>
    /// <returns>Sem conteúdo no corpo: 204 após a exclusão.</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        await servico.ExcluirAsync(id, ct);
        return NoContent();
    }
}
