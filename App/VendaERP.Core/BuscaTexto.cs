using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace VendaERP.Core
{
    /// <summary>
    /// Busca por texto digitado pelo usuário. Ignora acento e maiúscula ("jose" acha "José da Silva") e acha
    /// CPF, CNPJ, telefone, placa e número de série com ou sem pontuação ("ms77" acha "MS/77").
    /// </summary>
    public static class BuscaTexto
    {
        private const int TamanhoMaximo = 100;
        private const int MinimoDoCodigo = 3;

        private static readonly Dictionary<char, string> Variantes = new()
        {
            ['a'] = "[aáàâãäAÁÀÂÃÄ]",
            ['e'] = "[eéèêëEÉÈÊË]",
            ['i'] = "[iíìîïIÍÌÎÏ]",
            ['o'] = "[oóòôõöOÓÒÔÕÖ]",
            ['u'] = "[uúùûüUÚÙÛÜ]",
            ['c'] = "[cçCÇ]",
            ['n'] = "[nñNÑ]"
        };

        /// <summary>
        /// Filtro que procura o termo em qualquer um dos campos. Termo vazio não filtra nada.
        /// <code>BuscaTexto.Filtro&lt;DtoPessoa&gt;(busca, x => x.NomeFantasia, x => x.RazaoSocial, x => x.CNPJ_CPF)</code>
        /// </summary>
        public static FilterDefinition<T> Filtro<T>(string? termo, params Expression<Func<T, object>>[] campos)
        {
            var f = Builders<T>.Filter;
            termo = Limpar(termo);
            if (termo.Length == 0 || campos.Length == 0)
                return f.Empty;

            var texto = SemAcento(termo);
            var opcoes = campos.Select(campo => f.Regex(campo, texto)).ToList();

            // Documento, telefone, placa e número de série: a pontuação do cadastro não precisa ser digitada.
            var codigo = termo.Where(char.IsAsciiLetterOrDigit).ToArray();
            if (codigo.Length >= MinimoDoCodigo && codigo.Any(char.IsAsciiDigit))
            {
                var semPontuacao = new BsonRegularExpression(string.Join(@"[\W_]*", codigo), "i");
                opcoes.AddRange(campos.Select(campo => f.Regex(campo, semPontuacao)));
            }

            return f.Or(opcoes);
        }

        /// <summary>Expressão que acha o termo em qualquer parte do texto, sem diferenciar acento nem maiúscula.</summary>
        public static BsonRegularExpression SemAcento(string? termo)
        {
            var expressao = new StringBuilder();
            foreach (var letra in Limpar(termo).Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(letra) == UnicodeCategory.NonSpacingMark)
                    continue;

                expressao.Append(Variantes.TryGetValue(char.ToLowerInvariant(letra), out var variantes)
                    ? variantes
                    : Regex.Escape(letra.ToString()));
            }
            return new BsonRegularExpression(expressao.ToString(), "i");
        }

        private static string Limpar(string? termo)
        {
            termo = Regex.Replace(termo ?? string.Empty, @"\s+", " ").Trim();
            return termo.Length > TamanhoMaximo ? termo.Substring(0, TamanhoMaximo).Trim() : termo;
        }
    }
}
