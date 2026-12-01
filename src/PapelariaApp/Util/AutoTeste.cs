using System.Text;
using PapelariaApp.DAO;
using PapelariaApp.Model;

namespace PapelariaApp.Util;

/// <summary>
/// Teste automatizado das regras de negócio críticas contra o banco real.
/// Uso: PapelariaApp.exe --autoteste "C:\caminho\resultado.txt"
/// ATENÇÃO: grava dados no banco (recrie-o com o script depois, se desejar).
/// </summary>
public static class AutoTeste
{
    private static readonly StringBuilder Log = new();
    private static int _falhas;

    public static int Executar(string arquivoSaida)
    {
        try
        {
            var r = new UsuarioDAO().Autenticar("admin", "admin123") ?? throw new Exception("login admin falhou");
            Sessao.Iniciar(r.usuario, r.permissoes);
            Verificar("Login admin com senha correta", true);
            Verificar("Login com senha errada é recusado", new UsuarioDAO().Autenticar("admin", "errada") == null);
            Verificar("Admin possui 12 permissões", r.permissoes.Count == 12);

            var produtoDao = new ProdutoDAO();
            var vendaDao = new VendaDAO();
            int Saldo(int id) => produtoDao.ObterPorId(id)!.Quantidade;
            int QtdVendas() => vendaDao.Listar(DateTime.Today.AddYears(-1), DateTime.Today).Count;

            // ---- venda com baixa automática ----
            int saldoCaderno = Saldo(1), saldoCaneta = Saldo(5);
            var venda = new Venda
            {
                IdFormaPagamento = 4,
                DescontoAdicional = 1.00m,
                Itens = new()
                {
                    new ItemVenda { IdProduto = 1, Quantidade = 2 },
                    new ItemVenda { IdProduto = 5, Quantidade = 3 },
                    new ItemVenda { IdProduto = 5, Quantidade = 1 } // repetido: deve ser agrupado
                }
            };
            int idVenda = vendaDao.Registrar(venda);
            var registrada = vendaDao.Listar(DateTime.Today, DateTime.Today).First(v => v.Id == idVenda);
            decimal esperadoCaderno = 2 * (29.90m - Math.Round(29.90m * 0.15m, 2, MidpointRounding.AwayFromZero)); // promoção 15% vigente (arredondamento comercial)
            decimal esperado = esperadoCaderno + 4 * 2.50m - 1.00m;
            Verificar($"Venda {idVenda} registrada com total calculado ({registrada.Total:C2} = {esperado:C2})", registrada.Total == esperado);
            Verificar("Baixa de estoque do caderno (-2)", Saldo(1) == saldoCaderno - 2);
            Verificar("Baixa de estoque da caneta, itens agrupados (-4)", Saldo(5) == saldoCaneta - 4);
            Verificar("Itens gravados (2 linhas)", vendaDao.ListarItens(idVenda).Count == 2);
            Verificar("Promoção aplicada ao caderno", vendaDao.ListarItens(idVenda).First(i => i.IdProduto == 1).IdPromocao == 1);

            // ---- rollback com estoque insuficiente ----
            int vendasAntes = QtdVendas();
            int saldoPapel = Saldo(26);
            bool bloqueou = false;
            try
            {
                vendaDao.Registrar(new Venda
                {
                    IdFormaPagamento = 1,
                    Itens = new() { new ItemVenda { IdProduto = 26, Quantidade = 1 }, new ItemVenda { IdProduto = 23, Quantidade = 9999 } }
                });
            }
            catch (DaoException ex) { bloqueou = ex.Message.Contains("Estoque insuficiente"); }
            Verificar("Venda com estoque insuficiente é bloqueada", bloqueou);
            Verificar("ROLLBACK: nenhuma venda criada", QtdVendas() == vendasAntes);
            Verificar("ROLLBACK: estoque do 1º item não foi baixado", Saldo(26) == saldoPapel);

            // ---- cancelamento com estorno ----
            vendaDao.Cancelar(idVenda, "Teste automatizado");
            Verificar("Cancelamento estorna o caderno", Saldo(1) == saldoCaderno);
            Verificar("Cancelamento estorna a caneta", Saldo(5) == saldoCaneta);
            bool duplo = false;
            try { vendaDao.Cancelar(idVenda, "de novo"); } catch (DaoException) { duplo = true; }
            Verificar("Não permite cancelar duas vezes", duplo);

            // ---- movimentação manual ----
            var estoqueDao = new EstoqueDAO();
            estoqueDao.Movimentar(10, TipoMovimentacao.ENTRADA, 7, "Teste entrada");
            int saldoBorracha = Saldo(10);
            estoqueDao.Movimentar(10, TipoMovimentacao.SAIDA, 7, "Teste saída");
            Verificar("Entrada e saída manual", Saldo(10) == saldoBorracha - 7);
            bool negativo = false;
            try { estoqueDao.Movimentar(10, TipoMovimentacao.SAIDA, 999999, "x"); } catch (DaoException) { negativo = true; }
            Verificar("Saída maior que o saldo é bloqueada", negativo);

            // ---- pedido de compra ----
            var pedidoDao = new PedidoCompraDAO();
            int saldoAtlas = Saldo(30);
            int idPedido = pedidoDao.Inserir(new PedidoCompra
            {
                IdFornecedor = 5,
                Itens = new() { new ItemPedidoCompra { IdProduto = 30, Quantidade = 12, CustoUnitario = 31m } }
            });
            Verificar("Pedido criado ABERTO sem alterar estoque", Saldo(30) == saldoAtlas);
            pedidoDao.Receber(idPedido);
            Verificar("Recebimento dá entrada no estoque (+12)", Saldo(30) == saldoAtlas + 12);
            Verificar("Recebimento atualiza custo do produto", produtoDao.ObterPorId(30)!.PrecoCusto == 31m);

            // ---- CRUD cliente ----
            var clienteDao = new ClienteDAO();
            int idCli = clienteDao.Inserir(new Cliente { Nome = "Cliente Teste", CpfCnpj = "529.982.247-25", TipoPessoa = "F" });
            Verificar("Cliente inserido e pesquisável", clienteDao.Listar("Cliente Teste").Any(c => c.Id == idCli));
            clienteDao.Atualizar(new Cliente { Id = idCli, Nome = "Cliente Teste Alterado", CpfCnpj = "529.982.247-25", TipoPessoa = "F" });
            Verificar("Cliente alterado", clienteDao.Listar("Alterado").Any(c => c.Id == idCli));
            bool duplicado = false;
            try { clienteDao.Inserir(new Cliente { Nome = "Outro", CpfCnpj = "529.982.247-25" }); }
            catch (DaoException ex) { duplicado = ex.CodigoMySql == 1062; }
            Verificar("CPF duplicado é recusado (UNIQUE)", duplicado);
            Verificar("Cliente sem vendas é excluído fisicamente", clienteDao.Excluir(idCli));
            Verificar("Cliente com vendas é apenas inativado", !clienteDao.Excluir(1) && !clienteDao.Listar("Ana Beatriz").First().Ativo);
            var ana = clienteDao.Listar("Ana Beatriz").First();
            ana.Ativo = true; // reativa para não afetar a demonstração
            clienteDao.Atualizar(ana);

            // ---- CRUD produto com fornecedores (N:N) ----
            int idProd = produtoDao.Inserir(new Produto
            {
                CodigoBarras = "0000000000001", Nome = "Produto Teste", IdCategoria = 1, PrecoVenda = 10, PrecoCusto = 5,
                EstoqueMinimo = 2, Fornecedores = new() { new ProdutoFornecedor { IdFornecedor = 1, PrecoCusto = 5, PrazoEntregaDias = 3 } }
            }, estoqueInicial: 15);
            var novo = produtoDao.ObterPorId(idProd)!;
            Verificar("Produto inserido com estoque inicial e fornecedor", novo.Quantidade == 15 && novo.Fornecedores.Count == 1);
            Verificar("Produto novo é excluído (cascata estoque/fornecedor)", produtoDao.Excluir(idProd));

            // ---- validações ----
            Verificar("Filtro por categoria", produtoDao.Listar(idCategoria: 7).All(p => p.IdCategoria == 7));
            Verificar("Consulta de estoque baixo", produtoDao.Listar(somenteEstoqueBaixo: true).All(p => p.Quantidade <= p.EstoqueMinimo));
            Verificar("Relatório: resumo do período", new RelatorioDAO().Resumo(DateTime.Today.AddDays(-30), DateTime.Today).QuantidadeVendas > 0);
            Verificar("Auditoria registrou operações", new AuditoriaDAO().Listar(DateTime.Today, DateTime.Today, "VENDA").Count > 0);

            // ---- exportação PDF / Excel ----
            using (var form = new Form())
            using (var grid = new DataGridView())
            {
                form.Controls.Add(grid);
                form.CreateControl();
                grid.CreateControl();
                grid.DataSource = produtoDao.Listar();
                Tema.FormatarColunas(grid);
                var pdf = Path.Combine(Path.GetTempPath(), "autoteste_exportacao.pdf");
                var xlsx = Path.Combine(Path.GetTempPath(), "autoteste_exportacao.xlsx");
                Exportador.GerarPdf(grid, "Posição de Estoque", "Período: teste", new[] { "Resumo: ação, preço, promoção" }, pdf);
                Exportador.GerarExcel(grid, "Posição de Estoque", null, xlsx);
                Verificar($"Exportação para PDF ({new FileInfo(pdf).Length} bytes)", new FileInfo(pdf).Length > 1000);
                Verificar($"Exportação para Excel ({new FileInfo(xlsx).Length} bytes)", new FileInfo(xlsx).Length > 1000);
            }
        }
        catch (Exception ex)
        {
            _falhas++;
            Log.AppendLine("EXCEÇÃO: " + ex);
        }

        Log.AppendLine(_falhas == 0 ? "\nRESULTADO: TODOS OS TESTES PASSARAM" : $"\nRESULTADO: {_falhas} FALHA(S)");
        File.WriteAllText(arquivoSaida, Log.ToString());
        return _falhas;
    }

    private static void Verificar(string descricao, bool condicao)
    {
        if (!condicao) _falhas++;
        Log.AppendLine($"[{(condicao ? "OK" : "FALHOU")}] {descricao}");
    }
}
