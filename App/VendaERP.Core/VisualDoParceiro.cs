using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using VendaERP.Core.Security;

namespace VendaERP.Core
{
    /// <summary>
    /// Logomarca e cores do ERP do parceiro, as mesmas que ele configurou no Painel. O app abre com o visual do
    /// parceiro da licença que está em uso. Do arquivo de cores só são lidos valores como "#1a2b3c": nenhum outro
    /// código do arquivo chega à tela.
    /// </summary>
    public class VisualDoParceiro
    {
        private static readonly TimeSpan Validade = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan ValidadeDaFalha = TimeSpan.FromMinutes(2);
        private static readonly Regex Cor = new(@"--(\w+)\s*:\s*#([0-9a-fA-F]{6}|[0-9a-fA-F]{3})\s*;", RegexOptions.Compiled);

        private readonly IHttpClientFactory _http;
        private readonly ConcurrentDictionary<string, (DateTime Ate, Dictionary<string, string> Cores)> _guardados = new();

        public VisualDoParceiro(IHttpClientFactory http)
        {
            _http = http;
        }

        /// <summary>Visual da licença da requisição. Sem resposta do arquivo de cores, usa as cores padrão do ERP.</summary>
        public async Task<Visual> Obter(HttpContext contexto)
        {
            var endereco = LicencaMiddleware.AcessoAtual(contexto)?.VisualUrl;
            if (!Uri.TryCreate(endereco, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
                return new Visual(null, new());

            var raiz = uri.AbsoluteUri.TrimEnd('/');
            if (_guardados.TryGetValue(raiz, out var guardado) && guardado.Ate > DateTime.UtcNow)
                return new Visual(raiz, guardado.Cores);

            Dictionary<string, string> cores;
            DateTime ate;
            try
            {
                using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                var css = await _http.CreateClient().GetStringAsync(raiz + "/css/customizacaoNew.css", limite.Token);
                cores = Cor.Matches(css).GroupBy(x => x.Groups[1].Value).ToDictionary(x => x.Key, x => Completa(x.Last().Groups[2].Value));
                ate = DateTime.UtcNow.Add(Validade);
            }
            catch (Exception erro) when (erro is HttpRequestException or OperationCanceledException)
            {
                cores = guardado.Cores ?? new();
                ate = DateTime.UtcNow.Add(ValidadeDaFalha);
            }
            _guardados[raiz] = (ate, cores);
            return new Visual(raiz, cores);
        }

        private static string Completa(string cor) =>
            "#" + (cor.Length == 3 ? string.Concat(cor.Select(x => new string(x, 2))) : cor).ToLowerInvariant();
    }

    public class Visual
    {
        private readonly Dictionary<string, string> _cores;

        public Visual(string? raiz, Dictionary<string, string> cores)
        {
            _cores = cores;
            Logo = raiz == null ? null : raiz + "/images/logomenu.png";
            Icone = raiz == null ? null : raiz + "/images/favicon.png";
        }

        public string? Logo { get; }
        public string? Icone { get; }

        /// <summary>Variáveis de cor para o layout.css. O texto sobre cada cor é claro ou escuro, o que der leitura.</summary>
        public IHtmlContent Variaveis()
        {
            var padrao = _cores.GetValueOrDefault("padrao", "#0074ff");
            var escura = _cores.GetValueOrDefault("padrao_dark", "#15539c");
            var receita = _cores.GetValueOrDefault("receita", "#198754");
            const string perigo = "#d13438";

            // Cor para texto e link sobre fundo branco: a primeira da marca que dá leitura.
            var texto = new[] { padrao, escura }.FirstOrDefault(x => Contraste(x, "#ffffff") >= 4.5) ?? "#212529";

            return new HtmlString(string.Join(" ",
                $"--padrao: {padrao};", $"--padrao_rgb: {Rgb(padrao)};", $"--padrao_letra: {LetraSobre(padrao)};",
                $"--padrao_forte: {Escurecer(padrao)};",
                $"--receita: {receita};", $"--receita_rgb: {Rgb(receita)};", $"--receita_letra: {LetraSobre(receita)};",
                $"--receita_forte: {Escurecer(receita)};",
                $"--perigo: {perigo};", $"--perigo_forte: {Escurecer(perigo)};",
                $"--texto_marca: {texto};", $"--texto_marca_rgb: {Rgb(texto)};"));
        }

        private static int[] Partes(string cor) =>
            new[] { 1, 3, 5 }.Select(x => int.Parse(cor.AsSpan(x, 2), NumberStyles.HexNumber)).ToArray();

        private static string Rgb(string cor) => string.Join(", ", Partes(cor));

        private static string Escurecer(string cor) =>
            "#" + string.Concat(Partes(cor).Select(x => ((int)(x * 0.82)).ToString("x2")));

        private static string LetraSobre(string cor) =>
            Contraste(cor, "#ffffff") >= 3 ? "#ffffff" : "#212529";

        private static double Contraste(string a, string b)
        {
            double x = Luz(a), y = Luz(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        private static double Luz(string cor)
        {
            var p = Partes(cor).Select(x => x / 255.0).Select(x => x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4)).ToArray();
            return 0.2126 * p[0] + 0.7152 * p[1] + 0.0722 * p[2];
        }
    }
}
