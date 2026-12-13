namespace BowlingClub.Api.Dtos;

public class UpdateProfileRequest
{
    public string Name { get; set; } = "";             // пусто: имя не меняем
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";      // пусто: пароль не меняем
}