using MySqlConnector;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.DAO;

/// <summary>Registro e consulta da trilha de auditoria.</summary>
public class AuditoriaDAO : BaseDAO
{
    private const string SqlInserir =
        "INSERT INTO auditoria (id_usuario, acao, tabela, id_registro, detalhes) " +
        "VALUES (@usuario, @acao, @tabela, @registro, @detalhes)";

    /// <summary>
    /// Registra uma operação. Quando chamada dentro de uma transação, usa a
    /// mesma conexão (a auditoria é desfeita junto em caso de rollback).
    /// Fora de transação, falhas na auditoria não interrompem a operação principal.
    /// </summary>
    public static void Registrar(string acao, string tabela, object? idRegistro, string? detalhes,
                                 MySqlConnection? conexao = null, MySqlTransaction? transacao = null)
    {
        var parametros = new[]
        {
            P("@usuario", Sessao.IdUsuario),
            P("@acao", acao),
            P("@tabela", tabela),
            P("@registro", idRegistro?.ToString()),
            P("@detalhes", detalhes is { Length: > 500 } ? detalhes[..500] : detalhes)
        };

        if (conexao != null)
        {
            using var cmd = Comando(conexao, transacao, SqlInserir, parametros);
            cmd.ExecuteNonQuery();
            return;
        }

        try { Executar(SqlInserir, parametros); }
        catch { /* auditoria não deve impedir o uso do sistema */ }
    }

    public List<RegistroAuditoria> Listar(DateTime inicio, DateTime fim, string? filtro)
    {
        const string sql = @"
            SELECT a.id_auditoria, a.data_hora, COALESCE(u.nome, '-') AS usuario,
                   a.acao, a.tabela, a.id_registro, a.detalhes
            FROM auditoria a
            LEFT JOIN usuarios u ON u.id_usuario = a.id_usuario
            WHERE a.data_hora >= @inicio AND a.data_hora < @fim
              AND (@filtro IS NULL OR a.acao LIKE @filtro OR a.tabela LIKE @filtro
                   OR a.detalhes LIKE @filtro OR u.nome LIKE @filtro)
            ORDER BY a.data_hora DESC
            LIMIT 1000";

        return Consultar(sql, r => new RegistroAuditoria
        {
            Id = r.Longo("id_auditoria"),
            DataHora = r.Data("data_hora"),
            Usuario = r.Texto("usuario"),
            Acao = r.Texto("acao"),
            Tabela = r.Texto("tabela"),
            IdRegistro = r.TextoOuNulo("id_registro"),
            Detalhes = r.TextoOuNulo("detalhes")
        },
        P("@inicio", inicio.Date), P("@fim", fim.Date.AddDays(1)),
        P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"));
    }
}
