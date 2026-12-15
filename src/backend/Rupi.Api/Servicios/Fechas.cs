using FluentValidation;

namespace Rupi.Api.Servicios;

/// <summary>Rango de fechas aceptado en todo el sistema (D12, Estimado): del 01/01/2000 al 31/12/2100. Es el mismo rango del
/// calendario de las pantallas, y evita años de 6 dígitos y desbordes al sumar días.</summary>
public static class Fechas
{
    public static readonly DateOnly Minima = new(2000, 1, 1);
    public static readonly DateOnly Maxima = new(2100, 12, 31);
    public const int MaximoDiasDeConsulta = 366;

    public static bool EnRango(DateOnly f) => f >= Minima && f <= Maxima;

    /// <summary>La fecha (si viene) debe estar entre 2000 y 2100. El mensaje lleva el nombre del campo, p. ej. "La fecha de ingreso".</summary>
    public static IRuleBuilderOptions<T, DateOnly?> EnRangoDeFechas<T>(this IRuleBuilder<T, DateOnly?> regla, string nombre)
        => regla.Must(f => f is null || EnRango(f.Value)).WithMessage($"{nombre} debe estar entre el 01/01/2000 y el 31/12/2100");
}
