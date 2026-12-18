namespace NekiPlus.Core.Updates;

public sealed class UpdateInstaller
{
    private const int CopyBufferBytes = 81920;

    private readonly HttpClient http;
    private readonly string exePath;

    public UpdateInstaller(HttpClient http, string exePath)
    {
        this.http = http;
        this.exePath = exePath;
    }

    public string DownloadPath => Path.ChangeExtension(exePath, ".new.exe");

    public string OldCopyPath => OldCopyOf(exePath);

    public static void RemoveOldCopy(string exePath)
    {
        string oldCopy = OldCopyOf(exePath);
        try
        {
            File.Delete(oldCopy);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Still locked while the previous launcher is closing; the next start removes it.
        }
    }

    public async Task InstallAsync(AvailableUpdate update, IProgress<float> progress, CancellationToken cancel)
    {
        try
        {
            await DownloadAsync(update.DownloadUrl, progress, cancel);
            SwapIn();
        }
        finally
        {
            File.Delete(DownloadPath);
        }
    }

    private async Task DownloadAsync(Uri url, IProgress<float> progress, CancellationToken cancel)
    {
        using HttpResponseMessage response =
            await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        long? totalBytes = response.Content.Headers.ContentLength;

        await using Stream source = await response.Content.ReadAsStreamAsync(cancel);
        await using (FileStream target = File.Create(DownloadPath))
        {
            long copiedBytes = await CopyAsync(source, target, totalBytes, progress, cancel);
            if (copiedBytes == 0 || (totalBytes != null && copiedBytes != totalBytes))
            {
                throw new IOException("The download was cut short");
            }
        }
    }

    private static async Task<long> CopyAsync(
        Stream source, Stream target, long? totalBytes, IProgress<float> progress, CancellationToken cancel)
    {
        byte[] buffer = new byte[CopyBufferBytes];
        long copiedBytes = 0;
        int read;
        while ((read = await source.ReadAsync(buffer, cancel)) > 0)
        {
            await target.WriteAsync(buffer.AsMemory(0, read), cancel);
            copiedBytes += read;
            if (totalBytes > 0)
            {
                progress.Report((float)copiedBytes / totalBytes.Value);
            }
        }
        return copiedBytes;
    }

    private void SwapIn()
    {
        File.Delete(OldCopyPath);
        File.Move(exePath, OldCopyPath);
        try
        {
            File.Move(DownloadPath, exePath);
        }
        catch
        {
            File.Move(OldCopyPath, exePath);
            throw;
        }
    }

    private static string OldCopyOf(string exePath)
    {
        return Path.ChangeExtension(exePath, ".old.exe");
    }
}
