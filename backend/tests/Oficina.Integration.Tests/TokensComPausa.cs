using Oficina.Domain.Entities;
using Oficina.Domain.Ports;

namespace Oficina.Integration.Tests;

/// <summary>Para na geração do token de acesso, no meio da transação de rotação.</summary>
/// <param name="interno">Serviço real de tokens, que faz o trabalho de fato. Não nulo.</param>
/// <param name="pausa">Ponto de parada controlado pelo teste. Não nulo.</param>
internal sealed class TokensComPausa(IServicoDeTokens interno, Pausa pausa) : IServicoDeTokens
{
    /// <summary>
    /// Sinaliza que chegou ao ponto de parada, aguarda a liberação (no máximo 30 s) e então gera o token real.
    /// </summary>
    /// <param name="usuario">Usuário para o qual o token é gerado.</param>
    /// <returns>Token de acesso gerado pelo serviço interno.</returns>
    public TokenDeAcesso GerarAcesso(Usuario usuario)
    {
        pausa.Alcancada.Set();
        pausa.Liberar.Wait(TimeSpan.FromSeconds(30));
        return interno.GerarAcesso(usuario);
    }

    /// <summary>Delega ao serviço interno, sem pausa.</summary>
    /// <returns>Novo refresh token gerado pelo serviço interno.</returns>
    public NovoRefreshToken GerarRefresh() => interno.GerarRefresh();
    /// <summary>Delega ao serviço interno, sem pausa.</summary>
    /// <param name="refreshToken">Valor em claro do refresh token.</param>
    /// <returns>Hash calculado pelo serviço interno.</returns>
    public string CalcularHash(string refreshToken) => interno.CalcularHash(refreshToken);
}
