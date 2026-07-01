using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection.Metadata.Ecma335;
using System.Text;

namespace Final;

public class Scan
{
    static readonly string[] extensions =
    {
            ".txt",
            ".log",
            ".csv",
            ".json",
            ".xml",
            ".md",
            ".cs",
            ".cpp",
            ".py",
            ".html",
            ".js"
    };
    public static void ScanDrivers(
        BlockingCollection<string> files,
        CancellationToken token,
        Action onFileFound)
    {
        Queue<string> folders = new Queue<string>();
        foreach (var drive in Directory.GetLogicalDrives())
            folders.Enqueue(drive);
        while (folders.Count > 0)
        {
            if (token.IsCancellationRequested)
                return;
            string current = folders.Dequeue();
            try
            {
                foreach (var file in Directory.EnumerateFiles(current))
                {
                    if (token.IsCancellationRequested)
                        return;
                    string ext = Path.GetExtension(file).ToLower();
                    if (extensions.Contains(ext))
                    {
                        files.Add(file);
                        onFileFound();
                    }
                }
                foreach (var dir in Directory.EnumerateDirectories(current))
                {
                    folders.Enqueue(dir);
                }
            }
            catch
            {
            }
        }
        files.CompleteAdding();
    }
    public static void ProcessFile(string path, List<string> forbidden)
    {
        try
        {
            string text = File.ReadAllText(path);
            string lowerText = text.ToLower();
            Dictionary<string, int> founded = new Dictionary<string, int>();
            int replace = 0;
            string cleanedText = text;
            foreach (string word in forbidden)
            {
                if (string.IsNullOrWhiteSpace(word))
                    continue;

                string lowerWord = word.ToLower();
                int count = 0;
                int index = 0;
                while (true)
                {
                    index = lowerText.IndexOf(lowerWord, index);
                    if(index == -1)
                    {
                        break;
                    }
                    count++;
                    replace++;
                    index += lowerWord.Length;
                }
                if(count > 0)
                {
                    founded[word] = count;
                    cleanedText = ReplaceWord(cleanedText, word);
                }
            }
            if (founded.Count == 0)
            {
                return;
            }
            Directory.CreateDirectory("Out");
            string fileName = Path.GetFileName(path);
            File.Copy(path, Path.Combine("Out", fileName), true);
            string path2 = Path.Combine("Out", Path.GetFileNameWithoutExtension(path) + "_extended" + Path.GetExtension(path));
            File.WriteAllText(path2, cleanedText);
            Work.Add(path, new FileInfo(path).Length, founded, replace);
        } catch(Exception ex)
        {
        }
    }
    private static string ReplaceWord(string text, string word)
    {
        string result = "";
        int i = 0;
        string lowerText = text.ToLower();
        string lowerWord = word.ToLower();
        while (i < text.Length)
        {
            if (i <= text.Length - word.Length && lowerText.Substring(i, word.Length) == lowerWord)
            {
                result += "*******";
                i += word.Length;
            }
            else
            {
                result += text[i];
                i++;
            }
        }
        return result;
    }
}
