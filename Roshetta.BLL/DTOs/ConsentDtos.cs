namespace Roshetta.BLL.DTOs
{
    public class ConsentItemDto
    {
        public string Purpose { get; set; } = string.Empty;   // key stored in DB
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsGranted { get; set; }
        public string? PolicyVersion { get; set; }
        public DateTime? GrantedAt { get; set; }
        public DateTime? WithdrawnAt { get; set; }
    }
}