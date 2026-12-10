using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KcauRsm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Service_Categories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Service_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Service_Requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    StudentId = table.Column<Guid>(type: "uuid", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssignedStaffId = table.Column<Guid>(type: "uuid", nullable: true),
                    Description = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ResolutionDetails = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Service_Requests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Service_Requests_Service_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Service_Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Request_Status_History",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreviousStatus = table.Column<int>(type: "integer", nullable: true),
                    NewStatus = table.Column<int>(type: "integer", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Request_Status_History", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Request_Status_History_Service_Requests_ServiceRequestId",
                        column: x => x.ServiceRequestId,
                        principalTable: "Service_Requests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Request_Status_History_ServiceRequestId",
                table: "Request_Status_History",
                column: "ServiceRequestId");

            migrationBuilder.CreateIndex(
                name: "IX_Service_Categories_Name",
                table: "Service_Categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Service_Requests_CategoryId",
                table: "Service_Requests",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Service_Requests_Reference",
                table: "Service_Requests",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Service_Requests_Status",
                table: "Service_Requests",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Service_Requests_StudentId",
                table: "Service_Requests",
                column: "StudentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Request_Status_History");

            migrationBuilder.DropTable(
                name: "Service_Requests");

            migrationBuilder.DropTable(
                name: "Service_Categories");
        }
    }
}
