namespace VideoProcessing.API.Services
{
    public interface IQueueService
    {
        Task SendToQueueAsync(string videoPath, CancellationToken cancellationToken = default);
    }
}