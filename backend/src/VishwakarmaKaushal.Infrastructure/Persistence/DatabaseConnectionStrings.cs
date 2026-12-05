namespace VishwakarmaKaushal.Infrastructure.Persistence;

/// <summary>
/// Connection strings. <see cref="Migrations"/> comes from ConnectionStrings:Migrations when set
/// (e.g. a separate schema-owner account in production) and otherwise equals <see cref="Database"/>.
/// </summary>
public sealed record DatabaseConnectionStrings(string Database, string Migrations);
