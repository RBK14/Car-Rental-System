using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// Unique name collisions and a missing make become Fleet dictionary errors.
/// </summary>
internal static class LookupSaveErrors
{
    public const string MakeIdField = "makeId";

    /// <summary>Unique make name collisions (case-insensitive index <c>ix_makes_name</c>).</summary>
    public static readonly DatabaseErrorMap MakeNameTaken = new DatabaseErrorMap()
        .OnConstraint("ix_makes_name", Errors.Fleet.MakeNameTaken);

    /// <summary>
    /// Unique model name within a make (case-insensitive index <c>ix_models_make_id_name</c>) and a missing make.
    /// </summary>
    public static readonly DatabaseErrorMap ModelSave = new DatabaseErrorMap()
        .OnConstraint("ix_models_make_id_name", Errors.Fleet.ModelNameTaken)
        .OnConstraint("fk_models_makes_make_id", Errors.Fleet.UnknownMake.AtField(MakeIdField));

    /// <summary>Unique equipment name collisions (case-insensitive index <c>ix_equipment_name</c>).</summary>
    public static readonly DatabaseErrorMap EquipmentNameTaken = new DatabaseErrorMap()
        .OnConstraint("ix_equipment_name", Errors.Fleet.EquipmentNameTaken);
}
