using MySqlConnector;
using PapelariaApp.Model;
using PapelariaApp.Util;

namespace PapelariaApp.DAO;

/// <summary>Acesso a dados de usuários e autenticação.</summary>
public class UsuarioDAO : BaseDAO
{
    private const string SqlBase = @"
        SELECT u.*, p.nome AS perfil
        FROM usuarios u
        JOIN perfis p ON p.id_perfil = u.id_perfil";

    private static Usuario Mapear(MySqlDataReader r) => new()
    {
        Id = r.Inteiro("id_usuario"),
        IdPerfil = r.Inteiro("id_perfil"),
        Perfil = r.Texto("perfil"),
        Nome = r.Texto("nome"),
        Login = r.Texto("login"),
        Email = r.TextoOuNulo("email"),
        Ativo = r.Logico("ativo"),
        UltimoAcesso = r.DataOuNula("ultimo_acesso"),
        SenhaHash = r.Texto("senha_hash"),
        SenhaSalt = r.Texto("senha_salt")
    };

    /// <summary>
    /// Autentica o usuário. Retorna o usuário e suas permissões, ou null se
    /// login/senha forem inválidos ou o usuário estiver inativo.
    /// </summary>
    public (Usuario usuario, List<string> permissoes)? Autenticar(string login, string senha)
    {
        var usuario = Consultar(SqlBase + " WHERE u.login = @login AND u.ativo = 1", Mapear, P("@login", login.Trim()))
                      .FirstOrDefault();
        if (usuario == null || !Seguranca.VerificarSenha(senha, usuario.SenhaSalt, usuario.SenhaHash))
            return null;

        var permissoes = new PerfilDAO().ListarCodigosPermissao(usuario.IdPerfil);
        Executar("UPDATE usuarios SET ultimo_acesso = NOW() WHERE id_usuario = @id", P("@id", usuario.Id));
        return (usuario, permissoes);
    }

    public List<Usuario> Listar(string? filtro = null)
    {
        return Consultar(SqlBase + @"
            WHERE (@filtro IS NULL OR u.nome LIKE @filtro OR u.login LIKE @filtro OR u.email LIKE @filtro)
            ORDER BY u.nome", Mapear,
            P("@filtro", string.IsNullOrWhiteSpace(filtro) ? null : $"%{filtro.Trim()}%"));
    }

    /// <summary>Insere um usuário gerando salt e hash da senha.</summary>
    public int Inserir(Usuario u, string senha)
    {
        var salt = Seguranca.GerarSalt();
        var id = Convert.ToInt32(Escalar(@"
            INSERT INTO usuarios (id_perfil, nome, login, senha_hash, senha_salt, email, ativo)
            VALUES (@perfil, @nome, @login, @hash, @salt, @email, @ativo);
            SELECT LAST_INSERT_ID();",
            P("@perfil", u.IdPerfil), P("@nome", u.Nome), P("@login", u.Login),
            P("@hash", Seguranca.GerarHash(salt, senha)), P("@salt", salt),
            P("@email", u.Email), P("@ativo", u.Ativo)));
        AuditoriaDAO.Registrar("INSERIR", "usuarios", id, u.Login);
        return id;
    }

    /// <summary>Atualiza o usuário. A senha só é alterada se uma nova for informada.</summary>
    public void Atualizar(Usuario u, string? novaSenha)
    {
        Executar("UPDATE usuarios SET id_perfil=@perfil, nome=@nome, login=@login, email=@email, ativo=@ativo WHERE id_usuario=@id",
            P("@perfil", u.IdPerfil), P("@nome", u.Nome), P("@login", u.Login),
            P("@email", u.Email), P("@ativo", u.Ativo), P("@id", u.Id));

        if (!string.IsNullOrEmpty(novaSenha))
        {
            var salt = Seguranca.GerarSalt();
            Executar("UPDATE usuarios SET senha_hash=@hash, senha_salt=@salt WHERE id_usuario=@id",
                P("@hash", Seguranca.GerarHash(salt, novaSenha)), P("@salt", salt), P("@id", u.Id));
        }
        AuditoriaDAO.Registrar("ALTERAR", "usuarios", u.Id, u.Login + (novaSenha != null ? " (senha alterada)" : ""));
    }

    public bool Excluir(int id)
    {
        if (id == Sessao.IdUsuario)
            throw new DaoException("Não é possível excluir o usuário que está logado.");
        bool excluido = ExcluirOuInativar("usuarios", "id_usuario", id);
        AuditoriaDAO.Registrar(excluido ? "EXCLUIR" : "INATIVAR", "usuarios", id, null);
        return excluido;
    }
}
