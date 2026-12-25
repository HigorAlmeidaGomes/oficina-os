using Oficina.Application.Dtos;
using Oficina.Application.Services;
using Oficina.Domain.Exceptions;

namespace Oficina.Integration.Tests;

/// <summary>Testes da validação de entrada do refresh token na camada de aplicação, sem banco de dados.</summary>
public class RefreshEntradaTests
{
    /// <summary>
    /// Refresh token acima do limite de 128 caracteres deve ser recusado com NaoAutorizadoException antes de
    /// qualquer consulta, pois o serviço é criado sem dependências.
    /// </summary>
    /// <param name="tamanho">Tamanho, em caracteres, do token enviado.</param>
    [Theory]
    [InlineData(129)]
    [InlineData(4000)]
    public async Task Token_longo_e_recusado_sem_consultar_o_banco(int tamanho)
    {
        // Sem dependências: qualquer acesso a repositório ou a tokens falharia com NullReferenceException.
        var servico = new AutenticacaoService(null!, null!, null!, null!, null!, TimeProvider.System);

        await Assert.ThrowsAsync<NaoAutorizadoException>(() =>
            servico.RenovarAsync(new RefreshRequest(new string('a', tamanho)), default));
    }
}
