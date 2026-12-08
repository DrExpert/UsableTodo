using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TodoApi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RecurringSeries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskDefinitionKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    RecurrenceType = table.Column<int>(type: "INTEGER", nullable: false),
                    AnchorMode = table.Column<int>(type: "INTEGER", nullable: false),
                    OverdueBehavior = table.Column<int>(type: "INTEGER", nullable: false),
                    RecurrenceInterval = table.Column<int>(type: "INTEGER", nullable: true),
                    RecurrenceDayOfMonth = table.Column<int>(type: "INTEGER", nullable: true),
                    EndDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    NextScheduledDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    LastProcessedDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringSeries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaskOutcomeEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskDefinitionKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    TaskInstanceKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    TodoIdSnapshot = table.Column<int>(type: "INTEGER", nullable: true),
                    RecurringSeriesIdSnapshot = table.Column<int>(type: "INTEGER", nullable: true),
                    TaskNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    TaskDescriptionSnapshot = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    TodoGroupIdSnapshot = table.Column<int>(type: "INTEGER", nullable: true),
                    TodoGroupNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    EventDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    DueDateSnapshot = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    RecordedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    DaysLate = table.Column<int>(type: "INTEGER", nullable: true),
                    CompletedSubtasksCount = table.Column<int>(type: "INTEGER", nullable: false),
                    SubtasksCount = table.Column<int>(type: "INTEGER", nullable: false),
                    IsAggregated = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskOutcomeEvents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaskStatsMonthly",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    TaskDefinitionKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    Year = table.Column<int>(type: "INTEGER", nullable: false),
                    Month = table.Column<int>(type: "INTEGER", nullable: false),
                    GroupKey = table.Column<int>(type: "INTEGER", nullable: false),
                    TodoGroupIdSnapshot = table.Column<int>(type: "INTEGER", nullable: true),
                    TodoGroupNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    TaskNameSnapshot = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    EventCount = table.Column<int>(type: "INTEGER", nullable: false),
                    TotalDaysLate = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskStatsMonthly", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TodoGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TodoGroups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", nullable: false),
                    PasswordHash = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TodoGroupMembers",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    TodoGroupId = table.Column<int>(type: "INTEGER", nullable: false),
                    Role = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TodoGroupMembers", x => new { x.UserId, x.TodoGroupId });
                    table.ForeignKey(
                        name: "FK_TodoGroupMembers_TodoGroups_TodoGroupId",
                        column: x => x.TodoGroupId,
                        principalTable: "TodoGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TodoGroupMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Todos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskDefinitionKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    TaskInstanceKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    IsComplete = table.Column<bool>(type: "INTEGER", nullable: false),
                    UserId = table.Column<int>(type: "INTEGER", nullable: false),
                    TodoGroupId = table.Column<int>(type: "INTEGER", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    DueDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    ArchivedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Todos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Todos_TodoGroups_TodoGroupId",
                        column: x => x.TodoGroupId,
                        principalTable: "TodoGroups",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Todos_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecurrenceOccurrences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskInstanceKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    RecurringSeriesId = table.Column<int>(type: "INTEGER", nullable: false),
                    ScheduledDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    TodoId = table.Column<int>(type: "INTEGER", nullable: true),
                    OverdueRecordedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    SkippedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true),
                    CancelledAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurrenceOccurrences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurrenceOccurrences_RecurringSeries_RecurringSeriesId",
                        column: x => x.RecurringSeriesId,
                        principalTable: "RecurringSeries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RecurrenceOccurrences_Todos_TodoId",
                        column: x => x.TodoId,
                        principalTable: "Todos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "TodoSubtasks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TodoId = table.Column<int>(type: "INTEGER", nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 4000, nullable: true),
                    IsCompleted = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TodoSubtasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TodoSubtasks_Todos_TodoId",
                        column: x => x.TodoId,
                        principalTable: "Todos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TodoAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    StorageKey = table.Column<Guid>(type: "TEXT", nullable: false),
                    Extension = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    ContentType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    FileName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    SizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    TodoId = table.Column<int>(type: "INTEGER", nullable: true),
                    TodoSubtaskId = table.Column<int>(type: "INTEGER", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TodoAttachments", x => x.Id);
                    table.CheckConstraint("CK_TodoAttachments_ExactlyOneParent", "(\"TodoId\" IS NOT NULL AND \"TodoSubtaskId\" IS NULL) OR (\"TodoId\" IS NULL AND \"TodoSubtaskId\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_TodoAttachments_TodoSubtasks_TodoSubtaskId",
                        column: x => x.TodoSubtaskId,
                        principalTable: "TodoSubtasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TodoAttachments_Todos_TodoId",
                        column: x => x.TodoId,
                        principalTable: "Todos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecurrenceOccurrences_RecurringSeriesId_ScheduledDate",
                table: "RecurrenceOccurrences",
                columns: new[] { "RecurringSeriesId", "ScheduledDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecurrenceOccurrences_TaskInstanceKey",
                table: "RecurrenceOccurrences",
                column: "TaskInstanceKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecurrenceOccurrences_TodoId",
                table: "RecurrenceOccurrences",
                column: "TodoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecurringSeries_TaskDefinitionKey",
                table: "RecurringSeries",
                column: "TaskDefinitionKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskOutcomeEvents_TaskInstanceKey_Type",
                table: "TaskOutcomeEvents",
                columns: new[] { "TaskInstanceKey", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaskOutcomeEvents_UserId_EventDate",
                table: "TaskOutcomeEvents",
                columns: new[] { "UserId", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TaskOutcomeEvents_UserId_TodoGroupIdSnapshot_EventDate",
                table: "TaskOutcomeEvents",
                columns: new[] { "UserId", "TodoGroupIdSnapshot", "EventDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TaskStatsMonthly_UserId_Year_Month_TaskDefinitionKey_Type_GroupKey_TodoGroupNameSnapshot_TaskNameSnapshot",
                table: "TaskStatsMonthly",
                columns: new[] { "UserId", "Year", "Month", "TaskDefinitionKey", "Type", "GroupKey", "TodoGroupNameSnapshot", "TaskNameSnapshot" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TodoAttachments_StorageKey",
                table: "TodoAttachments",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TodoAttachments_TodoId",
                table: "TodoAttachments",
                column: "TodoId");

            migrationBuilder.CreateIndex(
                name: "IX_TodoAttachments_TodoSubtaskId",
                table: "TodoAttachments",
                column: "TodoSubtaskId");

            migrationBuilder.CreateIndex(
                name: "IX_TodoGroupMembers_TodoGroupId",
                table: "TodoGroupMembers",
                column: "TodoGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_Todos_TaskInstanceKey",
                table: "Todos",
                column: "TaskInstanceKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Todos_TodoGroupId",
                table: "Todos",
                column: "TodoGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_Todos_UserId",
                table: "Todos",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TodoSubtasks_TodoId_SortOrder",
                table: "TodoSubtasks",
                columns: new[] { "TodoId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecurrenceOccurrences");

            migrationBuilder.DropTable(
                name: "TaskOutcomeEvents");

            migrationBuilder.DropTable(
                name: "TaskStatsMonthly");

            migrationBuilder.DropTable(
                name: "TodoAttachments");

            migrationBuilder.DropTable(
                name: "TodoGroupMembers");

            migrationBuilder.DropTable(
                name: "RecurringSeries");

            migrationBuilder.DropTable(
                name: "TodoSubtasks");

            migrationBuilder.DropTable(
                name: "Todos");

            migrationBuilder.DropTable(
                name: "TodoGroups");

            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
