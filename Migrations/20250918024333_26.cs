using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PesticideShop.Migrations
{
    /// <inheritdoc />
    public partial class _26 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovalDate",
                table: "BranchTransfers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByUserId",
                table: "BranchTransfers",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletionDate",
                table: "BranchTransfers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "BranchTransfers",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "CreatedByUserId",
                table: "BranchTransfers",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "BranchTransfers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BranchTransfers_ApprovedByUserId",
                table: "BranchTransfers",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BranchTransfers_CreatedByUserId",
                table: "BranchTransfers",
                column: "CreatedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_BranchTransfers_AspNetUsers_ApprovedByUserId",
                table: "BranchTransfers",
                column: "ApprovedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BranchTransfers_AspNetUsers_CreatedByUserId",
                table: "BranchTransfers",
                column: "CreatedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BranchTransfers_AspNetUsers_ApprovedByUserId",
                table: "BranchTransfers");

            migrationBuilder.DropForeignKey(
                name: "FK_BranchTransfers_AspNetUsers_CreatedByUserId",
                table: "BranchTransfers");

            migrationBuilder.DropIndex(
                name: "IX_BranchTransfers_ApprovedByUserId",
                table: "BranchTransfers");

            migrationBuilder.DropIndex(
                name: "IX_BranchTransfers_CreatedByUserId",
                table: "BranchTransfers");

            migrationBuilder.DropColumn(
                name: "ApprovalDate",
                table: "BranchTransfers");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "BranchTransfers");

            migrationBuilder.DropColumn(
                name: "CompletionDate",
                table: "BranchTransfers");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "BranchTransfers");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "BranchTransfers");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "BranchTransfers");
        }
    }
}
