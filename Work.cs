using System;
using System.Collections.Generic;
using System.Text;

namespace Final;

public class Work
{
    private static readonly object locker = new object();
    private static List<string> filePaths = new List<string>();
    private static List<long> fileSizes = new List<long>();
    private static List<Dictionary<string, int>> fileWords = new List<Dictionary<string, int>>();
    private static Dictionary<string, int> globalWords = new Dictionary<string, int>();
    private static List<int> replaceCount = new List<int>();
    public static void Add(string path, long size, Dictionary<string, int> found, int replace)
    {
        lock(locker)
        {
            filePaths.Add(path);
            fileSizes.Add(size);
            fileWords.Add(new Dictionary<string, int>(found));
            replaceCount.Add(replace);
            foreach (var w in found)
            {
                if (!globalWords.ContainsKey(w.Key))
                    globalWords[w.Key] = 0;
                globalWords[w.Key] += w.Value;
            }
        }
    }
    public static void Request()
    {
        lock(locker)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("===== REPORT =====");
            sb.AppendLine();
            for (int i = 0; i < filePaths.Count; i++)
            {
                sb.AppendLine($"File: {filePaths[i]}");
                sb.AppendLine($"Size: {fileSizes[i]} bytes");
                foreach (var w in fileWords[i])
                {
                    sb.AppendLine($"{w.Key} == {w.Value}");
                }
                sb.AppendLine($"Replacements: {replaceCount[i]}");
                sb.AppendLine("----------------------");
            }
            sb.AppendLine();
            Directory.CreateDirectory("Out");
            File.WriteAllText(Path.Combine("Out", "request.txt"), sb.ToString());
        }
    }
}
