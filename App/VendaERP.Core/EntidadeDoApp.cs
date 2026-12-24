using MongoDB.Driver;

namespace VendaERP.Core
{
    /// <summary>
    /// Base das coleções próprias do app. A versão sobe a cada alteração e impede que uma tela aberta há algum
    /// tempo grave por cima do que outra pessoa mudou.
    /// </summary>
    public abstract class EntidadeDoApp : Entity
    {
        public int Versao { get; set; }
    }

    public static class GravacaoSegura
    {
        /// <summary>
        /// Altera o documento só se ele ainda estiver na versão que a tela mostrou. Devolve falso quando outra
        /// pessoa o alterou ou excluiu nesse meio-tempo, ou quando a condição não vale mais: nada é gravado.
        /// </summary>
        public static bool AlterarSeNaoMudou<T>(this IMongoCollection<T> colecao, string id, int versao,
            UpdateDefinition<T> alteracao, FilterDefinition<T>? condicao = null) where T : EntidadeDoApp
        {
            var resultado = colecao.UpdateOne(
                NaVersao(id, versao, condicao),
                Builders<T>.Update.Combine(alteracao, Builders<T>.Update.Inc(x => x.Versao, 1)));
            return resultado.MatchedCount == 1;
        }

        /// <summary>Exclui o documento só se ele ainda estiver na versão que a tela mostrou.</summary>
        public static bool ExcluirSeNaoMudou<T>(this IMongoCollection<T> colecao, string id, int versao,
            FilterDefinition<T>? condicao = null) where T : EntidadeDoApp
        {
            return colecao.DeleteOne(NaVersao(id, versao, condicao)).DeletedCount == 1;
        }

        private static FilterDefinition<T> NaVersao<T>(string id, int versao, FilterDefinition<T>? condicao)
            where T : EntidadeDoApp
        {
            var f = Builders<T>.Filter;
            var filtro = f.Eq(x => x.Id, id) & f.Eq(x => x.Versao, versao);
            return condicao == null ? filtro : filtro & condicao;
        }
    }
}
