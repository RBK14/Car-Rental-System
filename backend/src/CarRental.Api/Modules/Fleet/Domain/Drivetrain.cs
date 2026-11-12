namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Car drivetrain (column <c>drivetrain</c>). Not named <c>DriveType</c> to avoid a clash with <see cref="System.IO.DriveType"/>.
/// </summary>
internal enum Drivetrain
{
    Fwd,
    Rwd,
    Awd,
}
