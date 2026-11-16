namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Body of <c>PUT /api/admin/users/{id}/role</c>: the new role of a staff member or administrator.
/// </summary>
/// <param name="Role"><c>Staff</c> or <c>Admin</c>.</param>
internal sealed record ChangeUserRoleRequest(string Role);
