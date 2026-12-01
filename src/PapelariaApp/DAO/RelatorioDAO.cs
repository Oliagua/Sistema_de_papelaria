using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>
/// Consultas agregadas para o dashboard e o relatório de vendas.
/// Consideram apenas vendas CONCLUÍDAS.
/// </summary>
public class RelatorioDAO : BaseDAO
{
    public Indicadores ObterIndicadores()
    {
        const string sql = @"
            SELECT
              (SELECT COALESCE(SUM(total),0) FROM vendas WHERE status='CONCLUIDA' AND DATE(data_venda)=CURDATE()) AS fat_hoje,
              (SELECT COUNT(*)               FROM vendas WHERE status='CONCLUIDA' AND DATE(data_venda)=CURDATE()) AS vendas_hoje,
              (SELECT COALESCE(SUM(total),0) FROM vendas WHERE status='CONCLUIDA' AND data_venda >= DATE_SUB(CURDATE(), INTERVAL 29 DAY)) AS fat_mes,
              (SELECT COUNT(*)               FROM vendas WHERE status='CONCLUIDA' AND data_venda >= DATE_SUB(CURDATE(), INTERVAL 29 DAY)) AS vendas_mes,
              (SELECT COUNT(*) FROM clientes WHERE ativo=1) AS clientes,
              (SELECT COUNT(*) FROM produtos WHERE ativo=1) AS produtos,
              (SELECT COUNT(*) FROM vw_estoque_baixo)       AS estoque_baixo,
              (SELECT COUNT(*) FROM pedidos_compra WHERE status='ABERTO') AS pedidos_abertos";
        return Consultar(sql, r => new Indicadores
        {
            FaturamentoHoje = r.Decimal("fat_hoje"),
            VendasHoje = r.Inteiro("vendas_hoje"),
            FaturamentoMes = r.Decimal("fat_mes"),
            VendasMes = r.Inteiro("vendas_mes"),
            TotalClientes = r.Inteiro("clientes"),
            TotalProdutos = r.Inteiro("produtos"),
            ProdutosEstoqueBaixo = r.Inteiro("estoque_baixo"),
            PedidosAbertos = r.Inteiro("pedidos_abertos")
        }).First();
    }

    /// <summary>Faturamento por dia no período (dias sem venda aparecem com zero).</summary>
    public List<PontoGrafico> VendasPorDia(DateTime inicio, DateTime fim)
    {
        var dados = Consultar(@"
            SELECT DATE(data_venda) AS dia, SUM(total) AS total
            FROM vendas
            WHERE status='CONCLUIDA' AND data_venda >= @ini AND data_venda < @fim
            GROUP BY DATE(data_venda)",
            r => (Dia: r.Data("dia").Date, Total: r.Decimal("total")),
            P("@ini", inicio.Date), P("@fim", fim.Date.AddDays(1)))
            .ToDictionary(x => x.Dia, x => x.Total);

        var lista = new List<PontoGrafico>();
        for (var dia = inicio.Date; dia <= fim.Date; dia = dia.AddDays(1))
            lista.Add(new PontoGrafico(dia.ToString("dd/MM"), dados.GetValueOrDefault(dia)));
        return lista;
    }

    public List<ProdutoVendido> ProdutosMaisVendidos(DateTime inicio, DateTime fim, int limite = 10)
    {
        return Consultar(@"
            SELECT p.nome AS produto, c.nome AS categoria, SUM(i.quantidade) AS qtd, SUM(i.subtotal) AS faturamento
            FROM itens_venda i
            JOIN vendas v     ON v.id_venda     = i.id_venda
            JOIN produtos p   ON p.id_produto   = i.id_produto
            JOIN categorias c ON c.id_categoria = p.id_categoria
            WHERE v.status='CONCLUIDA' AND v.data_venda >= @ini AND v.data_venda < @fim
            GROUP BY p.id_produto, p.nome, c.nome
            ORDER BY qtd DESC, faturamento DESC
            LIMIT @limite",
            r => new ProdutoVendido
            {
                Produto = r.Texto("produto"),
                Categoria = r.Texto("categoria"),
                Quantidade = r.Inteiro("qtd"),
                Faturamento = r.Decimal("faturamento")
            },
            P("@ini", inicio.Date), P("@fim", fim.Date.AddDays(1)), P("@limite", limite));
    }

    public List<PontoGrafico> VendasPorCategoria(DateTime inicio, DateTime fim)
        => Consultar(@"
            SELECT c.nome AS rotulo, SUM(i.subtotal) AS valor
            FROM itens_venda i
            JOIN vendas v     ON v.id_venda     = i.id_venda
            JOIN produtos p   ON p.id_produto   = i.id_produto
            JOIN categorias c ON c.id_categoria = p.id_categoria
            WHERE v.status='CONCLUIDA' AND v.data_venda >= @ini AND v.data_venda < @fim
            GROUP BY c.id_categoria, c.nome
            ORDER BY valor DESC",
            r => new PontoGrafico(r.Texto("rotulo"), r.Decimal("valor")),
            P("@ini", inicio.Date), P("@fim", fim.Date.AddDays(1)));

    public List<PontoGrafico> VendasPorFormaPagamento(DateTime inicio, DateTime fim)
        => Consultar(@"
            SELECT f.descricao AS rotulo, SUM(v.total) AS valor
            FROM vendas v
            JOIN formas_pagamento f ON f.id_forma_pagamento = v.id_forma_pagamento
            WHERE v.status='CONCLUIDA' AND v.data_venda >= @ini AND v.data_venda < @fim
            GROUP BY f.id_forma_pagamento, f.descricao
            ORDER BY valor DESC",
            r => new PontoGrafico(r.Texto("rotulo"), r.Decimal("valor")),
            P("@ini", inicio.Date), P("@fim", fim.Date.AddDays(1)));

    public ResumoVendas Resumo(DateTime inicio, DateTime fim)
        => Consultar(@"
            SELECT
              SUM(status='CONCLUIDA') AS qtd,
              SUM(status='CANCELADA') AS canceladas,
              COALESCE(SUM(CASE WHEN status='CONCLUIDA' THEN subtotal END),0) AS bruto,
              COALESCE(SUM(CASE WHEN status='CONCLUIDA' THEN desconto END),0) AS descontos,
              COALESCE(SUM(CASE WHEN status='CONCLUIDA' THEN total END),0)    AS liquido,
              COALESCE((SELECT SUM(i.quantidade) FROM itens_venda i JOIN vendas v2 ON v2.id_venda=i.id_venda
                        WHERE v2.status='CONCLUIDA' AND v2.data_venda >= @ini AND v2.data_venda < @fim),0) AS itens
            FROM vendas
            WHERE data_venda >= @ini AND data_venda < @fim",
            r => new ResumoVendas
            {
                QuantidadeVendas = r.Inteiro("qtd"),
                Canceladas = r.Inteiro("canceladas"),
                Bruto = r.Decimal("bruto"),
                Descontos = r.Decimal("descontos"),
                Liquido = r.Decimal("liquido"),
                ItensVendidos = r.Inteiro("itens")
            },
            P("@ini", inicio.Date), P("@fim", fim.Date.AddDays(1))).First();
}
