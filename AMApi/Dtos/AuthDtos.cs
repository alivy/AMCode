namespace AMApi.Dtos;

public record LoginRequest(string Username, string Password);
public record LoginResponse(string Token, int UserId, string Username, string Role);
public record MeResponse(int Id, string Username, string Role, DateTime CreatedAt);
