using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Cars;

/// <summary>
/// Database failures a valid car create/update/photo request can still hit.
/// </summary>
internal static class CarSaveErrors
{
    public const string ModelIdField = "modelId";

    public const string CategoryIdField = "categoryId";

    public const string EquipmentIdsField = "equipmentIds";

    public const string PhotoFileField = "file";

    /// <summary>
    /// A registration number taken by a concurrent request (or by another car), a lookup row deleted after it was
    /// checked, reservations that pin the category and transmission of the car (composite foreign key from
    /// <c>reservations</c>) and a concurrent change of the same car.
    /// </summary>
    public static readonly DatabaseErrorMap Map = new DatabaseErrorMap()
        .OnConstraint("ix_cars_registration_number", Errors.Fleet.DuplicateRegistration)
        .OnConstraint("fk_cars_models_model_id", Errors.Fleet.UnknownModel.AtField(ModelIdField))
        .OnConstraint("fk_cars_categories_category_id", Errors.Fleet.UnknownCategory.AtField(CategoryIdField))
        .OnConstraint(
            "fk_car_equipment_equipment_equipment_id",
            Errors.Fleet.UnknownEquipment.AtField(EquipmentIdsField))
        .OnConstraint("fk_reservations_cars_car_category_transmission", Errors.Fleet.CarHasReservations)
        .OnConcurrencyConflict(Errors.Fleet.ConcurrentModification);
}
