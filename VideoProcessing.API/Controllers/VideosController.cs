using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using VideoProcessing.API.Services;

namespace VideoProcessing.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VideosController : ControllerBase
    {
        private const long MaxFileSizeBytes = 524288000; // 500 MB
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".mp4", ".mov", ".mkv", ".avi", ".webm"
        };

        private readonly IQueueService _queueService;
        private readonly ILogger<VideosController> _logger;

        public VideosController(IQueueService queueService, ILogger<VideosController> logger)
        {
            _queueService = queueService;
            _logger = logger;
        }

        // POST api/videos/upload
        [HttpPost("upload")]
        [RequestSizeLimit(MaxFileSizeBytes)]
        public async Task<IActionResult> UploadVideo(IFormFile? file, CancellationToken cancellationToken)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("Lütfen geçerli bir video dosyası yükleyin.");
            }

            if (file.Length > MaxFileSizeBytes)
            {
                return BadRequest("Dosya boyutu maksimum 500 MB olabilir.");
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                return BadRequest("Desteklenmeyen dosya uzantısı. İzin verilenler: .mp4, .mov, .mkv, .avi, .webm");
            }

            string? filePath = null;

            try
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "UploadedVideos");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = $"{Guid.NewGuid()}{extension.ToLowerInvariant()}";
                filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }

                await _queueService.SendToQueueAsync(filePath, cancellationToken);

                return Ok(new
                {
                    Message = "Video sunucuya başarıyla yüklendi ve işleme kuyruğuna alındı!",
                    FileName = uniqueFileName
                });
            }
            catch (Exception ex)
            {
                if (filePath != null && System.IO.File.Exists(filePath))
                {
                    try
                    {
                        System.IO.File.Delete(filePath);
                    }
                    catch (Exception cleanupEx)
                    {
                        _logger.LogWarning(cleanupEx, "Hata sonrası dosya temizlenemedi: {FilePath}", filePath);
                    }
                }

                _logger.LogError(ex, "Video yükleme sırasında hata oluştu.");
                return StatusCode(500, "Video yüklenirken beklenmeyen bir sunucu hatası oluştu.");
            }
        }
    }
}