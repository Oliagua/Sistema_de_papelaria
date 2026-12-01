using System.Security.Cryptography;
using System.Text;

namespace PapelariaApp.Util;

/// <summary>
/// Funções de segurança para senhas: o banco armazena apenas
/// SHA-256(salt + senha) e o salt aleatório de cada usuário.
/// </summary>
public static class Seguranca
{
    /// <summary>Gera um salt aleatório de 16 bytes (32 caracteres hexadecimais).</summary>
    public static string GerarSalt()
        => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    /// <summary>Calcula o hash SHA-256 (hexadecimal minúsculo) de salt + senha.</summary>
    public static string GerarHash(string salt, string senha)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(salt + senha));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    /// <summary>Compara o hash em tempo constante (evita ataques de temporização).</summary>
    public static bool VerificarSenha(string senha, string salt, string hashArmazenado)
    {
        var calculado = Encoding.ASCII.GetBytes(GerarHash(salt, senha));
        var armazenado = Encoding.ASCII.GetBytes(hashArmazenado.ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(calculado, armazenado);
    }
}
