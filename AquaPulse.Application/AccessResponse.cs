namespace AquaPulse.Application;

public sealed record AccessResponse(AccessResult Result, DirectoryView? Directory = null, string? Token = null);
