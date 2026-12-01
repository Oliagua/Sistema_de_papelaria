using System.ComponentModel;

namespace PapelariaApp.Model;

/// <summary>Indicadores exibidos no dashboard.</summary>
public class Indicadores
{
    public decimal FaturamentoHoje { get; set; }
    public int VendasHoje { get; set; }
    public decimal FaturamentoMes { get; set; }
    public int VendasMes { get; set; }
    public decimal TicketMedioMes => VendasMes == 0 ? 0 : FaturamentoMes / VendasMes;
    public int TotalClientes { get; set; }
    public int TotalProdutos { get; set; }
    public int ProdutosEstoqueBaixo { get; set; }
    public int PedidosAbertos { get; set; }
}

/// <summary>Par rótulo/valor usado em gráficos e relatórios.</summary>
public class PontoGrafico
{
    [DisplayName("Descrição")] public string Rotulo { get; set; } = string.Empty;
    [DisplayName("Valor")] public decimal Valor { get; set; }

    public PontoGrafico() { }
    public PontoGrafico(string rotulo, decimal valor) { Rotulo = rotulo; Valor = valor; }
}

/// <summary>Linha do relatório de produtos mais vendidos.</summary>
public class ProdutoVendido
{
    [DisplayName("Produto")] public string Produto { get; set; } = string.Empty;
    [DisplayName("Categoria")] public string Categoria { get; set; } = string.Empty;
    [DisplayName("Qtd. vendida")] public int Quantidade { get; set; }
    [DisplayName("Faturamento")] public decimal Faturamento { get; set; }
}

/// <summary>Resumo numérico de um período de vendas.</summary>
public class ResumoVendas
{
    public int QuantidadeVendas { get; set; }
    public int ItensVendidos { get; set; }
    public decimal Bruto { get; set; }
    public decimal Descontos { get; set; }
    public decimal Liquido { get; set; }
    public int Canceladas { get; set; }
    public decimal TicketMedio => QuantidadeVendas == 0 ? 0 : Liquido / QuantidadeVendas;
}
