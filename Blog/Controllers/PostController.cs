using AspNetCoreHero.ToastNotification.Abstractions;
using Blog.Data;
using Blog.Models;
using Blog.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using System.Security.Claims;

namespace Blog.Controllers
{
    public class PostController : Controller
    {
        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private const long MaxThumbnailSizeBytes = 2 * 1024 * 1024; // 2 MB

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly INotyfService _notification;
        private readonly IStringLocalizer<PostController> _localizer;

        public PostController(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            INotyfService notification,
            IStringLocalizer<PostController> localizer)
        {
            _context = context;
            _environment = environment;
            _notification = notification;
            _localizer = localizer;
        }

        // GET: Post/Create
        [Authorize]
        public async Task<IActionResult> Create()
        {
            var categories = await _context.Categories.AsNoTracking().ToListAsync();

            if (!categories.Any())
            {
                _notification.Warning(_localizer["PleaseCreateCategories"]);
                return RedirectToAction("Index", "Category", new { area = "Admin" });
            }

            ViewBag.Categories = new SelectList(categories, "Id", "Name");
            return View();
        }

        // POST: Post/Create
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("TitleAr,TitleEn,ShortDescriptionAr,ShortDescriptionEn,DescriptionAr,DescriptionEn,CategoryId")] Post post,
            IFormFile? thumbnail)
        {
            if (ModelState.IsValid && !string.IsNullOrWhiteSpace(post.TitleEn) && !string.IsNullOrWhiteSpace(post.TitleAr))
            {
                if (thumbnail != null)
                {
                    var (savedUrl, errorMessage) = await TrySaveThumbnailAsync(thumbnail);
                    if (errorMessage != null)
                    {
                        ModelState.AddModelError("thumbnail", errorMessage);
                        _notification.Error(errorMessage);
                        await PopulateCategoriesAsync(post.CategoryId);
                        return View(post);
                    }

                    post.ThumbnailUrl = savedUrl;
                }

                post.CreateDate = DateTime.UtcNow;
                post.Slug = await GenerateUniqueSlugAsync(post.TitleEn);
                post.ApplicationUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                _context.Add(post);
                await _context.SaveChangesAsync();

                _notification.Success(_localizer["PostCreatedSuccessfully"]);
                return RedirectToAction("Detail", new { slug = post.Slug });
            }

            await PopulateCategoriesAsync(post.CategoryId);
            return View(post);
        }

        // GET: Post/Detail/slug
        public async Task<IActionResult> Detail(string slug)
        {
            if (string.IsNullOrEmpty(slug))
            {
                _notification.Error(_localizer["PostNotFound"]);
                return RedirectToAction("Index", "Home");
            }

            var post = await _context.Posts
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Slug == slug);

            if (post == null)
            {
                _notification.Error(_localizer["PostNotFound"]);
                return RedirectToAction("Index", "Home");
            }

            return View(post);
        }

        // GET: Post/Edit/5
        [Authorize]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.Posts
                .AsNoTracking()
                .Include(p => p.Category)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null || post.ApplicationUserId != User.FindFirstValue(ClaimTypes.NameIdentifier))
            {
                return NotFound();
            }

            var editVM = new EditPostVM
            {
                Id = post.Id,
                TitleAr = post.TitleAr,
                TitleEn = post.TitleEn,
                ShortDescriptionAr = post.ShortDescriptionAr,
                ShortDescriptionEn = post.ShortDescriptionEn,
                DescriptionAr = post.DescriptionAr,
                DescriptionEn = post.DescriptionEn,
                CategoryId = post.CategoryId,
                ThumbnailUrl = post.ThumbnailUrl
            };

            await PopulateCategoriesAsync(post.CategoryId);
            return View(editVM);
        }

        // POST: Post/Edit/5
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditPostVM model, IFormFile? thumbnail)
        {
            if (ModelState.IsValid)
            {
                var post = await _context.Posts.FindAsync(model.Id);
                if (post == null || post.ApplicationUserId != User.FindFirstValue(ClaimTypes.NameIdentifier))
                {
                    return NotFound();
                }

                if (thumbnail != null)
                {
                    var (savedUrl, errorMessage) = await TrySaveThumbnailAsync(thumbnail);
                    if (errorMessage != null)
                    {
                        ModelState.AddModelError("thumbnail", errorMessage);
                        _notification.Error(errorMessage);
                        await PopulateCategoriesAsync(model.CategoryId);
                        return View(model);
                    }

                    DeleteThumbnailIfExists(post.ThumbnailUrl);
                    post.ThumbnailUrl = savedUrl;
                }

                post.TitleAr = model.TitleAr ?? string.Empty;
                post.TitleEn = model.TitleEn ?? string.Empty;
                post.ShortDescriptionAr = model.ShortDescriptionAr ?? string.Empty;
                post.ShortDescriptionEn = model.ShortDescriptionEn ?? string.Empty;
                post.DescriptionAr = model.DescriptionAr ?? string.Empty;
                post.DescriptionEn = model.DescriptionEn ?? string.Empty;
                post.CategoryId = model.CategoryId;
                post.Slug = await GenerateUniqueSlugAsync(model.TitleEn, excludePostId: post.Id);

                await _context.SaveChangesAsync();
                _notification.Success(_localizer["PostUpdatedSuccessfully"]);
                return RedirectToAction("Detail", new { slug = post.Slug });
            }

            await PopulateCategoriesAsync(model.CategoryId);
            return View(model);
        }

        private async Task PopulateCategoriesAsync(int? selectedCategoryId = null)
        {
            var categories = await _context.Categories.AsNoTracking().ToListAsync();
            ViewBag.Categories = new SelectList(categories, "Id", "Name", selectedCategoryId);
        }

        private async Task<(string? Url, string? ErrorMessage)> TrySaveThumbnailAsync(IFormFile thumbnail)
        {
            if (thumbnail.Length == 0)
                return (null, "Uploaded file is empty.");

            if (thumbnail.Length > MaxThumbnailSizeBytes)
                return (null, "Thumbnail image must be 2 MB or smaller.");

            var extension = Path.GetExtension(thumbnail.FileName);
            if (string.IsNullOrEmpty(extension) || !AllowedImageExtensions.Contains(extension))
                return (null, "Only .jpg, .jpeg, .png, and .webp image files are allowed.");

            var uploadsFolder = Path.Combine(_environment.WebRootPath, "images", "blog");
            Directory.CreateDirectory(uploadsFolder);

            var safeFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
            var filePath = Path.Combine(uploadsFolder, safeFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await thumbnail.CopyToAsync(fileStream);
            }

            return ($"/images/blog/{safeFileName}", null);
        }

        private void DeleteThumbnailIfExists(string? thumbnailUrl)
        {
            if (string.IsNullOrWhiteSpace(thumbnailUrl))
                return;

            var fileName = Path.GetFileName(thumbnailUrl);
            var safePath = Path.Combine(_environment.WebRootPath, "images", "blog", fileName);
            if (System.IO.File.Exists(safePath))
            {
                System.IO.File.Delete(safePath);
            }
        }

        private async Task<string> GenerateUniqueSlugAsync(string? title, int? excludePostId = null)
        {
            var baseSlug = GenerateSlug(title);
            if (string.IsNullOrEmpty(baseSlug))
                baseSlug = $"post-{Guid.NewGuid():N}"[..13];

            var candidate = baseSlug;
            var suffix = 1;

            while (await _context.Posts.AnyAsync(p => p.Slug == candidate && (!excludePostId.HasValue || p.Id != excludePostId.Value)))
            {
                candidate = $"{baseSlug}-{suffix}";
                suffix++;
            }

            return candidate;
        }

        private static string GenerateSlug(string? title)
        {
            if (string.IsNullOrEmpty(title))
                return string.Empty;

            string slug = title.ToLowerInvariant()
                .Replace(" ", "-")
                .Replace("&", "and")
                .Replace("'", "")
                .Replace("\"", "")
                .Replace("?", "")
                .Replace("!", "")
                .Replace(":", "")
                .Replace(";", "")
                .Replace("/", "-")
                .Replace("\\", "-");

            while (slug.Contains("--"))
            {
                slug = slug.Replace("--", "-");
            }

            return slug.Trim('-');
        }
    }
}
