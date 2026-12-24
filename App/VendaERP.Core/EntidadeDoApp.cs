using MongoDB.Bson;
using MongoDB.Driver;
using VendaERP.Core.Security;

namespace VendaERP.Core
{
    /// <summary>
    /// Base das coleções próprias do app. Guarda quem criou, alterou e excluiu, e a versão que impede uma tela
    /// aberta há algum tempo de gravar por cima do que outra pessoa mudou. Quem preenche é a GravacaoSegura.
    /// </summary>
    public abstract class EntidadeDoApp : Entity
    {
        public int Versao { get; set; }

        public DateTime CriadoEm { get; set; }              // UTC
        public string CriadoPorId { get; set; } = "";
        public string CriadoPorNome { get; set; } = "";

        public DateTime? AlteradoEm { get; set; }           // UTC
        public string AlteradoPorId { get; set; } = "";
        public string AlteradoPorNome { get; set; } = "";

        public bool Excluido { get; set; }
        public DateTime? ExcluidoEm { get; set; }           // UTC
        public string ExcluidoPorId { get; set; } = "";
        public string ExcluidoPorNome { get; set; } = "";
    }

    public static class GravacaoSegura
    {
        public const string UsuarioDesconhecido = "Não identificado";

        /// <summary>Id novo para o campo oculto de um formulário de inclusão. Veja Incluir.</summary>
        public static string NovoId() => ObjectId.GenerateNewId().ToString();

        /// <summary>
        /// Inclui o documento com o Id que o formulário recebeu ao abrir. O mesmo formulário enviado duas vezes
        /// não cria dois documentos: o segundo envio devolve falso e nada é gravado.
        /// </summary>
        public static bool Incluir<T>(this IMongoCollection<T> colecao, T documento, string? idDoFormulario,
            UsuarioDoErp? usuario) where T : EntidadeDoApp
        {
            documento.Id = ObjectId.TryParse(idDoFormulario, out _) ? idDoFormulario! : NovoId();
            documento.Versao = 0;
            documento.CriadoEm = DateTime.UtcNow;
            documento.CriadoPorId = usuario?.Id ?? "";
            documento.CriadoPorNome = usuario?.Nome ?? UsuarioDesconhecido;
            try
            {
                colecao.InsertOne(documento);
                return true;
            }
            catch (MongoWriteException erro) when (erro.WriteError?.Category == ServerErrorCategory.DuplicateKey)
            {
                return false;
            }
        }

        /// <summary>
        /// Altera o documento só se ele ainda estiver na versão que a tela mostrou. Devolve falso quando outra
        /// pessoa o alterou ou excluiu nesse meio-tempo, ou quando a condição não vale mais: nada é gravado.
        /// </summary>
        public static bool AlterarSeNaoMudou<T>(this IMongoCollection<T> colecao, string id, int versao,
            UsuarioDoErp? usuario, UpdateDefinition<T> alteracao, FilterDefinition<T>? condicao = null)
            where T : EntidadeDoApp
        {
            var u = Builders<T>.Update;
            return colecao.UpdateOne(NaVersao(id, versao, condicao), u.Combine(alteracao,
                u.Inc(x => x.Versao, 1),
                u.Set(x => x.AlteradoEm, DateTime.UtcNow),
                u.Set(x => x.AlteradoPorId, usuario?.Id ?? ""),
                u.Set(x => x.AlteradoPorNome, usuario?.Nome ?? UsuarioDesconhecido))).MatchedCount == 1;
        }

        /// <summary>
        /// Tira o documento das telas, se ele ainda estiver na versão que a tela mostrou. Ele continua no banco,
        /// com quem excluiu e quando.
        /// </summary>
        public static bool ExcluirSeNaoMudou<T>(this IMongoCollection<T> colecao, string id, int versao,
            UsuarioDoErp? usuario, FilterDefinition<T>? condicao = null) where T : EntidadeDoApp
        {
            var u = Builders<T>.Update;
            return colecao.UpdateOne(NaVersao(id, versao, condicao), u.Combine(
                u.Inc(x => x.Versao, 1),
                u.Set(x => x.Excluido, true),
                u.Set(x => x.ExcluidoEm, DateTime.UtcNow),
                u.Set(x => x.ExcluidoPorId, usuario?.Id ?? ""),
                u.Set(x => x.ExcluidoPorNome, usuario?.Nome ?? UsuarioDesconhecido))).MatchedCount == 1;
        }

        /// <summary>Filtro que toda consulta do app usa: deixa de fora o que foi excluído.</summary>
        public static FilterDefinition<T> NaoExcluidos<T>() where T : EntidadeDoApp =>
            Builders<T>.Filter.Eq(x => x.Excluido, false);

        private static FilterDefinition<T> NaVersao<T>(string id, int versao, FilterDefinition<T>? condicao)
            where T : EntidadeDoApp
        {
            var f = Builders<T>.Filter;
            var filtro = f.Eq(x => x.Id, id) & f.Eq(x => x.Versao, versao) & NaoExcluidos<T>();
            return condicao == null ? filtro : filtro & condicao;
        }
    }
}
