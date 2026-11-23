using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Unique name collisions and a missing make become Fleet dictionary errors.
/// </summary>
internal static class DictionarySaveErrors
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

    /// <summary>A make that still has models cannot be deleted.</summary>
    public static readonly DatabaseErrorMap MakeInUse = new DatabaseErrorMap()
        .OnConstraint("fk_models_makes_make_id", Errors.Fleet.DictionaryItemInUse);

    /// <summary>A model that is still assigned to a car cannot be deleted.</summary>
    public static readonly DatabaseErrorMap ModelInUse = new DatabaseErrorMap()
        .OnConstraint("fk_cars_models_model_id", Errors.Fleet.DictionaryItemInUse);

    /// <summary>Equipment that is still assigned to a car cannot be deleted.</summary>
    public static readonly DatabaseErrorMap EquipmentInUse = new DatabaseErrorMap()
        .OnConstraint("fk_car_equipment_equipment_equipment_id", Errors.Fleet.DictionaryItemInUse);
}
