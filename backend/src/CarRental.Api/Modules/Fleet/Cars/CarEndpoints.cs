namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Fleet management for staff: a filterable car list with its summary tiles, car details, adding and editing cars and changing their status.
/// Mapped into the staff route group, whose policy authorizes every endpoint here.
/// </summary>
internal static class CarEndpoints
{
    public static RouteGroupBuilder MapCarEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListCars.Map(group);
        GetFleetSummary.Map(group);
        GetCar.Map(group);
        CreateCar.Map(group);
        UpdateCar.Map(group);
        ChangeCarStatus.Map(group);
        UploadCarPhoto.Map(group);

        return group;
    }
}
