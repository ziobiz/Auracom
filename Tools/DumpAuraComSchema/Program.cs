using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;
using System.Text;

var baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
var projectRoot = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(baseDir) ?? baseDir))) ?? baseDir;
string mdbPath = args.Length > 0 ? args[0] : Path.Combine(projectRoot, "AuraCom_eng", "AuraComDB.mdb");
mdbPath = Path.GetFullPath(mdbPath);

if (!File.Exists(mdbPath))
{
    Console.WriteLine("MDB not found: " + mdbPath);
    Console.WriteLine("Usage: DumpAuraComSchema [path_to_AuraComDB.mdb]");
    return 1;
}

var sb = new StringBuilder();
sb.AppendLine("# AuraCom_eng DB 스키마 (실제 읽기 결과)");
sb.AppendLine($"# 경로: {mdbPath}");
sb.AppendLine($"# 일시: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
sb.AppendLine();

string? connStr = null;
try
{
    var ace = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={mdbPath};Persist Security Info=False;";
    using (var c = new OleDbConnection(ace)) { c.Open(); connStr = ace; }
}
catch (Exception aceEx)
{
    try
    {
        var jet = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={mdbPath};Persist Security Info=False;";
        using (var c = new OleDbConnection(jet)) { c.Open(); connStr = jet; }
    }
    catch (Exception ex)
    {
        Console.WriteLine("ACE failed: " + aceEx.Message);
        Console.WriteLine("Jet failed: " + ex.Message);
        return 1;
    }
}

using var conn = new OleDbConnection(connStr);
conn.Open();

var tables = conn.GetSchema("Tables");
var tableNames = new List<string>();
foreach (DataRow row in tables.Rows)
{
    var tableName = row["TABLE_NAME"]?.ToString()?.Trim();
    var tableType = row["TABLE_TYPE"]?.ToString()?.Trim();
    if (string.IsNullOrEmpty(tableName)) continue;
    if ("SYSTEM TABLE".Equals(tableType, StringComparison.OrdinalIgnoreCase)) continue;
    if (tableName.StartsWith("MSys", StringComparison.OrdinalIgnoreCase)) continue;
    tableNames.Add(tableName);
}
tableNames.Sort(StringComparer.OrdinalIgnoreCase);

foreach (var tableName in tableNames)
{
    sb.AppendLine($"## 테이블: {tableName}");
    sb.AppendLine();
    var columns = conn.GetSchema("Columns", new string?[] { null, null, tableName, null });
    var colKey = columns.Columns.Contains("COLUMN_NAME") ? "COLUMN_NAME" : "ColumnName";
    var typeKey = columns.Columns.Contains("DATA_TYPE") ? "DATA_TYPE" : "DataType";
    foreach (DataRow row in columns.Rows)
    {
        var col = row[colKey]?.ToString()?.Trim();
        var type = row[typeKey]?.ToString()?.Trim();
        if (!string.IsNullOrEmpty(col))
            sb.AppendLine($"- **{col}** (DataType: {type})");
    }
    sb.AppendLine();

    try
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT TOP 3 * FROM [" + tableName + "]";
        using var r = cmd.ExecuteReader();
        var cols = new List<string>();
        for (int i = 0; i < r.FieldCount; i++)
            cols.Add(r.GetName(i));
        sb.AppendLine("샘플 행 (상위 3건):");
        sb.AppendLine("| " + string.Join(" | ", cols) + " |");
        sb.AppendLine("| " + string.Join(" | ", cols.Select(_ => "---")) + " |");
        int rowCount = 0;
        while (r.Read() && rowCount < 3)
        {
            var cells = new List<string>();
            for (int i = 0; i < r.FieldCount; i++)
            {
                var v = r.IsDBNull(i) ? "" : (r.GetValue(i)?.ToString() ?? "").Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");
                if (v.Length > 40) v = v.Substring(0, 37) + "...";
                cells.Add(v);
            }
            sb.AppendLine("| " + string.Join(" | ", cells) + " |");
            rowCount++;
        }
        if (rowCount == 0) sb.AppendLine("(행 없음)");
    }
    catch (Exception ex)
    {
        sb.AppendLine("샘플 읽기 실패: " + ex.Message);
    }
    sb.AppendLine();
}

var outPath = Path.Combine(projectRoot, "docs", "AuraCom_eng_DB_스키마_실측.md");
var outDir = Path.GetDirectoryName(outPath);
if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
    Directory.CreateDirectory(outDir);
File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
Console.WriteLine("Written: " + outPath);
return 0;
