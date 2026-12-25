namespace Oficina.Integration.Tests;

/// <summary>
/// Coleção xUnit chamada "api", que compartilha uma única ApiFixture entre as classes de teste de integração.
/// </summary>
[CollectionDefinition(Nome)]
public sealed class ColecaoApi : ICollectionFixture<ApiFixture>
{
    /// <summary>Nome da coleção, usado no atributo Collection das classes de teste.</summary>
    public const string Nome = "api";
}
