using FluentFTP;
using System.Net;
using System.IO;
using Microsoft.Extensions.Configuration;
using System;
using Microsoft.Extensions.Logging;
namespace APQPDashboard.Services
{
    public class FtpService : IFtpService
    {
        private readonly string _ftpHost;
        private readonly string _basePath;
        private readonly string _ftpUsername;
        private readonly string _ftpPassword;
        private readonly ILogger<FtpService> _logger;
        public FtpService(IConfiguration configuration, ILogger<FtpService> logger)
        {
            _logger = logger;
            string ftpServerSetting = configuration.GetValue<string>("FtpSettings:Server");
            _ftpHost = new Uri(ftpServerSetting).Host;
            _basePath = configuration.GetValue<string>("FtpSettings:BasePath")?.TrimEnd('/') ?? "/AD/APQP";
            _ftpUsername = configuration.GetValue<string>("FtpSettings:Username");
            _ftpPassword = configuration.GetValue<string>("FtpSettings:Password");
        }
        private AsyncFtpClient CreateClient()
        {
            var client = new AsyncFtpClient(_ftpHost);
            if (!string.IsNullOrEmpty(_ftpUsername) || !string.IsNullOrEmpty(_ftpPassword))
            {
                client.Credentials = new NetworkCredential(_ftpUsername, _ftpPassword);
                _logger.LogInformation("Using configured FTP credentials for {Host}.", _ftpHost);
            }
            else
            {
                _logger.LogInformation("Attempting anonymous FTP login for {Host}.", _ftpHost);
            }
            client.Config.RetryAttempts = 2;
            client.Config.DataConnectionType = FtpDataConnectionType.AutoPassive;
            return client;
        }
        public async Task UploadFileToPathAsync(IFormFile file, string remoteDirectory, string remoteFileName)
        {
            string ftpPath = $"{_basePath}/{remoteDirectory}".Replace("//", "/");
            string remoteFile = $"{ftpPath}/{remoteFileName}".Replace("//", "/");
            using (var client = CreateClient())
            {
                try
                {
                    await client.Connect();
                    await client.CreateDirectory(ftpPath, true);
                    using (var stream = file.OpenReadStream())
                    {
                        await client.UploadStream(stream, remoteFile, FtpRemoteExists.Overwrite, true);
                    }
                    await client.Disconnect();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "FTP Upload Failed to {RemotePath}. Host: {Host}", remoteFile, _ftpHost);
                    throw new Exception($"Error while uploading the file to the server: {ex.Message}", ex);
                }
            }
        }
        public async Task<string> UploadFileAsync(IFormFile file, string customerName, string osiePn, string phaseName, string sectionName)
        {
            string safeCustomer = Path.GetInvalidFileNameChars().Aggregate(customerName, (current, c) => current.Replace(c.ToString(), "_"));
            string safeOsiePn = Path.GetInvalidFileNameChars().Aggregate(osiePn, (current, c) => current.Replace(c.ToString(), "_"));
            string safePhase = Path.GetInvalidFileNameChars().Aggregate(phaseName, (current, c) => current.Replace(c.ToString(), "_"));
            string safeSection = Path.GetInvalidFileNameChars().Aggregate(sectionName, (current, c) => current.Replace(c.ToString(), "_"));
            string ftpPath = $"{_basePath}/{safeCustomer}/{safeOsiePn}/{safePhase}/{safeSection}".Replace("//", "/");
            string remoteFile = $"{ftpPath}/{file.FileName}".Replace("//", "/");
            using (var client = CreateClient())
            {
                try
                {
                    await client.Connect();
                    await client.CreateDirectory(ftpPath, true);
                    using (var stream = file.OpenReadStream())
                    {
                        await client.UploadStream(stream, remoteFile, FtpRemoteExists.Overwrite, true);
                    }
                    await client.Disconnect();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "FTP Upload Failed to {RemotePath}. Host: {Host}", remoteFile, _ftpHost);
                    throw new Exception($"Error while uploading the file to the server: {ex.Message}", ex);
                }
            }
            return remoteFile;
        }
        public async Task<byte[]> DownloadFileAsync(string fullRemotePath)
        {
            using (var ms = new MemoryStream())
            {
                using (var client = new AsyncFtpClient(_ftpHost))
                {
                    await client.Connect();
                    if (await client.FileExists(fullRemotePath))
                    {
                        await client.DownloadStream(ms, fullRemotePath);
                        await client.Disconnect();
                        return ms.ToArray();
                    }
                    else
                    {
                        await client.Disconnect();
                        throw new FileNotFoundException("File tidak ditemukan di server FTP.", fullRemotePath);
                    }
                }
            }
        }
        public async Task DeleteFileAsync(string fullRemotePath)
        {
            using (var client = new AsyncFtpClient(_ftpHost))
            {
                await client.Connect();
                if (await client.FileExists(fullRemotePath))
                {
                    await client.DeleteFile(fullRemotePath);
                }
                await client.Disconnect();
            }
        }
    }
}
