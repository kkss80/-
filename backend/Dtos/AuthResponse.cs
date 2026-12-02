namespace BowlingClub.Api.Dtos;

public class AuthResponse
{
    public string Token { get; set; } = "";
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
}