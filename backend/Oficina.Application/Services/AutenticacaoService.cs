using Oficina.Application.Dtos;
using Oficina.Domain.Entities;
using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;
using Oficina.Domain.Ports;

namespace Oficina.Application.Services;

/// <summary>
/// Caso de uso de autenticação: login com senha e renovação de sessão por refresh token com rotação e detecção
/// de reuso (quando um token revogado é reapresentado, toda a família de tokens é revogada).
/// </summary>
/// <param name="usuarios">Repositório de usuários, usado para localizar o login e carregar o usuário.</param>
/// <param name="refreshTokens">Repositório dos refresh tokens (hash, família, revogação).</param>
/// <param name="unidade">Unidade de trabalho que grava as alterações e controla a transação da renovação.</param>
/// <param name="hashSenha">Porta de hash de senha usada na verificação das credenciais.</param>
/// <param name="tokens">Porta que emite tokens de acesso e refresh e calcula o hash do refresh token.</param>
/// <param name="relogio">Fonte de tempo, usada para carimbar emissão, revogação e expiração.</param>
public sealed class AutenticacaoService(IUsuarioRepository usuarios, IRefreshTokenRepository refreshTokens,
    IUnidadeDeTrabalho unidade, IHashSenha hashSenha, IServicoDeTokens tokens, TimeProvider relogio)
{
    /// <summary>Mensagem genérica para falha de login, para não revelar se o login existe.</summary>
    private const string CredenciaisInvalidas = "Login ou senha inválidos.";

    /// <summary>Mensagem genérica para refresh token ausente, inválido, expirado ou revogado.</summary>
    private const string SessaoInvalida = "Sessão inválida. Entre novamente.";

    /// <summary>Tamanho máximo aceito para o valor do refresh token recebido.</summary>
    private const int TamanhoMaximoRefreshToken = 128;

    /// <summary>
    /// Autentica o usuário pelo login e pela senha e emite um novo par de tokens (início de uma sessão).
    /// </summary>
    /// <param name="request">Credenciais informadas. Login e senha são obrigatórios; a senha tem até 200
    /// caracteres.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tokens de acesso e refresh emitidos e os dados públicos do usuário.</returns>
    /// <exception cref="NaoAutorizadoException">
    /// Lançada quando faltam dados, o login não existe, ou a senha não confere (sempre com a mesma mensagem).
    /// </exception>
    public async Task<AutenticacaoResponse> EntrarAsync(LoginRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || request.Login.ContemCaractereNulo()
            || string.IsNullOrEmpty(request.Senha) || request.Senha.Length > 200)
            throw new NaoAutorizadoException(CredenciaisInvalidas);

        var usuario = await usuarios.ObterPorLoginAsync(Usuario.NormalizarLogin(request.Login), ct);
        if (usuario is null)
        {
            // Custo equivalente ao de uma verificação, para não revelar quais logins existem.
            hashSenha.Gerar(request.Senha);
            throw new NaoAutorizadoException(CredenciaisInvalidas);
        }

        if (!hashSenha.Verificar(usuario.SenhaHash, request.Senha))
            throw new NaoAutorizadoException(CredenciaisInvalidas);

        var resposta = Emitir(usuario, Guid.NewGuid());
        await unidade.SalvarAsync(ct);
        return resposta;
    }

    /// <summary>
    /// Renova a sessão trocando um refresh token válido por um novo par de tokens (rotação). Se o token já
    /// estiver revogado, a família inteira é revogada, pois indica reuso.
    /// </summary>
    /// <param name="request">Refresh token em texto puro. Obrigatório, até 128 caracteres.</param>
    /// <param name="ct">Token de cancelamento da operação. Não interrompe a revogação de família em andamento.</param>
    /// <returns>Novo par de tokens e os dados do usuário.</returns>
    /// <exception cref="NaoAutorizadoException">
    /// Lançada quando o token é ausente, desconhecido, expirado, revogado (com revogação da família) ou se o
    /// usuário não existe. A exceção é lançada depois do commit, para não desfazer a revogação.
    /// </exception>
    public async Task<AutenticacaoResponse> RenovarAsync(RefreshRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken) || request.RefreshToken.Length > TamanhoMaximoRefreshToken)
            throw new NaoAutorizadoException(SessaoInvalida);

        var hash = tokens.CalcularHash(request.RefreshToken);

        // Até saber se houve reuso, nada depende do cancelamento da requisição: quem reapresenta um token
        // não pode impedir a revogação da família fechando a conexão.
        var semCancelamento = CancellationToken.None;
        var conhecido = await refreshTokens.ObterPorHashAsync(hash, semCancelamento)
                        ?? throw new NaoAutorizadoException(SessaoInvalida);

        var resposta = await unidade.EmTransacaoAsync(async () =>
        {
            await refreshTokens.BloquearFamiliaAsync(conhecido.FamiliaId, semCancelamento);

            // O estado é reavaliado depois do bloqueio, pois outra requisição pode tê-lo alterado.
            var atual = await refreshTokens.ObterPorHashAsync(hash, semCancelamento);
            if (atual is null)
                return null;

            var agora = relogio.GetUtcNow();
            if (atual.Revogado)
                return await RevogarFamiliaAsync(atual.FamiliaId, agora);
            if (atual.Expirado(agora))
                return null;

            var usuario = await usuarios.ObterAsync(atual.UsuarioId, ct);
            if (usuario is null)
                return null;
            if (!await refreshTokens.TentarRevogarAsync(atual.Id, agora, ct))
                return await RevogarFamiliaAsync(atual.FamiliaId, agora);

            var nova = Emitir(usuario, atual.FamiliaId);
            await unidade.SalvarAsync(ct);
            return nova;
        }, semCancelamento);

        // A exceção é lançada depois do commit, para não desfazer a revogação.
        return resposta ?? throw new NaoAutorizadoException(SessaoInvalida);
    }

    /// <summary>
    /// Revoga todos os tokens de uma família (sessão) e devolve <c>null</c>, sinalizando sessão inválida.
    /// </summary>
    /// <param name="familiaId">Id da família de tokens a revogar.</param>
    /// <param name="agora">Instante da revogação.</param>
    /// <returns>Sempre <c>null</c>, indicando que a renovação não gerou sessão.</returns>
    private async Task<AutenticacaoResponse?> RevogarFamiliaAsync(Guid familiaId, DateTimeOffset agora)
    {
        await refreshTokens.RevogarFamiliaAsync(familiaId, agora, CancellationToken.None);
        return null;
    }

    /// <summary>
    /// Emite um par de tokens para o usuário e registra o refresh token (somente o hash) para a família informada.
    /// </summary>
    /// <param name="usuario">Usuário autenticado, dono dos tokens emitidos.</param>
    /// <param name="familiaId">Família à qual o novo refresh token pertence (nova sessão ou rotação).</param>
    /// <returns>Resposta com os tokens emitidos e os dados públicos do usuário.</returns>
    private AutenticacaoResponse Emitir(Usuario usuario, Guid familiaId)
    {
        var acesso = tokens.GerarAcesso(usuario);
        var refresh = tokens.GerarRefresh();
        refreshTokens.Adicionar(new RefreshToken(usuario.Id, familiaId, refresh.Hash, relogio.GetUtcNow(), refresh.ExpiraEm));

        return new AutenticacaoResponse(acesso.Valor, acesso.ExpiraEm, refresh.Valor, refresh.ExpiraEm,
            new UsuarioResponse(usuario.Id, usuario.Nome, usuario.Login, usuario.Perfil));
    }
}
