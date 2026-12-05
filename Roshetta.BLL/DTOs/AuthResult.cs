namespace Roshetta.BLL.DTOs
{
    public class AuthResult
    {
        public bool Succeeded { get; private set; }
        public string? Error { get; private set; }
        public AuthUserDto? User { get; private set; }

        public static AuthResult Ok(AuthUserDto user) =>
            new() { Succeeded = true, User = user };

        public static AuthResult Fail(string error) =>
            new() { Succeeded = false, Error = error };
    }
}

