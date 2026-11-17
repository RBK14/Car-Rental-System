namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// Read-only lookups for the car form: makes, models and equipment. Mapped into the staff route group, whose policy
/// authorizes every endpoint here. The lists are short, so they are returned whole, in alphabetical order.
/// </summary>
internal static class LookupEndpoints
{
    public static RouteGroupBuilder MapFleetLookupEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListMakes.Map(group);
        ListModels.Map(group);
        ListEquipment.Map(group);

        return group;
    }
}
