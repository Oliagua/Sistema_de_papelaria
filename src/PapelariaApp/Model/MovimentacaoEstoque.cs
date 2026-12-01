using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Tipos de movimentação de estoque.</summary>
public enum TipoMovimentacao { ENTRADA, SAIDA }

/// <summary>Movimentação de estoque (tabela movimentacoes_estoque).</summary>
public class MovimentacaoEstoque
{
    [DisplayName("Código")] public int Id { get; set; }
    [DisplayName("Data")] public DateTime Data { get; set; }
    [Browsable(false)] public int IdProduto { get; set; }
    [DisplayName("Produto")] public string Produto { get; set; } = string.Empty;
    [DisplayName("Tipo")] public string Tipo { get; set; } = "ENTRADA";
    [DisplayName("Qtd.")] public int Quantidade { get; set; }
    [DisplayName("Motivo")] public string Motivo { get; set; } = string.Empty;
    [DisplayName("Usuário")] public string Usuario { get; set; } = string.Empty;
}
