namespace AMApi.Dtos;

public record PageDefinitionResponse(string Key, string Name, string Icon);
public record UserPermissionsResponse(int UserId, IReadOnlyList<string> PageKeys);
public record GrantPermissionRequest(int UserId, string PageKey);
public record PermissionResponse(int Id, int UserId, string PageKey);
