using MySqlConnector;

namespace PapelariaApp.DAO;

/// <summary>
/// Métodos auxiliares para ler colunas do MySqlDataReader tratando valores NULL.
/// </summary>
internal static class LeitorExtensions
{
    private static bool Nulo(MySqlDataReader r, string coluna) => r.IsDBNull(r.GetOrdinal(coluna));

    public static string Texto(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? string.Empty : Convert.ToString(r[coluna])!;

    public static string? TextoOuNulo(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? null : Convert.ToString(r[coluna]);

    public static int Inteiro(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? 0 : Convert.ToInt32(r[coluna]);

    public static int? InteiroOuNulo(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? null : Convert.ToInt32(r[coluna]);

    public static long Longo(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? 0 : Convert.ToInt64(r[coluna]);

    public static decimal Decimal(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? 0m : Convert.ToDecimal(r[coluna]);

    public static bool Logico(this MySqlDataReader r, string coluna)
        => !Nulo(r, coluna) && Convert.ToBoolean(r[coluna]);

    public static DateTime Data(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? DateTime.MinValue : Convert.ToDateTime(r[coluna]);

    public static DateTime? DataOuNula(this MySqlDataReader r, string coluna)
        => Nulo(r, coluna) ? null : Convert.ToDateTime(r[coluna]);
}
