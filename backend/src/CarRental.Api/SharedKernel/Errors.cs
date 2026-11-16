namespace CarRental.Api.SharedKernel;

/// <summary>
/// Catalogue of errors, split per module: each module adds its own nested class in its own file
/// (e.g. <c>Errors.Identity</c>, later <c>Errors.Reservations</c>), so validators and endpoints reuse the same codes.
/// </summary>
internal static partial class Errors;
