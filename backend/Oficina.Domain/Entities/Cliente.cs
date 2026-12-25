using Oficina.Domain.Exceptions;
using Oficina.Domain.Helpers;
using Oficina.Domain.ValueObjects;

namespace Oficina.Domain.Entities;

/// <summary>
/// Cliente da oficina: nome, telefone normalizado (somente dígitos) e documento validado.
/// </summary>
public class Cliente
{
    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private Cliente() { }

    /// <summary>
    /// Cria um cliente já validado, definindo também a data de criação.
    /// </summary>
    /// <param name="nome">Nome do cliente. Obrigatório, até 150 caracteres.</param>
    /// <param name="telefone">Telefone com 8 a 15 dígitos após remover os caracteres não numéricos.</param>
    /// <param name="documento">CPF ou CNPJ válido, com ou sem máscara.</param>
    /// <param name="agora">Instante de criação do cadastro.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando nome, telefone ou documento são inválidos.
    /// </exception>
    public Cliente(string? nome, string? telefone, string? documento, DateTimeOffset agora)
    {
        Atualizar(nome, telefone, documento);
        CriadoEm = agora;
    }

    /// <summary>Identificador único do cliente (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Nome do cliente.</summary>
    public string Nome { get; private set; } = null!;

    /// <summary>Telefone normalizado, somente dígitos.</summary>
    public string Telefone { get; private set; } = null!;

    /// <summary>Documento (CPF ou CNPJ) já validado pelo value object <see cref="Documento"/>.</summary>
    public Documento Documento { get; private set; } = null!;

    /// <summary>Instante em que o cadastro foi criado.</summary>
    public DateTimeOffset CriadoEm { get; private set; }

    /// <summary>
    /// Atualiza os dados do cliente. Todos os campos são validados antes de qualquer alteração,
    /// de modo que uma falha não deixa o objeto parcialmente atualizado.
    /// </summary>
    /// <param name="nome">Novo nome. Obrigatório, até 150 caracteres.</param>
    /// <param name="telefone">Novo telefone, com 8 a 15 dígitos após normalização.</param>
    /// <param name="documento">Novo CPF ou CNPJ, com ou sem máscara.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando algum dos campos é inválido.
    /// </exception>
    public void Atualizar(string? nome, string? telefone, string? documento)
    {
        var novoNome = ValidacaoHelper.Texto(nome, "nome", 150);
        var novoTelefone = NormalizarTelefone(telefone);
        var novoDocumento = Documento.Criar(documento);

        Nome = novoNome;
        Telefone = novoTelefone;
        Documento = novoDocumento;
    }

    /// <summary>
    /// Remove os caracteres não numéricos do telefone e valida a quantidade de dígitos.
    /// </summary>
    /// <param name="telefone">Telefone informado pelo usuário. Obrigatório.</param>
    /// <returns>Somente os dígitos do telefone, com 8 a 15 caracteres.</returns>
    /// <exception cref="ValidacaoException">Lançada quando há menos de 8 ou mais de 15 dígitos.</exception>
    private static string NormalizarTelefone(string? telefone)
    {
        var digitos = ValidacaoHelper.Texto(telefone, "telefone", 25).SomenteDigitos();
        return digitos.Length is >= 8 and <= 15
            ? digitos
            : throw new ValidacaoException("telefone", "Telefone deve ter de 8 a 15 dígitos.");
    }
}
