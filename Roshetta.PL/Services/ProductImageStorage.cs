namespace Roshetta.PL.Services
{
    public interface IProductImageStorage
    {
        Task<(string? Url, string? Error)> SaveAsync(IFormFile? file);
        void DeleteIfUploaded(string? url);
    }

    public class ProductImageStorage : IProductImageStorage
    {
        private const string UploadsUrl = "/images/medicines/uploads/";
        private const long MaxBytes = 2 * 1024 * 1024;
        private static readonly string[] AllowedExt = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly IWebHostEnvironment _env;

        public ProductImageStorage(IWebHostEnvironment env)
        {
            _env = env;
        }

        public async Task<(string? Url, string? Error)> SaveAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return (null, null);

            if (file.Length > MaxBytes)
                return (null, "Image must be 2 MB or smaller.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExt.Contains(ext))
                return (null, "Only JPG, PNG or WEBP images are allowed.");

            if (!await LooksLikeImageAsync(file, ext))
                return (null, "The file is not a valid image.");

            var folder = Path.Combine(_env.WebRootPath, "images", "medicines", "uploads");
            Directory.CreateDirectory(folder);

            var name = Guid.NewGuid().ToString("N") + ext;
            await using (var stream = File.Create(Path.Combine(folder, name)))
            {
                await file.CopyToAsync(stream);
            }

            return (UploadsUrl + name, null);
        }

        // Only deletes files uploaded through this screen (never the placeholder or SKU-named files)
        public void DeleteIfUploaded(string? url)
        {
            if (string.IsNullOrEmpty(url) || !url.StartsWith(UploadsUrl)) return;

            var path = Path.Combine(_env.WebRootPath, "images", "medicines", "uploads", Path.GetFileName(url));
            if (File.Exists(path)) File.Delete(path);
        }

        private static async Task<bool> LooksLikeImageAsync(IFormFile file, string ext)
        {
            var h = new byte[12];
            await using var s = file.OpenReadStream();
            var read = await s.ReadAtLeastAsync(h, 12, throwOnEndOfStream: false);
            if (read < 12) return false;

            return ext switch
            {
                ".jpg" or ".jpeg" => h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF,
                ".png" => h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47,
                ".webp" => h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46
                        && h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50,
                _ => false
            };
        }
    }
}