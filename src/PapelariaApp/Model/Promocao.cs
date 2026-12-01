using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Promoção (tabela promocoes). Os produtos ficam em promocao_produto (N:N).</summary>
public class Promocao
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Nome")] public string Nome { get; set; } = string.Empty;
    [DisplayName("Descrição")] public string? Descricao { get; set; }
    [DisplayName("Desconto (%)")] public decimal PercentualDesconto { get; set; }
    [DisplayName("Início")] public DateTime DataInicio { get; set; } = DateTime.Today;
    [DisplayName("Fim")] public DateTime DataFim { get; set; } = DateTime.Today.AddDays(7);
    [DisplayName("Ativa")] public bool Ativo { get; set; } = true;
    [DisplayName("Produtos")] public int QuantidadeProdutos { get; set; }

    [DisplayName("Situação")]
    public string Situacao =>
        !Ativo ? "Inativa" :
        DateTime.Today < DataInicio.Date ? "Agendada" :
        DateTime.Today > DataFim.Date ? "Encerrada" : "Vigente";

    [Browsable(false)] public List<int> IdsProdutos { get; set; } = new();
}
