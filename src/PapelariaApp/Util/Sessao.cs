using PapelariaApp.Model;

namespace PapelariaApp.Util;

/// <summary>
/// Mantém os dados do usuário autenticado e suas permissões durante a execução.
/// </summary>
public static class Sessao
{
    public static Usuario? UsuarioAtual { get; private set; }

    private static HashSet<string> _permissoes = new(StringComparer.OrdinalIgnoreCase);

    public static int? IdUsuario => UsuarioAtual?.Id;

    public static void Iniciar(Usuario usuario, IEnumerable<string> permissoes)
    {
        UsuarioAtual = usuario;
        _permissoes = new HashSet<string>(permissoes, StringComparer.OrdinalIgnoreCase);
    }

    public static void Encerrar()
    {
        UsuarioAtual = null;
        _permissoes.Clear();
    }

    /// <summary>Verifica se o usuário logado possui a permissão informada.</summary>
    public static bool Pode(string codigoPermissao) => _permissoes.Contains(codigoPermissao);
}

/// <summary>Códigos de permissão (iguais à tabela permissoes).</summary>
public static class Permissao
{
    public const string Clientes = "CLIENTES";
    public const string Produtos = "PRODUTOS";
    public const string Categorias = "CATEGORIAS";
    public const string Fornecedores = "FORNECEDORES";
    public const string Usuarios = "USUARIOS";
    public const string Estoque = "ESTOQUE";
    public const string Vendas = "VENDAS";
    public const string Historico = "HISTORICO";
    public const string Relatorios = "RELATORIOS";
    public const string Promocoes = "PROMOCOES";
    public const string Compras = "COMPRAS";
    public const string Auditoria = "AUDITORIA";
}
