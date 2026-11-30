using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StarterProject.Migrations
{
    /// <inheritdoc />
    public partial class AddDurableOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "operations");

            migrationBuilder.CreateTable(
                name: "DurableOperations",
                schema: "operations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OperationVersion = table.Column<int>(type: "int", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    TenantId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    InputJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Progress = table.Column<decimal>(type: "decimal(18,2)", nullable: true),
                    StatusMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Scheduler = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SchedulerJobId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Queue = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CheckpointJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Attempt = table.Column<int>(type: "int", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IdempotencyUniqueKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CancellationRequestedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ScheduledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastHeartbeatAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FailureCode = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    FailureMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreviousOperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DurableOperations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DurableOperationEvents",
                schema: "operations",
                columns: table => new
                {
                    Sequence = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OperationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PayloadJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DurableOperationEvents", x => x.Sequence);
                    table.ForeignKey(
                        name: "FK_DurableOperationEvents_DurableOperations_OperationId",
                        column: x => x.OperationId,
                        principalSchema: "operations",
                        principalTable: "DurableOperations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DurableOperationEvents_EventId",
                schema: "operations",
                table: "DurableOperationEvents",
                column: "EventId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DurableOperationEvents_OperationId_Sequence",
                schema: "operations",
                table: "DurableOperationEvents",
                columns: new[] { "OperationId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_DurableOperations_IdempotencyUniqueKey",
                schema: "operations",
                table: "DurableOperations",
                column: "IdempotencyUniqueKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DurableOperations_OwnerId_TenantId_Status_CreatedAtUtc",
                schema: "operations",
                table: "DurableOperations",
                columns: new[] { "OwnerId", "TenantId", "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DurableOperationEvents",
                schema: "operations");

            migrationBuilder.DropTable(
                name: "DurableOperations",
                schema: "operations");
        }
    }
}
