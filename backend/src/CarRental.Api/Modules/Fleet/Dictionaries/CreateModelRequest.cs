namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Body of <c>POST /api/admin/fleet/models</c>: make and display name.
/// </summary>
/// <param name="MakeId">Id of an existing make.</param>
/// <param name="Name">Display name; trimmed before save; unique within the make, case-insensitively.</param>
internal sealed record CreateModelRequest(long? MakeId, string Name);
