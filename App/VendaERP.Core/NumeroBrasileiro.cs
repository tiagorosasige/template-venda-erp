using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VendaERP.Core
{
    /// <summary>
    /// Lê número digitado do jeito brasileiro ("1.234,56", "1234,5", "R$ 10") e também o que o navegador manda
    /// de um campo numérico ("1234.56"). O Program.cs liga isto em todo campo decimal e double dos formulários.
    /// </summary>
    public static class NumeroBrasileiro
    {
        private static readonly CultureInfo Brasil = CultureInfo.GetCultureInfo("pt-BR");

        public static bool Ler(string? texto, out decimal numero)
        {
            texto = Regex.Replace(texto ?? "", @"R\$|\s", "");
            // Vírgula separa os centavos. Só pontos, em grupos de três ("1.234"), são milhar.
            var brasileiro = texto.Contains(',') || Regex.IsMatch(texto, @"^-?\d{1,3}(\.\d{3})+$");
            if (brasileiro && !Regex.IsMatch(texto, @"^-?(\d+|\d{1,3}(\.\d{3})+)?(,\d*)?$"))
            {
                numero = 0;
                return false;
            }
            return decimal.TryParse(texto, NumberStyles.Number, brasileiro ? Brasil : CultureInfo.InvariantCulture, out numero);
        }

        /// <summary>Para mostrar no campo do formulário: 1234,56.</summary>
        public static string ParaCampo(decimal? numero, int casas = 2) => numero?.ToString("F" + casas, Brasil) ?? "";

        /// <summary>Para mostrar na tela: R$ 1.234,56.</summary>
        public static string EmReais(decimal? numero) => numero?.ToString("C", Brasil) ?? "";
    }

    public class NumeroBrasileiroBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext contexto)
        {
            var tipo = contexto.Metadata.UnderlyingOrModelType;
            return tipo == typeof(decimal) || tipo == typeof(double) ? new NumeroBrasileiroBinder() : null;
        }
    }

    public class NumeroBrasileiroBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext contexto)
        {
            var valor = contexto.ValueProvider.GetValue(contexto.ModelName);
            if (valor == ValueProviderResult.None)
                return Task.CompletedTask;

            contexto.ModelState.SetModelValue(contexto.ModelName, valor);
            var texto = valor.FirstValue;
            if (string.IsNullOrWhiteSpace(texto))
            {
                if (contexto.ModelMetadata.IsReferenceOrNullableType)
                    contexto.Result = ModelBindingResult.Success(null);
                else
                    contexto.ModelState.TryAddModelError(contexto.ModelName, "Informe um número.");
                return Task.CompletedTask;
            }

            if (!NumeroBrasileiro.Ler(texto, out var numero))
                contexto.ModelState.TryAddModelError(contexto.ModelName, "Digite um número como 1.234,56.");
            else
                contexto.Result = ModelBindingResult.Success(
                    contexto.ModelMetadata.UnderlyingOrModelType == typeof(double) ? (object)(double)numero : numero);
            return Task.CompletedTask;
        }
    }
}
