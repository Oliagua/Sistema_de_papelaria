using MySqlConnector;
using PapelariaApp.Model;

namespace PapelariaApp.DAO;

/// <summary>Acesso a dados da tabela clientes.</summary>
public class ClienteDAO : BaseDAO
{
    private static Cliente Mapear(MySqlDataReader r) => new()
    {
        Id = r.Inteiro("id_cliente"),
        TipoPessoa = r.Texto("tipo_pessoa"),
        Nome = r.Texto("nome"),
        CpfCnpj = r.TextoOuNulo("cpf_cnpj"),
        Email = r.TextoOuNulo("email"),
        Telefone = r.TextoOuNulo("telefone"),
        Logradouro = r.TextoOuNulo("logradouro"),
        Numero = r.TextoOuNulo("numero"),
        Bairro = r.TextoOuNulo("bairro"),
        Cidade = r.TextoOuNulo("cidade"),
        Uf = r.TextoOuNulo("uf"),
        Cep = r.TextoOuNulo("cep"),
        Ativo = r.Logico("ativo")
    };

    /// <summary>Pesquisa clientes por nome, CPF/CNPJ, e-mail, telefone ou cidade.</summary>
    public List<Cliente> Listar(string? filtro = null, bool somenteAtivos = false)
    {
        const string sql = @"
            SELECT * FROM clientes
            WHERE (@filtro IS NULL OR nome LIKE @filtro OR cpf_cnpj LIKE @filtro
                   OR email LIKE @filtro OR telefone LIKE @filtro OR cidade LIKE @filtro)
              AND (@ativos = 0 OR ativo = 1)
            ORDER BY nome";
        return Consultar(sql, Mapear,
            P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"),
            P("@ativos", somenteAtivos ? 1 : 0));
    }

    public int Inserir(Cliente c)
    {
        const string sql = @"
            INSERT INTO clientes (tipo_pessoa, nome, cpf_cnpj, email, telefone, logradouro,
                                  numero, bairro, cidade, uf, cep, ativo)
            VALUES (@tipo, @nome, @doc, @email, @tel, @log, @num, @bairro, @cidade, @uf, @cep, @ativo);
            SELECT LAST_INSERT_ID();";
        var id = Convert.ToInt32(Escalar(sql, Parametros(c)));
        AuditoriaDAO.Registrar("INSERIR", "clientes", id, c.Nome);
        return id;
    }

    public void Atualizar(Cliente c)
    {
        const string sql = @"
            UPDATE clientes SET tipo_pessoa=@tipo, nome=@nome, cpf_cnpj=@doc, email=@email,
                   telefone=@tel, logradouro=@log, numero=@num, bairro=@bairro, cidade=@cidade,
                   uf=@uf, cep=@cep, ativo=@ativo
            WHERE id_cliente=@id";
        var parametros = Parametros(c).Append(P("@id", c.Id)).ToArray();
        Executar(sql, parametros);
        AuditoriaDAO.Registrar("ALTERAR", "clientes", c.Id, c.Nome);
    }

    /// <summary>Exclui o cliente ou, se possuir vendas, apenas o inativa.</summary>
    public bool Excluir(int id)
    {
        bool excluido = ExcluirOuInativar("clientes", "id_cliente", id);
        AuditoriaDAO.Registrar(excluido ? "EXCLUIR" : "INATIVAR", "clientes", id, null);
        return excluido;
    }

    private static MySqlParameter[] Parametros(Cliente c) => new[]
    {
        P("@tipo", c.TipoPessoa), P("@nome", c.Nome), P("@doc", c.CpfCnpj), P("@email", c.Email),
        P("@tel", c.Telefone), P("@log", c.Logradouro), P("@num", c.Numero), P("@bairro", c.Bairro),
        P("@cidade", c.Cidade), P("@uf", c.Uf?.ToUpperInvariant()), P("@cep", c.Cep), P("@ativo", c.Ativo)
    };
}
