using CarRental.Api.SharedKernel.Paging;

namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Validates <see cref="ListFleetCarsQuery"/>: paging and sorting against the fleet list sort fields.
/// </summary>
internal sealed class ListFleetCarsQueryValidator : PageQueryValidator<ListFleetCarsQuery>
{
    public ListFleetCarsQueryValidator()
        : base(ListFleetCars.Sorts)
    {
    }
}
