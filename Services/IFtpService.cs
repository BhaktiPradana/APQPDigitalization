using System.Net;
using System.IO;

namespace APQPDashboard.Services
{
    public interface IFtpService
    {
        Task UploadFileToPathAsync(IFormFile file, string remoteDirectory, string remoteFileName);
        Task<string> UploadFileAsync(IFormFile file, string customerName, string osiePn, string phaseName, string sectionName);
        Task<byte[]> DownloadFileAsync(string fullRemotePath);
        Task DeleteFileAsync(string fullRemotePath);
    }
}
