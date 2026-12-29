using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shuttle.Hopper.TransportMonitor.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class Initial_Migration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The table pre-dates EF migrations: environments provisioned by the legacy `.scripts\ddl.sql`
            // already contain it, so the create has to be conditional rather than a scaffolded CreateTable.
            migrationBuilder.Sql(
                """
                IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[MonitoredQueue]') AND type IN (N'U'))
                BEGIN
                    CREATE TABLE [dbo].[MonitoredQueue](
                        [QueueUri] [varchar](512) NOT NULL,
                        [IgnoreTillDate] [datetime] NULL,
                        CONSTRAINT [PK_MonitoredQueue] PRIMARY KEY CLUSTERED ([QueueUri] ASC)
                    )
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MonitoredQueue",
                schema: "dbo");
        }
    }
}
