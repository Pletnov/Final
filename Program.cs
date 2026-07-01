using System.Collections.Concurrent;
using System.Diagnostics;
using Final;

var mutex = new Mutex(false, "Global\\FinalMutex");
CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
ManualResetEventSlim manualResetEventSlim = new ManualResetEventSlim(true);
BlockingCollection<string> fileQueue = new BlockingCollection<string>();
List<string> forbiddenWords = new List<string>();
bool isScanning = false;
int totalFiles = 0;
int processedFiles = 0;
object progressLock = new object();
//================================================================================
if (!mutex.WaitOne(0))
{
    Console.WriteLine("Program is already running");
    return;
}
await ShowMenu();
mutex.ReleaseMutex();
async Task ShowMenu()
{
    while(true)
    {
        Console.WriteLine("=== Menu ===");
        Console.WriteLine("1. Enter forbidden words");
        Console.WriteLine("2. Load words from file");
        Console.WriteLine("3. Start scanning");
        Console.WriteLine("4. Pause");
        Console.WriteLine("5. Resume");
        Console.WriteLine("6. Stop");
        Console.WriteLine("7. Show forbidden words");
        Console.WriteLine("0. Exit");
        Console.Write(">>> ");
        switch(Console.ReadLine())
        {
            case "1":
                EnterForbiddenWords();
                break;
            case "2":
                await LoadWords();
                break;
            case "3":
                Start();
                break;
            case "4":
                Pause();
                break;
            case "5":
                Resume();
                break;
            case "6":
                Stop();
                break;
            case "7":
                ShowForbidden();
                break;
            case "0":
                Console.WriteLine("Exiting");
                return;
            default:
                Console.WriteLine("Error: wrong choice");
                break;
        }
    }
}

void EnterForbiddenWords()
{
    Console.WriteLine("Enter space if you want to leave");
    Console.WriteLine("Enter forbidden words sepparated by space or cooma: ");
    Console.Write(">>> ");
    string? input = Console.ReadLine();
    if(string.IsNullOrWhiteSpace(input))
    {
        return;
    }
    forbiddenWords = input
        .Split(new[] { ' ', ',' })
        .Where(word => !string.IsNullOrWhiteSpace(word))
        .ToList();
    Console.WriteLine("Words Added");
    return;
}

async Task LoadWords()
{
    Console.WriteLine("1. Path of file");
    Console.WriteLine("2. Name of file");
    Console.Write(">>> ");
    switch (Console.ReadLine())
    {
        case "1":
            {
                Console.Write("Enter path: ");
                string? path = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    Console.WriteLine("File not found");
                    return;
                }
                forbiddenWords = File
                    .ReadLines(path)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .AsParallel()
                    .ToList();

                Console.WriteLine("Words loaded");
                break;
            }
        case "2":
            {
                Console.Write("Enter name part: ");
                string? name = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(name))
                    return;
                var file = Directory.EnumerateFiles(Environment.CurrentDirectory, "*", SearchOption.AllDirectories)
                    .FirstOrDefault(f => Path.GetFileName(f).Contains(name));
                if (file == null)
                {
                    Console.WriteLine("File not found");
                    return;
                }
                forbiddenWords = File.ReadLines(file)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .ToList();

                Console.WriteLine("Words loaded");
                break;
            }
    }
}

void Start()
{
    if (isScanning)
    {
        Console.WriteLine("Scanning is already running");
        return;
    }
    if (forbiddenWords.Count == 0)
    {
        Console.WriteLine("Forbidden words list is empty");
        return;
    }
    cancellationTokenSource = new CancellationTokenSource();
    manualResetEventSlim = new ManualResetEventSlim(true);
    fileQueue = new BlockingCollection<string>();
    isScanning = true;
    processedFiles = 0;
    totalFiles = 0;
    Console.WriteLine("Scanning started");
    var producer = Task.Run(() =>
    {
        Scan.ScanDrivers(fileQueue, cancellationTokenSource.Token, () =>
        {
            Interlocked.Increment(ref totalFiles);
        });
    });
    var consumer = Task.Run(() =>
    {
        Parallel.ForEach(
            fileQueue.GetConsumingEnumerable(),
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
            file =>
            {
                manualResetEventSlim.Wait();
                if (cancellationTokenSource.Token.IsCancellationRequested)
                    return;
                Scan.ProcessFile(file, forbiddenWords);
                lock (progressLock)
                {
                    processedFiles++;
                    ShowProgress(processedFiles, totalFiles);
                }
            });
    });
    Task.Run(async () =>
    {
        await Task.WhenAll(producer, consumer);
        isScanning = false;
        Console.WriteLine("\nScanning finished");
        Work.Request();
    });
}
void Pause()
{
    if(!isScanning)
    {
        Console.WriteLine("You don`t start");
        return;
    }
    manualResetEventSlim.Reset();
    Console.WriteLine("Paused");
}

void Resume()
{
    manualResetEventSlim.Set();
    Console.WriteLine("Resumed");
}

void Stop()
{
    if (!isScanning)
    {
        Console.WriteLine("You dodn't start");
        return;
    }
    cancellationTokenSource.Cancel();
    manualResetEventSlim.Set();
    isScanning = false;
    Console.WriteLine("Stopped");
}

void ShowForbidden()
{
    foreach (var item in forbiddenWords)
    {
        Console.WriteLine(item);
    }
}

void ShowProgress(int done, int total)
{
    if (total == 0) return;
    int width = 30;
    double percent = (double)done / total;
    int filled = (int)(width * percent);
    Console.SetCursorPosition(0, Console.CursorTop);
    Console.Write("[");
    Console.Write(new string('=', filled));
    Console.Write(new string(' ', width - filled));
    Console.Write($"] {percent * 100:0.0}%");
}