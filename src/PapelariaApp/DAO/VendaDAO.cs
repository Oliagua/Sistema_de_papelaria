using MySqlConnector;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.DAO;

/// <summary>
/// Registro, consulta e cancelamento de vendas.
/// O registro da venda é uma operação crítica executada em uma única transação:
/// grava a venda, os itens, baixa o estoque e registra as movimentações.
/// Se qualquer passo falhar (ex.: estoque insuficiente), nada é gravado.
/// </summary>
public class VendaDAO : BaseDAO
{
    public List<FormaPagamento> ListarFormasPagamento()
        => Consultar("SELECT * FROM formas_pagamento ORDER BY id_forma_pagamento", r => new FormaPagamento
        {
            Id = r.Inteiro("id_forma_pagamento"),
            Descricao = r.Texto("descricao")
        });

    /// <summary>
    /// Monta um item de venda com o preço atual e a melhor promoção vigente do produto.
    /// Usado pelo PDV para pré-visualizar valores antes de finalizar.
    /// </summary>
    public ItemVenda MontarItem(Produto produto, int quantidade)
    {
        var promo = Consultar(SqlPromocaoVigente, r => (Id: r.Inteiro("id_promocao"), Nome: r.Texto("nome"),
                                                       Percentual: r.Decimal("percentual_desconto")),
                              P("@id", produto.Id)).FirstOrDefault();
        return new ItemVenda
        {
            IdProduto = produto.Id,
            CodigoBarras = produto.CodigoBarras,
            Produto = produto.Nome,
            Quantidade = quantidade,
            PrecoUnitario = produto.PrecoVenda,
            IdPromocao = promo.Id > 0 ? promo.Id : null,
            Promocao = promo.Id > 0 ? $"{promo.Nome} (-{promo.Percentual:0.##}%)" : null,
            DescontoUnitario = promo.Id > 0 ? CalcularDesconto(produto.PrecoVenda, promo.Percentual) : 0
        };
    }

    private const string SqlPromocaoVigente = @"
        SELECT pr.id_promocao, pr.nome, pr.percentual_desconto
        FROM promocao_produto pp
        JOIN promocoes pr ON pr.id_promocao = pp.id_promocao
        WHERE pp.id_produto = @id AND pr.ativo = 1
          AND CURDATE() BETWEEN pr.data_inicio AND pr.data_fim
        ORDER BY pr.percentual_desconto DESC
        LIMIT 1";

    private static decimal CalcularDesconto(decimal preco, decimal percentual)
        => Math.Round(preco * percentual / 100m, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Registra a venda completa (transação). Preços e promoções são relidos do
    /// banco dentro da transação, garantindo que a interface não altere valores.
    /// Retorna o número da venda gerada.
    /// </summary>
    public int Registrar(Venda venda)
    {
        if (venda.Itens.Count == 0) throw new DaoException("A venda não possui itens.");
        if (venda.DescontoAdicional < 0) throw new DaoException("O desconto não pode ser negativo.");

        // agrupa itens repetidos do mesmo produto
        var itens = venda.Itens.GroupBy(i => i.IdProduto)
                               .Select(g => (IdProduto: g.Key, Quantidade: g.Sum(i => i.Quantidade)))
                               .ToList();

        return EmTransacao((c, t) =>
        {
            int idVenda;
            using (var cmd = Comando(c, t, @"
                INSERT INTO vendas (id_cliente, id_usuario, id_forma_pagamento, data_venda, status, observacao)
                VALUES (@cliente, @usuario, @forma, NOW(), 'CONCLUIDA', @obs)",
                P("@cliente", venda.IdCliente), P("@usuario", Sessao.IdUsuario ?? venda.IdUsuario),
                P("@forma", venda.IdFormaPagamento), P("@obs", venda.Observacao)))
            {
                cmd.ExecuteNonQuery();
                idVenda = (int)cmd.LastInsertedId;
            }

            decimal bruto = 0, descontoItens = 0;
            foreach (var (idProduto, quantidade) in itens)
            {
                if (quantidade <= 0) throw new DaoException("Quantidade inválida em um dos itens.");

                // preço atual do produto
                decimal preco;
                using (var cmd = Comando(c, t, "SELECT preco_venda FROM produtos WHERE id_produto=@id AND ativo=1", P("@id", idProduto)))
                {
                    var valor = cmd.ExecuteScalar();
                    if (valor is null or DBNull) throw new DaoException($"Produto {idProduto} inexistente ou inativo.");
                    preco = Convert.ToDecimal(valor);
                }

                // melhor promoção vigente
                int? idPromocao = null;
                decimal descUnit = 0;
                using (var cmd = Comando(c, t, SqlPromocaoVigente, P("@id", idProduto)))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        idPromocao = r.Inteiro("id_promocao");
                        descUnit = CalcularDesconto(preco, r.Decimal("percentual_desconto"));
                    }
                }

                using (var cmd = Comando(c, t, @"
                    INSERT INTO itens_venda (id_venda, id_produto, id_promocao, quantidade, preco_unitario, desconto_unitario, subtotal)
                    VALUES (@venda, @prod, @promo, @qtd, @preco, @desc, @sub)",
                    P("@venda", idVenda), P("@prod", idProduto), P("@promo", idPromocao), P("@qtd", quantidade),
                    P("@preco", preco), P("@desc", descUnit), P("@sub", quantidade * (preco - descUnit))))
                {
                    cmd.ExecuteNonQuery();
                }

                // baixa automática no estoque + histórico
                EstoqueDAO.AlterarSaldo(c, t, idProduto, -quantidade);
                EstoqueDAO.RegistrarMovimentacao(c, t, idProduto, TipoMovimentacao.SAIDA, quantidade,
                                                 $"Venda nº {idVenda}", idVenda, null);

                bruto += quantidade * preco;
                descontoItens += quantidade * descUnit;
            }

            decimal desconto = descontoItens + venda.DescontoAdicional;
            if (desconto > bruto) throw new DaoException("O desconto não pode ser maior que o valor da venda.");

            using (var cmd = Comando(c, t, "UPDATE vendas SET subtotal=@sub, desconto=@desc, total=@total WHERE id_venda=@id",
                P("@sub", bruto), P("@desc", desconto), P("@total", bruto - desconto), P("@id", idVenda)))
            {
                cmd.ExecuteNonQuery();
            }

            AuditoriaDAO.Registrar("VENDA", "vendas", idVenda, $"Total {bruto - desconto:C2} - {itens.Count} produto(s)", c, t);
            return idVenda;
        });
    }

    /// <summary>Cancela a venda e devolve os itens ao estoque (transação).</summary>
    public void Cancelar(int idVenda, string motivo)
    {
        EmTransacao((c, t) =>
        {
            using (var cmd = Comando(c, t, "SELECT status FROM vendas WHERE id_venda=@id FOR UPDATE", P("@id", idVenda)))
            {
                var status = cmd.ExecuteScalar() as string
                             ?? throw new DaoException("Venda não encontrada.");
                if (status == "CANCELADA") throw new DaoException("Esta venda já está cancelada.");
            }

            var itens = new List<(int IdProduto, int Quantidade)>();
            using (var cmd = Comando(c, t, "SELECT id_produto, quantidade FROM itens_venda WHERE id_venda=@id", P("@id", idVenda)))
            using (var r = cmd.ExecuteReader())
                while (r.Read()) itens.Add((r.Inteiro("id_produto"), r.Inteiro("quantidade")));

            foreach (var (idProduto, quantidade) in itens)
            {
                EstoqueDAO.AlterarSaldo(c, t, idProduto, quantidade);
                EstoqueDAO.RegistrarMovimentacao(c, t, idProduto, TipoMovimentacao.ENTRADA, quantidade,
                                                 $"Estorno - cancelamento venda nº {idVenda}", idVenda, null);
            }

            using (var cmd = Comando(c, t, "UPDATE vendas SET status='CANCELADA', observacao=@obs WHERE id_venda=@id",
                                     P("@obs", "Cancelada: " + motivo), P("@id", idVenda)))
                cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar("CANCELAR", "vendas", idVenda, motivo, c, t);
        });
    }

    /// <summary>Histórico de vendas com filtros de período, cliente/vendedor e status.</summary>
    public List<Venda> Listar(DateTime inicio, DateTime fim, string? filtro = null, string? status = null)
    {
        const string sql = @"
            SELECT * FROM vw_vendas_resumo
            WHERE data_venda >= @inicio AND data_venda < @fim
              AND (@filtro IS NULL OR cliente LIKE @filtro OR vendedor LIKE @filtro OR CAST(id_venda AS CHAR) = @num)
              AND (@status IS NULL OR status = @status)
            ORDER BY data_venda DESC";
        return Consultar(sql, r => new Venda
        {
            Id = r.Inteiro("id_venda"),
            Data = r.Data("data_venda"),
            Cliente = r.Texto("cliente"),
            Vendedor = r.Texto("vendedor"),
            FormaPagamento = r.Texto("forma_pagamento"),
            QuantidadeItens = r.Inteiro("qtd_itens"),
            Subtotal = r.Decimal("subtotal"),
            Desconto = r.Decimal("desconto"),
            Total = r.Decimal("total"),
            Status = r.Texto("status")
        },
        P("@inicio", inicio.Date), P("@fim", fim.Date.AddDays(1)),
        P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"),
        P("@num", filtro?.Trim()),
        P("@status", string.IsNullOrWhiteSpace(status) ? null : status));
    }

    public List<ItemVenda> ListarItens(int idVenda)
    {
        const string sql = @"
            SELECT i.*, p.nome, p.codigo_barras, pr.nome AS promocao
            FROM itens_venda i
            JOIN produtos p        ON p.id_produto   = i.id_produto
            LEFT JOIN promocoes pr ON pr.id_promocao = i.id_promocao
            WHERE i.id_venda = @id
            ORDER BY p.nome";
        return Consultar(sql, r => new ItemVenda
        {
            IdVenda = r.Inteiro("id_venda"),
            IdProduto = r.Inteiro("id_produto"),
            CodigoBarras = r.Texto("codigo_barras"),
            Produto = r.Texto("nome"),
            Quantidade = r.Inteiro("quantidade"),
            PrecoUnitario = r.Decimal("preco_unitario"),
            DescontoUnitario = r.Decimal("desconto_unitario"),
            IdPromocao = r.InteiroOuNulo("id_promocao"),
            Promocao = r.TextoOuNulo("promocao")
        }, P("@id", idVenda));
    }
}
