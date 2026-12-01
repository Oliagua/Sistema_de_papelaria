using MySqlConnector;
using PapelariaApp.Conexao;

namespace PapelariaApp.DAO;

/// <summary>
/// Exceção de acesso a dados com mensagem amigável para o usuário.
/// </summary>
public class DaoException : Exception
{
    public int CodigoMySql { get; }
    public DaoException(string mensagem, int codigo = 0, Exception? interna = null)
        : base(mensagem, interna) => CodigoMySql = codigo;
}

/// <summary>
/// Classe base dos DAOs: centraliza abertura de conexão, criação de comandos
/// parametrizados (proteção contra SQL Injection), transações e a tradução
/// dos erros do MySQL para mensagens compreensíveis.
/// </summary>
public abstract class BaseDAO
{
    /// <summary>Cria um parâmetro, convertendo null em DBNull.</summary>
    protected static MySqlParameter P(string nome, object? valor) => new(nome, valor ?? DBNull.Value);

    /// <summary>Cria um comando parametrizado associado à conexão/transação.</summary>
    protected static MySqlCommand Comando(MySqlConnection conexao, MySqlTransaction? transacao,
                                          string sql, params MySqlParameter[] parametros)
    {
        var cmd = new MySqlCommand(sql, conexao, transacao);
        cmd.Parameters.AddRange(parametros);
        return cmd;
    }

    /// <summary>Executa um SELECT e converte cada linha com a função de mapeamento.</summary>
    protected static List<T> Consultar<T>(string sql, Func<MySqlDataReader, T> mapear,
                                          params MySqlParameter[] parametros)
    {
        try
        {
            using var conexao = ConexaoBD.Abrir();
            using var cmd = Comando(conexao, null, sql, parametros);
            using var leitor = cmd.ExecuteReader();
            var lista = new List<T>();
            while (leitor.Read()) lista.Add(mapear(leitor));
            return lista;
        }
        catch (MySqlException ex) { throw Traduzir(ex); }
    }

    /// <summary>Executa INSERT/UPDATE/DELETE e retorna as linhas afetadas.</summary>
    protected static int Executar(string sql, params MySqlParameter[] parametros)
    {
        try
        {
            using var conexao = ConexaoBD.Abrir();
            using var cmd = Comando(conexao, null, sql, parametros);
            return cmd.ExecuteNonQuery();
        }
        catch (MySqlException ex) { throw Traduzir(ex); }
    }

    /// <summary>Executa uma consulta que retorna um único valor.</summary>
    protected static object? Escalar(string sql, params MySqlParameter[] parametros)
    {
        try
        {
            using var conexao = ConexaoBD.Abrir();
            using var cmd = Comando(conexao, null, sql, parametros);
            var valor = cmd.ExecuteScalar();
            return valor is DBNull ? null : valor;
        }
        catch (MySqlException ex) { throw Traduzir(ex); }
    }

    /// <summary>
    /// Executa um bloco dentro de uma transação. Se qualquer comando falhar,
    /// todas as alterações são desfeitas (ROLLBACK).
    /// </summary>
    protected static T EmTransacao<T>(Func<MySqlConnection, MySqlTransaction, T> operacao)
    {
        MySqlConnection? conexao = null;
        MySqlTransaction? transacao = null;
        try
        {
            conexao = ConexaoBD.Abrir();
            transacao = conexao.BeginTransaction();
            var resultado = operacao(conexao, transacao);
            transacao.Commit();
            return resultado;
        }
        catch (MySqlException ex)
        {
            TentarRollback(transacao);
            throw Traduzir(ex);
        }
        catch
        {
            TentarRollback(transacao);
            throw;
        }
        finally
        {
            transacao?.Dispose();
            conexao?.Dispose();
        }
    }

    protected static void EmTransacao(Action<MySqlConnection, MySqlTransaction> operacao)
        => EmTransacao<bool>((c, t) => { operacao(c, t); return true; });

    private static void TentarRollback(MySqlTransaction? transacao)
    {
        try { transacao?.Rollback(); } catch { /* conexão pode ter caído */ }
    }

    /// <summary>
    /// Tenta excluir fisicamente o registro. Se ele estiver referenciado por
    /// outras tabelas (ex.: cliente com vendas), apenas o inativa para preservar
    /// o histórico. Retorna true se excluiu, false se inativou.
    /// </summary>
    protected static bool ExcluirOuInativar(string tabela, string colunaId, int id)
    {
        // tabela/colunaId são constantes definidas no código (nunca vindas do usuário)
        try
        {
            Executar($"DELETE FROM {tabela} WHERE {colunaId} = @id", P("@id", id));
            return true;
        }
        catch (DaoException ex) when (ex.CodigoMySql == 1451)
        {
            Executar($"UPDATE {tabela} SET ativo = 0 WHERE {colunaId} = @id", P("@id", id));
            return false;
        }
    }

    /// <summary>Converte erros do MySQL em mensagens amigáveis.</summary>
    protected static DaoException Traduzir(MySqlException ex)
    {
        string msg = ex.Number switch
        {
            1062 => "Já existe um registro com esse valor (campo que deve ser único).",
            1451 => "Este registro está sendo usado por outras informações e não pode ser excluído.",
            1452 => "Referência inválida: o registro relacionado não existe.",
            1048 => "Um campo obrigatório não foi informado.",
            3819 or 4025 => "Um valor informado viola uma regra do banco de dados (restrição CHECK).",
            1406 => "Um dos textos informados excede o tamanho permitido.",
            1045 => "Acesso negado ao banco de dados: verifique usuário e senha no appsettings.json.",
            1049 => "O banco 'papelaria' não existe. Execute o script database/papelaria.sql.",
            1042 or 2002 or 2003 => "Não foi possível conectar ao servidor MySQL. Verifique se ele está em execução.",
            _ => "Erro no banco de dados: " + ex.Message
        };
        return new DaoException(msg, ex.Number, ex);
    }
}
