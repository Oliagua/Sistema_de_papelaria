using System.Text.RegularExpressions;

namespace PapelariaApp.Util;

/// <summary>Exceção lançada quando um campo do formulário é inválido.</summary>
public class ValidacaoException : Exception
{
    public Control? Campo { get; }
    public ValidacaoException(string mensagem, Control? campo = null) : base(mensagem) => Campo = campo;
}

/// <summary>Regras de validação reutilizadas pelos formulários.</summary>
public static partial class Validacao
{
    /// <summary>Garante que o campo de texto foi preenchido.</summary>
    public static string Obrigatorio(Control campo, string nomeCampo)
    {
        var texto = campo.Text.Trim();
        if (string.IsNullOrEmpty(texto))
            throw new ValidacaoException($"O campo \"{nomeCampo}\" é obrigatório.", campo);
        return texto;
    }

    /// <summary>Garante que um item foi selecionado no ComboBox.</summary>
    public static int SelecionadoObrigatorio(ComboBox combo, string nomeCampo)
    {
        if (combo.SelectedValue is int id && id > 0) return id;
        throw new ValidacaoException($"Selecione um valor para \"{nomeCampo}\".", combo);
    }

    /// <summary>Retorna null para texto vazio (campos opcionais).</summary>
    public static string? Opcional(Control campo)
    {
        var texto = campo.Text.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto;
    }

    public static void Email(Control campo)
    {
        var texto = campo.Text.Trim();
        if (texto.Length > 0 && !EmailRegex().IsMatch(texto))
            throw new ValidacaoException("E-mail inválido.", campo);
    }

    public static void Uf(Control campo)
    {
        var texto = campo.Text.Trim();
        if (texto.Length > 0 && !Regex.IsMatch(texto, "^[A-Za-z]{2}$"))
            throw new ValidacaoException("UF deve conter 2 letras.", campo);
    }

    /// <summary>Valida CPF (11 dígitos) ou CNPJ (14 dígitos) pelos dígitos verificadores.</summary>
    public static void CpfCnpj(Control campo, bool obrigatorio = false)
    {
        var digitos = new string(campo.Text.Where(char.IsDigit).ToArray());
        if (digitos.Length == 0)
        {
            if (obrigatorio) throw new ValidacaoException("CPF/CNPJ é obrigatório.", campo);
            return;
        }
        bool valido = digitos.Length switch
        {
            11 => CpfValido(digitos),
            14 => CnpjValido(digitos),
            _ => false
        };
        if (!valido) throw new ValidacaoException("CPF/CNPJ inválido.", campo);
    }

    private static bool CpfValido(string cpf)
    {
        if (cpf.Distinct().Count() == 1) return false;
        int Digito(int len)
        {
            int soma = 0;
            for (int i = 0; i < len; i++) soma += (cpf[i] - '0') * (len + 1 - i);
            int resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }
        return Digito(9) == cpf[9] - '0' && Digito(10) == cpf[10] - '0';
    }

    private static bool CnpjValido(string cnpj)
    {
        if (cnpj.Distinct().Count() == 1) return false;
        int[] p1 = { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        int[] p2 = { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
        int Digito(int[] pesos)
        {
            int soma = 0;
            for (int i = 0; i < pesos.Length; i++) soma += (cnpj[i] - '0') * pesos[i];
            int resto = soma % 11;
            return resto < 2 ? 0 : 11 - resto;
        }
        return Digito(p1) == cnpj[12] - '0' && Digito(p2) == cnpj[13] - '0';
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
