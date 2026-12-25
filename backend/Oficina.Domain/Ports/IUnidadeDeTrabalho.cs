namespace Oficina.Domain.Ports;

/// <summary>Porta da unidade de trabalho, que agrupa alterações e controla transações.</summary>
public interface IUnidadeDeTrabalho
{
    /// <summary>Persiste no banco as alterações pendentes da unidade de trabalho.</summary>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>Tarefa concluída quando as alterações são gravadas.</returns>
    Task SalvarAsync(CancellationToken ct);

    /// <summary>Executa uma operação dentro de uma transação, confirmando-a ao final.</summary>
    /// <typeparam name="T">Tipo do resultado produzido pela operação.</typeparam>
    /// <param name="operacao">Operação a ser executada dentro da transação.</param>
    /// <param name="ct">Token de cancelamento da operação.</param>
    /// <returns>O resultado retornado por <paramref name="operacao"/>.</returns>
    Task<T> EmTransacaoAsync<T>(Func<Task<T>> operacao, CancellationToken ct);
}
