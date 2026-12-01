using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Registro de auditoria de operações (tabela auditoria).</summary>
public class RegistroAuditoria
{
    [DisplayName("Código")] public long Id { get; set; }
    [DisplayName("Data/hora")] public DateTime DataHora { get; set; }
    [DisplayName("Usuário")] public string Usuario { get; set; } = string.Empty;
    [DisplayName("Ação")] public string Acao { get; set; } = string.Empty;
    [DisplayName("Tabela")] public string Tabela { get; set; } = string.Empty;
    [DisplayName("Registro")] public string? IdRegistro { get; set; }
    [DisplayName("Detalhes")] public string? Detalhes { get; set; }
}
