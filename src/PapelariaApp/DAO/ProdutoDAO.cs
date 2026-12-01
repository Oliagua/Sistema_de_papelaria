using MySqlConnector;
using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>
/// Acesso a dados de produtos. O cadastro do produto e o seu registro de
/// estoque (1:1) são gravados na mesma transação, assim como a lista de
/// fornecedores (relacionamento N:N produto_fornecedor).
/// </summary>
public class ProdutoDAO : BaseDAO
{
    internal static Produto Mapear(MySqlDataReader r) => new()
    {
        Id = r.Inteiro("id_produto"),
        CodigoBarras = r.Texto("codigo_barras"),
        Nome = r.Texto("nome"),
        IdCategoria = r.Inteiro("id_categoria"),
        Categoria = r.Texto("categoria"),
        Unidade = r.Texto("unidade"),
        PrecoCusto = r.Decimal("preco_custo"),
        PrecoVenda = r.Decimal("preco_venda"),
        Quantidade = r.Inteiro("quantidade"),
        EstoqueMinimo = r.Inteiro("estoque_minimo"),
        Localizacao = r.TextoOuNulo("localizacao"),
        Ativo = r.Logico("ativo")
    };

    /// <summary>
    /// Pesquisa produtos por nome/código, com filtro opcional por categoria
    /// e opção de trazer apenas os itens com estoque baixo.
    /// </summary>
    public List<Produto> Listar(string? filtro = null, int? idCategoria = null,
                                bool somenteAtivos = false, bool somenteEstoqueBaixo = false)
    {
        const string sql = @"
            SELECT * FROM vw_produtos_estoque
            WHERE (@filtro IS NULL OR nome LIKE @filtro OR codigo_barras LIKE @filtro)
              AND (@categoria IS NULL OR id_categoria = @categoria)
              AND (@ativos = 0 OR ativo = 1)
              AND (@baixo = 0 OR estoque_baixo = 1)
            ORDER BY nome";
        return Consultar(sql, Mapear,
            P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"),
            P("@categoria", idCategoria is > 0 ? idCategoria : null),
            P("@ativos", somenteAtivos ? 1 : 0),
            P("@baixo", somenteEstoqueBaixo ? 1 : 0));
    }

    /// <summary>Busca um produto pelo código de barras (leitor no PDV).</summary>
    public Produto? ObterPorCodigo(string codigoBarras)
        => Consultar("SELECT * FROM vw_produtos_estoque WHERE codigo_barras = @cod AND ativo = 1",
                     Mapear, P("@cod", codigoBarras.Trim())).FirstOrDefault();

    public Produto? ObterPorId(int id)
    {
        var produto = Consultar("SELECT * FROM vw_produtos_estoque WHERE id_produto = @id", Mapear, P("@id", id))
                      .FirstOrDefault();
        if (produto != null)
        {
            produto.Descricao = Escalar("SELECT descricao FROM produtos WHERE id_produto=@id", P("@id", id)) as string;
            produto.Fornecedores = ListarFornecedores(id);
        }
        return produto;
    }

    /// <summary>Fornecedores associados ao produto (N:N).</summary>
    public List<ProdutoFornecedor> ListarFornecedores(int idProduto)
    {
        const string sql = @"
            SELECT pf.*, COALESCE(f.nome_fantasia, f.razao_social) AS fornecedor
            FROM produto_fornecedor pf
            JOIN fornecedores f ON f.id_fornecedor = pf.id_fornecedor
            WHERE pf.id_produto = @id
            ORDER BY fornecedor";
        return Consultar(sql, r => new ProdutoFornecedor
        {
            IdProduto = r.Inteiro("id_produto"),
            IdFornecedor = r.Inteiro("id_fornecedor"),
            Fornecedor = r.Texto("fornecedor"),
            CodigoFornecedor = r.TextoOuNulo("codigo_fornecedor"),
            PrecoCusto = r.Decimal("preco_custo"),
            PrazoEntregaDias = r.Inteiro("prazo_entrega_dias")
        }, P("@id", idProduto));
    }

    /// <summary>Insere produto + estoque inicial + fornecedores em uma única transação.</summary>
    public int Inserir(Produto p, int estoqueInicial)
    {
        return EmTransacao((c, t) =>
        {
            const string sqlProduto = @"
                INSERT INTO produtos (id_categoria, codigo_barras, nome, descricao, unidade, preco_custo, preco_venda, ativo)
                VALUES (@cat, @cod, @nome, @desc, @un, @custo, @venda, @ativo)";
            using (var cmd = Comando(c, t, sqlProduto, ParametrosProduto(p)))
            {
                cmd.ExecuteNonQuery();
                p.Id = (int)cmd.LastInsertedId;
            }

            using (var cmd = Comando(c, t,
                "INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao) VALUES (@id, @qtd, @min, @loc)",
                P("@id", p.Id), P("@qtd", estoqueInicial), P("@min", p.EstoqueMinimo), P("@loc", p.Localizacao)))
            {
                cmd.ExecuteNonQuery();
            }

            if (estoqueInicial > 0)
            {
                EstoqueDAO.RegistrarMovimentacao(c, t, p.Id, TipoMovimentacao.ENTRADA, estoqueInicial,
                                                 "Estoque inicial no cadastro", null, null);
            }

            GravarFornecedores(c, t, p);
            AuditoriaDAO.Registrar("INSERIR", "produtos", p.Id, p.Nome, c, t);
            return p.Id;
        });
    }

    /// <summary>Atualiza produto, parâmetros de estoque e fornecedores (transação).</summary>
    public void Atualizar(Produto p)
    {
        EmTransacao((c, t) =>
        {
            const string sql = @"
                UPDATE produtos SET id_categoria=@cat, codigo_barras=@cod, nome=@nome, descricao=@desc,
                       unidade=@un, preco_custo=@custo, preco_venda=@venda, ativo=@ativo
                WHERE id_produto=@id";
            using (var cmd = Comando(c, t, sql, ParametrosProduto(p).Append(P("@id", p.Id)).ToArray()))
                cmd.ExecuteNonQuery();

            // INSERT ... ON DUPLICATE KEY garante a existência do registro 1:1 de estoque
            using (var cmd = Comando(c, t, @"
                INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao)
                VALUES (@id, 0, @min, @loc)
                ON DUPLICATE KEY UPDATE estoque_minimo = @min, localizacao = @loc",
                P("@id", p.Id), P("@min", p.EstoqueMinimo), P("@loc", p.Localizacao)))
                cmd.ExecuteNonQuery();

            GravarFornecedores(c, t, p);
            AuditoriaDAO.Registrar("ALTERAR", "produtos", p.Id, $"{p.Nome} - preço {p.PrecoVenda:C2}", c, t);
        });
    }

    /// <summary>Exclui o produto ou, se já tiver sido vendido/comprado, apenas o inativa.</summary>
    public bool Excluir(int id)
    {
        bool excluido;
        try
        {
            // movimentações sem venda/pedido (ex.: estoque inicial) não impedem a exclusão
            excluido = EmTransacao((c, t) =>
            {
                using (var cmd = Comando(c, t, "DELETE FROM movimentacoes_estoque WHERE id_produto=@id AND id_venda IS NULL AND id_pedido_compra IS NULL", P("@id", id)))
                    cmd.ExecuteNonQuery();
                using (var cmd = Comando(c, t, "DELETE FROM produtos WHERE id_produto=@id", P("@id", id)))
                    cmd.ExecuteNonQuery();
                return true;
            });
        }
        catch (DaoException ex) when (ex.CodigoMySql == 1451)
        {
            Executar("UPDATE produtos SET ativo = 0 WHERE id_produto=@id", P("@id", id));
            excluido = false;
        }
        AuditoriaDAO.Registrar(excluido ? "EXCLUIR" : "INATIVAR", "produtos", id, null);
        return excluido;
    }

    /// <summary>Substitui a lista de fornecedores do produto (tabela N:N).</summary>
    private static void GravarFornecedores(MySqlConnection c, MySqlTransaction t, Produto p)
    {
        using (var cmd = Comando(c, t, "DELETE FROM produto_fornecedor WHERE id_produto=@id", P("@id", p.Id)))
            cmd.ExecuteNonQuery();

        foreach (var pf in p.Fornecedores)
        {
            using var cmd = Comando(c, t, @"
                INSERT INTO produto_fornecedor (id_produto, id_fornecedor, codigo_fornecedor, preco_custo, prazo_entrega_dias)
                VALUES (@prod, @forn, @cod, @custo, @prazo)",
                P("@prod", p.Id), P("@forn", pf.IdFornecedor), P("@cod", pf.CodigoFornecedor),
                P("@custo", pf.PrecoCusto), P("@prazo", pf.PrazoEntregaDias));
            cmd.ExecuteNonQuery();
        }
    }

    private static MySqlParameter[] ParametrosProduto(Produto p) => new[]
    {
        P("@cat", p.IdCategoria), P("@cod", p.CodigoBarras), P("@nome", p.Nome), P("@desc", p.Descricao),
        P("@un", p.Unidade), P("@custo", p.PrecoCusto), P("@venda", p.PrecoVenda), P("@ativo", p.Ativo)
    };
}
