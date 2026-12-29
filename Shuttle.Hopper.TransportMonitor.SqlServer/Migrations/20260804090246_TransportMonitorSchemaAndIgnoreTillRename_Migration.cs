using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shuttle.Hopper.TransportMonitor.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class TransportMonitorSchemaAndIgnoreTillRename_Migration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "transportmonitor");

            migrationBuilder.RenameTable(
                name: "MonitoredQueue",
                schema: "dbo",
                newName: "MonitoredTransport",
                newSchema: "transportmonitor");

            migrationBuilder.RenameColumn(
                name: "QueueUri",
                schema: "transportmonitor",
                table: "MonitoredTransport",
                newName: "TransportUri");

            migrationBuilder.RenameColumn(
                name: "IgnoreTillDate",
                schema: "transportmonitor",
                table: "MonitoredTransport",
                newName: "IgnoreTill");

            // Existing values were written as UTC; the conversion assigns them a +00:00 offset.
            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "IgnoreTill",
                schema: "transportmonitor",
                table: "MonitoredTransport",
                type: "datetimeoffset",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "datetime",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "IgnoreTill",
                schema: "transportmonitor",
                table: "MonitoredTransport",
                type: "datetime",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "datetimeoffset",
                oldNullable: true);

            migrationBuilder.RenameColumn(
                name: "IgnoreTill",
                schema: "transportmonitor",
                table: "MonitoredTransport",
                newName: "IgnoreTillDate");

            migrationBuilder.RenameColumn(
                name: "TransportUri",
                schema: "transportmonitor",
                table: "MonitoredTransport",
                newName: "QueueUri");

            migrationBuilder.RenameTable(
                name: "MonitoredTransport",
                schema: "transportmonitor",
                newName: "MonitoredQueue",
                newSchema: "dbo");
        }
    }
}
