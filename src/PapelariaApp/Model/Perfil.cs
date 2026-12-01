namespace PapelariaApp.Model;

/// <summary>Perfil de acesso (tabela perfis).</summary>
public class Perfil
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public override string ToString() => Nome;
}

/// <summary>Permissão de acesso a um módulo (tabela permissoes).</summary>
public class PermissaoAcesso
{
    public int Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Descricao { get; set; } = string.Empty;
    public override string ToString() => $"{Descricao} ({Codigo})";
}
