using System;
using System.Collections.Generic;

namespace HsrpFetcher.Models;

public partial class HsrpFetchLog
{
    public int Id { get; set; }

    public DateTime FetchedAt { get; set; }

    public bool Success { get; set; }

    public int RecordsFetched { get; set; }

    public int RecordsInserted { get; set; }

    public int RecordsSkipped { get; set; }

    public string? ErrorMessage { get; set; }

    public long DurationMs { get; set; }
}
