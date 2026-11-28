using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Testes.Comum;

/// <summary>
/// Sobe um SQL Server real em container (Testcontainers) uma vez por projeto de teste.
/// Testes com banco real pegam o que InMemory/SQLite não pegam: SEQUENCE, índices filtrados,
/// check constraints e UPDATE atômico.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly MsSqlContainer _container = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    /// <summary>Cada teste usa um banco novo, para não depender da ordem de execução.</summary>
    public string NovoBanco(string prefixo)
        => new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = $"{prefixo}_{Guid.NewGuid():N}"
        }.ConnectionString;

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(Nome)]
public class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Nome = "sql-server";
}
