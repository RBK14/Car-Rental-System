namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Fleet dictionary endpoints: read-only dictionaries for the car form (staff) and create, rename and delete for
/// administrators. Each mapping method is called on a route group that already requires its authorization policy.
/// </summary>
internal static class DictionaryEndpoints
{
    /// <summary>
    /// Makes, models and equipment of the car form. The lists are short, so they are returned whole, in alphabetical
    /// order.
    /// </summary>
    public static RouteGroupBuilder MapFleetDictionaryEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListMakes.Map(group);
        ListModels.Map(group);
        ListEquipment.Map(group);

        return group;
    }

    /// <summary>
    /// Create, rename and delete of makes, models and equipment. Lists stay on the staff routes; the Admin role can
    /// call them.
    /// </summary>
    public static RouteGroupBuilder MapFleetDictionaryAdminEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        CreateMake.Map(group);
        RenameMake.Map(group);
        DeleteMake.Map(group);
        CreateModel.Map(group);
        RenameModel.Map(group);
        DeleteModel.Map(group);
        CreateEquipment.Map(group);
        RenameEquipment.Map(group);
        DeleteEquipment.Map(group);

        return group;
    }
}
