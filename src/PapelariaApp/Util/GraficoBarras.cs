using System.Drawing.Drawing2D;
using System.Globalization;
using PapelariaApp.Model;

namespace PapelariaApp.Util;

/// <summary>
/// Controle de gráfico de barras desenhado com GDI+ (sem dependências externas).
/// Suporta orientação vertical (séries temporais) e horizontal (rankings).
/// </summary>
public class GraficoBarras : Control
{
    private List<PontoGrafico> _dados = new();

    public string Titulo { get; set; } = string.Empty;
    public Color CorBarra { get; set; } = Tema.Primaria;
    public bool Horizontal { get; set; }
    public bool FormatoMoeda { get; set; } = true;

    public GraficoBarras()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        BackColor = Tema.Superficie;
        Font = Tema.FontePequena;
        MinimumSize = new Size(200, 150);
    }

    /// <summary>Define os dados e redesenha o gráfico.</summary>
    public void DefinirDados(IEnumerable<PontoGrafico> dados)
    {
        _dados = dados.ToList();
        Invalidate();
    }

    private string Formatar(decimal valor)
    {
        if (!FormatoMoeda) return valor.ToString("N0", CultureInfo.CurrentCulture);
        return valor >= 1000 ? "R$ " + (valor / 1000m).ToString("0.#", CultureInfo.CurrentCulture) + " mil"
                             : valor.ToString("C0", CultureInfo.CurrentCulture);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.Clear(BackColor);

        using var borda = new Pen(Tema.Borda);
        g.DrawRectangle(borda, 0, 0, Width - 1, Height - 1);

        using var fonteTitulo = new Font("Segoe UI Semibold", 10.5f);
        using var pincelTexto = new SolidBrush(Tema.Texto);
        using var pincelSuave = new SolidBrush(Tema.TextoSuave);
        g.DrawString(Titulo, fonteTitulo, pincelTexto, 12, 10);

        var area = new Rectangle(12, 40, Width - 24, Height - 52);
        if (_dados.Count == 0 || _dados.All(d => d.Valor == 0))
        {
            var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("Sem dados no período", Font, pincelSuave, area, fmt);
            return;
        }

        decimal max = _dados.Max(d => d.Valor);
        if (max <= 0) max = 1;

        if (Horizontal) DesenharHorizontal(g, area, max, pincelTexto, pincelSuave);
        else DesenharVertical(g, area, max, pincelSuave);
    }

    private void DesenharVertical(Graphics g, Rectangle area, decimal max, Brush pincelSuave)
    {
        int alturaRotulo = 18;
        int alturaGrafico = area.Height - alturaRotulo - 16;
        float larguraSlot = (float)area.Width / _dados.Count;
        float larguraBarra = Math.Max(4, larguraSlot * 0.65f);

        // linhas de grade
        using var grade = new Pen(Color.FromArgb(236, 239, 244)) { DashStyle = DashStyle.Dash };
        for (int i = 1; i <= 4; i++)
        {
            float y = area.Top + 16 + alturaGrafico - alturaGrafico * i / 4f;
            g.DrawLine(grade, area.Left, y, area.Right, y);
        }

        using var pincel = new SolidBrush(CorBarra);
        using var pincelMax = new SolidBrush(Tema.Destaque);
        var centro = new StringFormat { Alignment = StringAlignment.Center };
        int pularRotulo = Math.Max(1, (int)Math.Ceiling(45 / larguraSlot)); // evita rótulos sobrepostos

        for (int i = 0; i < _dados.Count; i++)
        {
            var d = _dados[i];
            float h = (float)(d.Valor / max) * alturaGrafico;
            float x = area.Left + i * larguraSlot + (larguraSlot - larguraBarra) / 2;
            float y = area.Top + 16 + alturaGrafico - h;
            var rect = new RectangleF(x, y, larguraBarra, Math.Max(h, d.Valor > 0 ? 2 : 0));
            g.FillRectangle(d.Valor == max ? pincelMax : pincel, rect);

            if (d.Valor == max)
                g.DrawString(Formatar(d.Valor), Font, Brushes.Black,
                             new RectangleF(x - 30, y - 16, larguraBarra + 60, 16), centro);

            if (i % pularRotulo == 0)
                g.DrawString(d.Rotulo, Font, pincelSuave,
                             new RectangleF(area.Left + i * larguraSlot - 10, area.Bottom - alturaRotulo, larguraSlot + 20, alturaRotulo), centro);
        }
    }

    private void DesenharHorizontal(Graphics g, Rectangle area, decimal max, Brush pincelTexto, Brush pincelSuave)
    {
        int larguraRotulo = Math.Min(170, area.Width / 3);
        int larguraValor = 80;
        float alturaSlot = Math.Min(30, (float)area.Height / _dados.Count);
        float alturaBarra = alturaSlot * 0.62f;
        float larguraMax = area.Width - larguraRotulo - larguraValor;

        using var pincel = new SolidBrush(CorBarra);
        var formatoRotulo = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };

        for (int i = 0; i < _dados.Count; i++)
        {
            var d = _dados[i];
            float y = area.Top + i * alturaSlot;
            g.DrawString(d.Rotulo, Font, pincelTexto, new RectangleF(area.Left, y, larguraRotulo - 6, alturaSlot), formatoRotulo);

            float w = (float)(d.Valor / max) * larguraMax;
            using var caminho = Arredondado(new RectangleF(area.Left + larguraRotulo, y + (alturaSlot - alturaBarra) / 2, Math.Max(w, 2), alturaBarra), 3);
            g.FillPath(pincel, caminho);

            g.DrawString(Formatar(d.Valor), Font, pincelSuave,
                         new RectangleF(area.Left + larguraRotulo + w + 4, y, larguraValor, alturaSlot), formatoRotulo);
        }
    }

    private static GraphicsPath Arredondado(RectangleF r, float raio)
    {
        var caminho = new GraphicsPath();
        float d = Math.Min(raio * 2, Math.Min(r.Width, r.Height));
        if (d <= 0) { caminho.AddRectangle(r); return caminho; }
        caminho.AddArc(r.X, r.Y, d, d, 180, 90);
        caminho.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        caminho.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        caminho.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        caminho.CloseFigure();
        return caminho;
    }
}
