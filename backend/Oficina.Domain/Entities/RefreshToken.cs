using Oficina.Domain.Helpers;

namespace Oficina.Domain.Entities;

/// <summary>Refresh token persistido somente como hash. Tokens de uma mesma sessão compartilham a família.</summary>
public class RefreshToken
{
    /// <summary>Construtor sem parâmetros usado pelo EF Core para materializar a entidade.</summary>
    private RefreshToken() { }

    /// <summary>
    /// Cria um refresh token já em forma de hash, com a validade informada.
    /// </summary>
    /// <param name="usuarioId">Id do usuário dono da sessão. Não pode ser vazio.</param>
    /// <param name="familiaId">Id da família de tokens que compartilha a mesma sessão. Não pode ser vazio.</param>
    /// <param name="tokenHash">Hash do token (nunca o token em texto puro). Obrigatório, até 128 caracteres.</param>
    /// <param name="criadoEm">Instante de emissão do token.</param>
    /// <param name="expiraEm">Instante a partir do qual o token deixa de ser válido.</param>
    /// <exception cref="Oficina.Domain.Exceptions.ValidacaoException">
    /// Lançada quando os identificadores estão vazios ou o hash é inválido.
    /// </exception>
    public RefreshToken(Guid usuarioId, Guid familiaId, string tokenHash, DateTimeOffset criadoEm,
        DateTimeOffset expiraEm)
    {
        UsuarioId = ValidacaoHelper.Identificador(usuarioId, "usuarioId");
        FamiliaId = ValidacaoHelper.Identificador(familiaId, "familiaId");
        TokenHash = ValidacaoHelper.Texto(tokenHash, "tokenHash", 128);
        CriadoEm = criadoEm;
        ExpiraEm = expiraEm;
    }

    /// <summary>Identificador único do registro (gerado na criação).</summary>
    public Guid Id { get; private set; } = Guid.NewGuid();

    /// <summary>Id do usuário dono do token.</summary>
    public Guid UsuarioId { get; private set; }

    /// <summary>Id da família de tokens; usado para revogar a sessão inteira.</summary>
    public Guid FamiliaId { get; private set; }

    /// <summary>Hash do token. O valor em texto puro nunca é armazenado.</summary>
    public string TokenHash { get; private set; } = null!;

    /// <summary>Instante de emissão do token.</summary>
    public DateTimeOffset CriadoEm { get; private set; }

    /// <summary>Instante de expiração do token.</summary>
    public DateTimeOffset ExpiraEm { get; private set; }

    /// <summary>Instante da revogação; nulo enquanto o token não foi revogado.</summary>
    public DateTimeOffset? RevogadoEm { get; private set; }

    /// <summary>Indica se o token foi revogado (<see cref="RevogadoEm"/> preenchido).</summary>
    public bool Revogado => RevogadoEm is not null;

    /// <summary>
    /// Verifica se o token já expirou no instante informado.
    /// </summary>
    /// <param name="agora">Instante de referência para a comparação.</param>
    /// <returns>Verdadeiro quando <paramref name="agora"/> é igual ou posterior a <see cref="ExpiraEm"/>.</returns>
    public bool Expirado(DateTimeOffset agora) => agora >= ExpiraEm;
}
