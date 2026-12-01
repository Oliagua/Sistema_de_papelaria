using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Usuário do sistema (tabela usuarios).</summary>
public class Usuario
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Nome")] public string Nome { get; set; } = string.Empty;
    [DisplayName("Login")] public string Login { get; set; } = string.Empty;
    [DisplayName("E-mail")] public string? Email { get; set; }
    [Browsable(false)] public int IdPerfil { get; set; }
    [DisplayName("Perfil")] public string Perfil { get; set; } = string.Empty;
    [DisplayName("Ativo")] public bool Ativo { get; set; } = true;
    [DisplayName("Último acesso")] public DateTime? UltimoAcesso { get; set; }
    [Browsable(false)] public string SenhaHash { get; set; } = string.Empty;
    [Browsable(false)] public string SenhaSalt { get; set; } = string.Empty;
}
