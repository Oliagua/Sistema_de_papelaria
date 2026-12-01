namespace PapelariaApp.Util;

/// <summary>
/// Tema visual personalizado do sistema: paleta de cores, fontes e
/// métodos para padronizar a aparência dos controles.
/// </summary>
public static class Tema
{
    // Paleta
    public static readonly Color Primaria = Color.FromArgb(37, 64, 143);      // azul caneta
    public static readonly Color PrimariaEscura = Color.FromArgb(27, 37, 64);  // barra lateral
    public static readonly Color PrimariaHover = Color.FromArgb(52, 66, 105);
    public static readonly Color Destaque = Color.FromArgb(245, 166, 35);     // amarelo lápis
    public static readonly Color Sucesso = Color.FromArgb(46, 158, 91);
    public static readonly Color Perigo = Color.FromArgb(214, 69, 69);
    public static readonly Color Info = Color.FromArgb(45, 156, 219);
    public static readonly Color Neutro = Color.FromArgb(108, 117, 125);
    public static readonly Color Fundo = Color.FromArgb(243, 245, 249);
    public static readonly Color Superficie = Color.White;
    public static readonly Color Borda = Color.FromArgb(221, 226, 234);
    public static readonly Color Texto = Color.FromArgb(31, 41, 55);
    public static readonly Color TextoSuave = Color.FromArgb(107, 114, 128);
    public static readonly Color LinhaAlerta = Color.FromArgb(253, 226, 226);
    public static readonly Color LinhaAlternada = Color.FromArgb(248, 250, 252);

    // Fontes
    public static readonly Font Fonte = new("Segoe UI", 9.75f);
    public static readonly Font FonteNegrito = new("Segoe UI Semibold", 9.75f);
    public static readonly Font FonteTitulo = new("Segoe UI Semibold", 16f);
    public static readonly Font FonteSubtitulo = new("Segoe UI Semibold", 11.5f);
    public static readonly Font FonteGrande = new("Segoe UI Semibold", 20f);
    public static readonly Font FontePequena = new("Segoe UI", 8.5f);

    /// <summary>Aplica fundo e fonte padrão ao formulário.</summary>
    public static void AplicarForm(Form form)
    {
        form.BackColor = Fundo;
        form.Font = Fonte;
        form.ForeColor = Texto;
    }

    /// <summary>Cria um botão "flat" colorido.</summary>
    public static Button Botao(string texto, Color cor, int largura = 110, int altura = 34)
    {
        var botao = new Button
        {
            Text = texto,
            Width = largura,
            Height = altura,
            FlatStyle = FlatStyle.Flat,
            BackColor = cor,
            ForeColor = Color.White,
            Font = FonteNegrito,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0),
            UseVisualStyleBackColor = false
        };
        botao.FlatAppearance.BorderSize = 0;
        botao.FlatAppearance.MouseOverBackColor = ControlPaint.Light(cor, 0.15f);
        return botao;
    }

    /// <summary>Padroniza a aparência de um DataGridView (somente leitura).</summary>
    public static void EstilizarGrid(DataGridView grid)
    {
        grid.BackgroundColor = Superficie;
        grid.BorderStyle = BorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Borda;
        grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.ReadOnly = true;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 36;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Primaria;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = FonteNegrito;
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Primaria;
        grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
        grid.DefaultCellStyle.Font = Fonte;
        grid.DefaultCellStyle.ForeColor = Texto;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 226, 255);
        grid.DefaultCellStyle.SelectionForeColor = Texto;
        grid.DefaultCellStyle.Padding = new Padding(4, 0, 0, 0);
        grid.AlternatingRowsDefaultCellStyle.BackColor = LinhaAlternada;
        grid.RowTemplate.Height = 30;

        // formata colunas monetárias / datas automaticamente após o bind
        grid.DataBindingComplete += (_, _) => FormatarColunas(grid);
    }

    /// <summary>Aplica formato de moeda, data e alinhamento conforme o tipo da coluna.</summary>
    public static void FormatarColunas(DataGridView grid)
    {
        foreach (DataGridViewColumn col in grid.Columns)
        {
            // colunas de texto longo recebem mais espaço; códigos e flags, menos
            col.FillWeight = col.DataPropertyName switch
            {
                "Nome" or "Produto" or "RazaoSocial" or "Detalhes" or "Motivo" or "Descricao" or "Fornecedor" => 230,
                "Cliente" or "Email" or "Vendedor" or "Usuario" or "Data" or "DataHora" or "DataPedido" or "DataRecebimento" or "Rotulo" => 150,
                "Id" or "Uf" or "TipoPessoa" or "Unidade" or "Ativo" or "Quantidade" or "QuantidadeItens" or "IdRegistro" => 60,
                _ => 100
            };
            var tipo = Nullable.GetUnderlyingType(col.ValueType ?? typeof(object)) ?? col.ValueType;
            if (tipo == typeof(decimal))
            {
                bool percentual = col.HeaderText.Contains('%');
                col.DefaultCellStyle.Format = percentual ? "N2" : "C2";
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            else if (tipo == typeof(DateTime))
            {
                bool soData = col.HeaderText is "Início" or "Fim";
                col.DefaultCellStyle.Format = soData ? "dd/MM/yyyy" : "dd/MM/yyyy HH:mm";
            }
            else if (tipo == typeof(int) || tipo == typeof(long))
            {
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }
    }

    /// <summary>Cria um rótulo de campo de formulário.</summary>
    public static Label Rotulo(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        ForeColor = TextoSuave,
        Font = FontePequena,
        Margin = new Padding(0, 6, 0, 2)
    };
}
