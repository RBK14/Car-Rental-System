namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// Customer browsing for staff: a searchable list and the details of a customer with their reservations.
/// Mapped into the staff route group, whose policy authorizes every endpoint here. Only accounts with the Customer role
/// are visible, so staff and administrator accounts are not exposed.
/// </summary>
internal static class CustomerEndpoints
{
    public static RouteGroupBuilder MapCustomerEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        ListCustomers.Map(group);
        GetCustomer.Map(group);

        return group;
    }
}
