using Oficina.Application.Dtos;
using Oficina.Application.Helpers;
using Oficina.Domain.Entities;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Ports;

namespace Oficina.Application.Services;

/// <summary>
/// Caso de uso de clientes: listagem, consulta, cadastro, atualização e exclusão, garantindo documento único
/// e que clientes com vínculos não sejam excluídos.
/// </summary>
/// <param name="clientes">Repositório de clientes.</param>
/// <param name="unidade">Unidade de trabalho que grava as alterações.</param>
/// <param name="relogio">Fonte de tempo, usada para registrar a data de criação.</param>
public sealed class ClienteService(IClienteRepository clientes, IUnidadeDeTrabalho unidade, TimeProvider relogio)
{
    /// <summary>
    /// Lista clientes paginados, com busca opcional por texto.
    /// </summary>
    /// <param name="busca">Texto de busca; nulo para não filtrar. Não pode conter caractere nulo.</param>
    /// <param name="pagina">Página pedida, a partir de 1; nulo vira 1.</param>
    /// <param name="tamanhoPagina">Tamanho da página, limitado entre 1 e 100; nulo vira 20.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Página de clientes no formato de resposta da API.</returns>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">Lançada quando o texto de busca contém caractere
    /// nulo.</exception>
    public Task<PaginaResponse<ClienteResponse>> ListarAsync(string? busca, int? pagina, int? tamanhoPagina,
        CancellationToken ct) =>
        PaginacaoHelper.ListarAsync(pagina, tamanhoPagina,
            (p, t) => clientes.ListarAsync(BuscaHelper.Validar(busca), p, t, ct), ClienteResponse.De);

    /// <summary>
    /// Obtém um cliente pelo identificador.
    /// </summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Dados do cliente no formato de resposta da API.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o cliente não existe.</exception>
    public async Task<ClienteResponse> ObterAsync(Guid id, CancellationToken ct) =>
        ClienteResponse.De(await BuscarAsync(id, ct));

    /// <summary>
    /// Cadastra um novo cliente, validando os dados e garantindo que o documento ainda não esteja em uso.
    /// </summary>
    /// <param name="request">Dados do cliente: nome, telefone e documento (CPF ou CNPJ).</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O cliente criado no formato de resposta da API.</returns>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">Lançada quando algum dado é inválido.</exception>
    /// <exception cref="ConflitoException">Lançada quando já existe cliente com o mesmo documento.</exception>
    public async Task<ClienteResponse> CriarAsync(ClienteRequest request, CancellationToken ct)
    {
        var cliente = new Cliente(request.Nome, request.Telefone, request.Documento, relogio.GetUtcNow());
        await GarantirDocumentoLivreAsync(cliente, ct);
        clientes.Adicionar(cliente);
        await unidade.SalvarAsync(ct);
        return ClienteResponse.De(cliente);
    }

    /// <summary>
    /// Atualiza os dados de um cliente existente, mantendo o documento único.
    /// </summary>
    /// <param name="id">Identificador do cliente a atualizar.</param>
    /// <param name="request">Novos dados do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O cliente atualizado no formato de resposta da API.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o cliente não existe.</exception>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">Lançada quando algum dado é inválido.</exception>
    /// <exception cref="ConflitoException">Lançada quando o documento já pertence a outro cliente.</exception>
    public async Task<ClienteResponse> AtualizarAsync(Guid id, ClienteRequest request, CancellationToken ct)
    {
        var cliente = await BuscarAsync(id, ct);
        cliente.Atualizar(request.Nome, request.Telefone, request.Documento);
        await GarantirDocumentoLivreAsync(cliente, ct);
        await unidade.SalvarAsync(ct);
        return ClienteResponse.De(cliente);
    }

    /// <summary>
    /// Exclui um cliente que não possui veículos nem ordens de serviço vinculados.
    /// </summary>
    /// <param name="id">Identificador do cliente a excluir.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando a exclusão é gravada.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o cliente não existe.</exception>
    /// <exception cref="ConflitoException">Lançada quando o cliente possui veículos ou ordens vinculados.</exception>
    public async Task ExcluirAsync(Guid id, CancellationToken ct)
    {
        var cliente = await BuscarAsync(id, ct);
        if (await clientes.PossuiVinculosAsync(id, ct))
            throw new ConflitoException("O cliente possui veículos ou ordens de serviço e não pode ser excluído.");

        clientes.Remover(cliente);
        await unidade.SalvarAsync(ct);
    }

    /// <summary>
    /// Carrega o cliente pelo identificador ou falha se ele não existir.
    /// </summary>
    /// <param name="id">Identificador do cliente.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O cliente encontrado.</returns>
    /// <exception cref="NaoEncontradoException">Lançada quando o cliente não existe.</exception>
    private async Task<Cliente> BuscarAsync(Guid id, CancellationToken ct) =>
        await clientes.ObterAsync(id, ct) ?? throw new NaoEncontradoException("Cliente não encontrado.");

    /// <summary>
    /// Confere que o documento do cliente não está em uso por outro cadastro.
    /// </summary>
    /// <param name="cliente">Cliente cujo documento será conferido.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando a conferência passa.</returns>
    /// <exception cref="ConflitoException">Lançada quando o documento já pertence a outro cliente.</exception>
    private async Task GarantirDocumentoLivreAsync(Cliente cliente, CancellationToken ct)
    {
        if (await clientes.DocumentoEmUsoAsync(cliente.Documento.Numero, cliente.Id, ct))
            throw new ConflitoException("Já existe um cliente com este documento.");
    }
}
