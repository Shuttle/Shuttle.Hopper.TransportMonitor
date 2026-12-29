using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Shuttle.Hopper.TransportMonitor.SqlServer.Models;

public class MonitoredTransport
{
    public DateTimeOffset? IgnoreTill { get; set; }

    [Key]
    [StringLength(512)]
    [Column(TypeName = "varchar(512)")]
    public string TransportUri { get; set; } = string.Empty;
}