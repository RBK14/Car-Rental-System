namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// Fleet dictionary endpoints: read-only lookups for the car form (staff) and create/rename for administrators.
/// Each mapping method is called on a route group that already requires its authorization policy.
/// </summary>
internal static class LookupEndpoints
{
    /// <summary>
    /// Makes, models and equipment of the car form. The lists are short, so they are returned whole, in alphabetical
    /// order.
    /// </summary>
    public static RouteGroupBuilder MapFleetLookupEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListMakes.Map(group);
        ListModels.Map(group);
        ListEquipment.Map(group);

        return group;
    }

    /// <summary>
    /// Create and rename of makes, models and equipment. Lists stay on the staff routes; the Admin role can call them.
    /// </summary>
    public static RouteGroupBuilder MapFleetLookupAdminEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        CreateMake.Map(group);
        RenameMake.Map(group);
        CreateModel.Map(group);
        RenameModel.Map(group);
        CreateEquipment.Map(group);
        RenameEquipment.Map(group);

        return group;
    }
}
