namespace VendaERP.Core
{
    /// <summary>
    /// Datas no horário de Brasília. O servidor usa UTC: às 21h no Brasil lá já é o dia seguinte, então
    /// DateTime.Now e DateTime.Today dão o dia errado.
    /// </summary>
    public static class HorarioDeBrasilia
    {
        private static readonly TimeZoneInfo Fuso = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

        /// <summary>O dia de hoje no Brasil, pronto para comparar com um campo gravado por SoODia.</summary>
        public static DateTime Hoje() => SoODia(DeUtc(DateTime.UtcNow));

        /// <summary>Para gravar um dia sem hora (vencimento, retorno): o dia não muda ao ir e voltar do banco.</summary>
        public static DateTime SoODia(DateTime dia) => DateTime.SpecifyKind(dia.Date, DateTimeKind.Utc);

        /// <summary>Para mostrar um momento gravado em UTC (CriadoEm, AlteradoEm).</summary>
        public static DateTime DeUtc(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso);

        /// <summary>O instante em UTC em que o dia começa no Brasil. Para filtrar um campo de momento por período.</summary>
        public static DateTime InicioDoDia(DateTime dia) =>
            TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(dia.Date, DateTimeKind.Unspecified), Fuso);
    }
}
