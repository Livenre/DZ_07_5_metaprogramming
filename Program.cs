using System;
using System.IO;
using System.Text;
using System.Threading;

class Program
{
    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        string baseDir = Directory.GetParent(Directory.GetCurrentDirectory())!.Parent!.Parent!.FullName;
        string inboxDir = Path.Combine(baseDir, "inbox");
        string processedDir = Path.Combine(baseDir, "processed");

        Directory.CreateDirectory(inboxDir);
        Directory.CreateDirectory(processedDir);

        Console.WriteLine(inboxDir);

        foreach (var file in Directory.GetFiles(inboxDir, "*.csv", SearchOption.TopDirectoryOnly))
            TryProcess(file, processedDir);

        using var watcher = new FileSystemWatcher(inboxDir, "*.csv")
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            IncludeSubdirectories = false,
            EnableRaisingEvents = true
        };

        watcher.Created += (s, e) => TryProcess(e.FullPath, processedDir);
        watcher.Changed += (s, e) => TryProcess(e.FullPath, processedDir);

        Console.WriteLine("Натисни Enter для завершення...");
        Console.ReadLine();
    }

    static void TryProcess(string filePath, string processedDir)
    {
        Thread.Sleep(500);

        if (!File.Exists(filePath)) return;

        if (!string.Equals(Path.GetExtension(filePath), ".csv", StringComparison.OrdinalIgnoreCase))
            return;

        for (int i = 0; i < 5; i++)
        {
            if (IsFileReady(filePath))
                break;

            Thread.Sleep(500);
        }

        if (!IsFileReady(filePath))
        {
            Console.WriteLine($"Файл зайнятий: {Path.GetFileName(filePath)}");
            return;
        }

        try
        {
            string date = DateTime.UtcNow.ToString("yyyyMMdd");
            string newName = $"report-{date}.csv";
            string newPath = Path.Combine(processedDir, newName);

            int idx = 1;
            while (File.Exists(newPath))
            {
                newName = $"report-{date}({idx}).csv";
                newPath = Path.Combine(processedDir, newName);
                idx++;
            }

            File.Move(filePath, newPath);
            Console.WriteLine($"Оброблено: {Path.GetFileName(filePath)} → {newName}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Помилка під час обробки {Path.GetFileName(filePath)}: {ex.Message}");
        }
    }

    static bool IsFileReady(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return stream.Length >= 0;
        }
        catch
        {
            return false;
        }
    }
}
