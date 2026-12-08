using System.Text.RegularExpressions;
using Rosetta.DAL.Data.Contexts;
using Rosetta.DAL.Entites.Catalog;

namespace Roshetta.PL.Services
{
    public static class ProductImageLinker
    {
        private static readonly string[] Extensions = { ".jpg", ".jpeg", ".png", ".webp" };

        // Sets Product.ImageUrl for products that have none.
        // Looks for <SKU>.<ext> first, then <brand-name-slug>.<ext> (e.g. "Brufen 400" -> brufen-400.jpg)
        public static void Link(RoshettaDbContext db, string webRootPath)
        {
            var folder = Path.Combine(webRootPath, "images", "medicines");
            if (!Directory.Exists(folder)) return;

            var products = db.Set<Product>()
                .Where(p => p.ImageUrl == null || p.ImageUrl == "")
                .ToList();

            var changed = false;
            foreach (var p in products)
            {
                var names = new List<string>();
                if (!string.IsNullOrWhiteSpace(p.SKU)) names.Add(p.SKU!);

                var slug = Slug(p.BrandNameEn);
                if (slug.Length > 0) names.Add(slug);

                var file = FindFile(folder, names);
                if (file != null)
                {
                    p.ImageUrl = "/images/medicines/" + file;
                    changed = true;
                }
            }

            if (changed) db.SaveChanges();
        }

        private static string? FindFile(string folder, IEnumerable<string> names)
        {
            foreach (var name in names)
            {
                foreach (var ext in Extensions)
                {
                    var file = name + ext;
                    if (File.Exists(Path.Combine(folder, file))) return file;
                }
            }
            return null;
        }

        private static string Slug(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            return Regex.Replace(s.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        }
    }
}