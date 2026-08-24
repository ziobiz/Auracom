namespace AuraSensorTestTool;

public sealed class SensorTestReport
{
    public DateTime TestedAt { get; init; } = DateTime.Now;
    public string PortName { get; init; } = "";
    public bool OverallPass { get; init; }
    public List<TestCaseResult> Cases { get; init; } = new();
    public AuraComSensorProtocol.MeasureResult? Measure { get; init; }

    public string ToText()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Loc.T("ReportTitle"));
        sb.AppendLine(Loc.Tf("ReportTime", TestedAt.ToString("yyyy-MM-dd HH:mm:ss")));
        sb.AppendLine(Loc.Tf("ReportPort", PortName));
        sb.AppendLine(Loc.Tf("ReportOverall", OverallPass ? "PASS" : "FAIL"));
        sb.AppendLine();
        foreach (var c in Cases)
            sb.AppendLine($"[{(c.Passed ? "PASS" : "FAIL")}] {c.Id} {c.Title} — {c.Detail}");
        if (Measure is { Success: true } m)
        {
            sb.AppendLine();
            sb.AppendLine($"ADATA: {AuraComColorFromAData.ToHex(m.AData)}");
            sb.AppendLine(Loc.Tf("ReportMean", m.Mean, m.ColorIndex, m.ColorName));
        }
        return sb.ToString();
    }
}

public sealed class TestCaseResult
{
    public string Id { get; init; } = "";
    public string Title { get; init; } = "";
    public bool Passed { get; init; }
    public string Detail { get; init; } = "";
    public string SolutionNote { get; init; } = "";
}

public static class SensorTestRunner
{
    public static SensorTestReport RunFullTest(string portName, Action<string>? onLog = null)
    {
        var cases = new List<TestCaseResult>();
        AuraComSensorProtocol.MeasureResult? measure = null;
        var portOk = false;

        try
        {
            using var port = AuraComSensorProtocol.CreatePort(portName);
            port.Open();
            portOk = port.IsOpen
                     && port.BaudRate == AuraComSensorProtocol.BaudRate
                     && port.DtrEnable && port.RtsEnable;
            port.Close();
            cases.Add(new TestCaseResult
            {
                Id = "T1",
                Title = Loc.T("T1Title"),
                Passed = portOk,
                Detail = portOk ? Loc.Tf("T1Ok", portName) : Loc.T("T1Fail"),
                SolutionNote = Loc.T("T1Note")
            });
        }
        catch (Exception ex)
        {
            cases.Add(new TestCaseResult
            {
                Id = "T1",
                Title = Loc.T("T1Title"),
                Passed = false,
                Detail = ex.Message,
                SolutionNote = Loc.T("T1NoteErr")
            });
        }

        if (!portOk)
            return Finish(portName, cases, null);

        measure = AuraComSensorProtocol.Measure(portName, onLog);

        var hasEcho = measure.RawLog.Contains("Rff", StringComparison.OrdinalIgnoreCase);
        cases.Add(new TestCaseResult
        {
            Id = "T2",
            Title = Loc.T("T2Title"),
            Passed = hasEcho,
            Detail = hasEcho ? Loc.T("T2Ok") : Loc.T("T2Fail"),
            SolutionNote = Loc.T("T2Note")
        });

        if (measure.IsTimeout)
        {
            cases.Add(new TestCaseResult
            {
                Id = "T4",
                Title = Loc.T("T4TitleHands"),
                Passed = measure.HasBanner,
                Detail = measure.HasBanner ? Loc.T("T4Ok") : Loc.T("T4BannerMissing"),
                SolutionNote = Loc.T("T4Note")
            });
            cases.Add(new TestCaseResult
            {
                Id = "T3",
                Title = Loc.T("T3TitleShort"),
                Passed = false,
                Detail = Loc.T("T3Timeout"),
                SolutionNote = Loc.T("T3NoteSame")
            });
        }
        else
        {
            cases.Add(new TestCaseResult
            {
                Id = "T3",
                Title = Loc.T("T3Title"),
                Passed = measure.Success || measure.Samples.Count == AuraComSensorProtocol.SampleCount,
                Detail = Loc.Tf("T3Detail", measure.Samples.Count, AuraComSensorProtocol.SampleCount,
                    measure.HasBanner ? Loc.T("BannerOk") : Loc.T("BannerMissing")),
                SolutionNote = Loc.T("T3Note")
            });
            cases.Add(new TestCaseResult
            {
                Id = "T4",
                Title = Loc.T("T4Title"),
                Passed = true,
                Detail = Loc.T("T4Manual"),
                SolutionNote = Loc.T("T4NoteVendor")
            });
        }

        var badCs = measure.Samples.Count(s => !s.ChecksumOk);
        cases.Add(new TestCaseResult
        {
            Id = "T5",
            Title = Loc.T("T5Title"),
            Passed = measure.Samples.Count > 0 && badCs == 0,
            Detail = badCs == 0 ? Loc.Tf("T5Ok", measure.Samples.Count) : Loc.Tf("T5Fail", badCs),
            SolutionNote = Loc.T("T5Note")
        });

        var adataOk = measure.AData.Length == 50;
        cases.Add(new TestCaseResult
        {
            Id = "T6",
            Title = Loc.T("T6Title"),
            Passed = adataOk && measure.Samples.All(s => s.ChecksumOk),
            Detail = adataOk ? AuraComColorFromAData.ToHex(measure.AData) : Loc.T("T6Fail"),
            SolutionNote = Loc.T("T6Note")
        });

        var solOk = measure.Success && measure.ColorIndex is >= 1 and <= 7;
        cases.Add(new TestCaseResult
        {
            Id = "T7",
            Title = Loc.T("T7Title"),
            Passed = solOk,
            Detail = solOk
                ? Loc.Tf("T7Ok", measure.Mean, measure.ColorIndex, measure.ColorName)
                : measure.Error ?? Loc.T("T7Incomplete"),
            SolutionNote = Loc.T("T7Note")
        });

        cases.Add(new TestCaseResult
        {
            Id = "T8",
            Title = Loc.T("T8Title"),
            Passed = portOk,
            Detail = Loc.T("T8Detail"),
            SolutionNote = Loc.T("T8Note")
        });

        return Finish(portName, cases, measure);
    }

    public static SensorTestReport RunOfflineParse(string rawLog)
    {
        var measure = AuraComSensorProtocol.ParseFromLog(rawLog);
        var cases = new List<TestCaseResult>
        {
            new()
            {
                Id = "OFF-1",
                Title = Loc.T("Off1"),
                Passed = measure.Samples.Count == AuraComSensorProtocol.SampleCount,
                Detail = Loc.Tf("Off1Detail", measure.Samples.Count)
            },
            new()
            {
                Id = "OFF-2",
                Title = Loc.T("Off2"),
                Passed = measure.Samples.All(s => s.ChecksumOk),
                Detail = Loc.Tf("Off2Detail", measure.Samples.Count(s => !s.ChecksumOk))
            },
            new()
            {
                Id = "OFF-3",
                Title = Loc.T("Off3"),
                Passed = measure.AData.Length == 50,
                Detail = measure.AData.Length == 50
                    ? Loc.Tf("Off3Ok", measure.Mean, measure.ColorName)
                    : Loc.T("Off3Fail")
            }
        };
        return Finish(Loc.T("OfflinePort"), cases, measure);
    }

    private static SensorTestReport Finish(
        string port,
        List<TestCaseResult> cases,
        AuraComSensorProtocol.MeasureResult? measure)
    {
        var critical = new[] { "T1", "T2", "T3", "T5", "T6", "T7" };
        var pass = cases.Where(c => critical.Contains(c.Id)).All(c => c.Passed)
                   && measure is { Success: true };

        return new SensorTestReport
        {
            PortName = port,
            Cases = cases,
            Measure = measure,
            OverallPass = pass
        };
    }
}
