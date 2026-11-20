namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// Body of create/rename for makes and equipment, and of rename for models: the display name.
/// </summary>
/// <param name="Name">Display name; trimmed before save; unique case-insensitively.</param>
internal sealed record DictionaryNameRequest(string Name);
