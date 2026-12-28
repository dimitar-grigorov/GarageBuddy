namespace GarageBuddy.Web.Setup;

/// <param name="Url">Where the garage is from now on.</param>
/// <param name="IsHere">False when the browser is at another address now, for example past a proxy with https.</param>
public sealed record SetupDoneViewModel(string Url, bool IsHere);
