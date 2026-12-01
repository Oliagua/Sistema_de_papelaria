using System.Text.Json;
using MySqlConnector;

namespace PapelariaApp.Conexao;

/// <summary>
/// Classe responsável por fornecer conexões com o banco MySQL.
/// A string de conexão é lida do arquivo appsettings.json (copiado para a
/// pasta do executável), permitindo trocar servidor/usuário/senha sem
/// recompilar o sistema.
/// </summary>
public static class ConexaoBD
{
    private const string PadraoStringConexao =
        "Server=localhost;Port=3306;Database=papelaria;Uid=root;Pwd=;CharSet=utf8mb4;";

    private static string? _stringConexao;

    /// <summary>String de conexão carregada (com cache).</summary>
    public static string StringConexao => _stringConexao ??= CarregarStringConexao();

    /// <summary>Cria e abre uma nova conexão. Quem chama deve descartá-la (using).</summary>
    public static MySqlConnection Abrir()
    {
        var conexao = new MySqlConnection(StringConexao);
        conexao.Open();
        return conexao;
    }

    /// <summary>Testa a conexão com o banco, retornando a mensagem de erro se falhar.</summary>
    public static bool Testar(out string mensagemErro)
    {
        try
        {
            using var conexao = Abrir();
            mensagemErro = string.Empty;
            return true;
        }
        catch (Exception ex)
        {
            mensagemErro = ex.Message;
            return false;
        }
    }

    private static string CarregarStringConexao()
    {
        try
        {
            var caminho = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(caminho)) return PadraoStringConexao;

            using var doc = JsonDocument.Parse(File.ReadAllText(caminho));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                cs.TryGetProperty("Papelaria", out var valor) &&
                !string.IsNullOrWhiteSpace(valor.GetString()))
            {
                return valor.GetString()!;
            }
        }
        catch
        {
            // Arquivo inválido: usa a configuração padrão (XAMPP / root sem senha)
        }
        return PadraoStringConexao;
    }
}
