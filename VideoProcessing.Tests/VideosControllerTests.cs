using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using VideoProcessing.API.Controllers;
using VideoProcessing.API.Services;

namespace VideoProcessing.Tests
{
    public class VideosControllerTests
    {
        private readonly Mock<IQueueService> _queueServiceMock;
        private readonly Mock<ILogger<VideosController>> _loggerMock;
        private readonly VideosController _controller;

        public VideosControllerTests()
        {
            _queueServiceMock = new Mock<IQueueService>();
            _loggerMock = new Mock<ILogger<VideosController>>();
            _controller = new VideosController(_queueServiceMock.Object, _loggerMock.Object);
        }

        private static IFormFile CreateFakeFile(string fileName, string content = "fake video content")
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            var stream = new MemoryStream(bytes);
            return new FormFile(stream, 0, bytes.Length, "file", fileName);
        }

        [Fact]
        public async Task UploadVideo_WhenFileIsNull_ReturnsBadRequest()
        {
            var result = await _controller.UploadVideo(null, CancellationToken.None);

            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("Lütfen geçerli bir video dosyası yükleyin.", badRequest.Value);
            _queueServiceMock.Verify(q => q.SendToQueueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UploadVideo_WhenFileIsEmpty_ReturnsBadRequest()
        {
            var file = CreateFakeFile("test.mp4", "");

            var result = await _controller.UploadVideo(file, CancellationToken.None);

            Assert.IsType<BadRequestObjectResult>(result);
            _queueServiceMock.Verify(q => q.SendToQueueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UploadVideo_WhenExtensionIsInvalid_ReturnsBadRequest()
        {
            var file = CreateFakeFile("malware.exe");

            var result = await _controller.UploadVideo(file, CancellationToken.None);

            Assert.IsType<BadRequestObjectResult>(result);
            _queueServiceMock.Verify(q => q.SendToQueueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task UploadVideo_WhenValidVideo_SavesAndSendsToQueue_ReturnsOk()
        {
            var file = CreateFakeFile("sample.mp4");
            string? capturedPath = null;

            _queueServiceMock
                .Setup(q => q.SendToQueueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((path, _) => capturedPath = path)
                .Returns(Task.CompletedTask);

            try
            {
                var result = await _controller.UploadVideo(file, CancellationToken.None);

                Assert.IsType<OkObjectResult>(result);
                Assert.NotNull(capturedPath);
                Assert.True(File.Exists(capturedPath));
                Assert.EndsWith(".mp4", capturedPath);
                _queueServiceMock.Verify(q => q.SendToQueueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
            }
            finally
            {
                if (capturedPath != null && File.Exists(capturedPath))
                {
                    File.Delete(capturedPath);
                }
            }
        }

        [Fact]
        public async Task UploadVideo_WhenQueueThrows_DeletesFileAndReturns500()
        {
            var file = CreateFakeFile("sample.mp4");
            string? capturedPath = null;

            _queueServiceMock
                .Setup(q => q.SendToQueueAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((path, _) => capturedPath = path)
                .ThrowsAsync(new InvalidOperationException("RabbitMQ down"));

            var result = await _controller.UploadVideo(file, CancellationToken.None);

            var statusResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(500, statusResult.StatusCode);
            Assert.NotNull(capturedPath);
            Assert.False(File.Exists(capturedPath));
        }
    }
}