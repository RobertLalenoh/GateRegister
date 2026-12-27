namespace GateRegister;

// Views and controllers ask for IStringLocalizer<SharedResource>; the type name tells
// ASP.NET Core which .resx file to read: Resources/SharedResource.{culture}.resx.
/// <summary>
/// Marker class for the shared translations in Resources/SharedResource.id.resx.
/// The English text itself is the key, so English needs no resource file and
/// a missing Indonesian translation falls back to English.
/// </summary>
public class SharedResource
{
}
