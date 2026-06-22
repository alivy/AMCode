namespace AMApi.Dtos;

public record CreateUserRequest(string Username, string Password, string Role = "User");
public record ResetPasswordRequest(string NewPassword);
public record UserResponse(int Id, string Username, string Role, DateTime CreatedAt);
