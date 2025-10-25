using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace vinho_backend.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UpdateTransaction_Notificate_IsAddToReport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsAddedToReports",
                table: "Transactions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsNotificationEnabled",
                table: "Transactions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "NotificationSentAt",
                table: "Transactions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6"),
                columns: new[] { "PasswordHash", "RefreshTokenExpiryTime" },
                values: new object[] { "AQAAAAIAAYagAAAAEHHH0eSLv/sUgJRdZu75KlC4blT2ioMyx1WMaVXxv5g3l33Rm9qVJWrcN3pCAUCDOw==", new DateTime(2025, 11, 1, 15, 4, 17, 641, DateTimeKind.Utc).AddTicks(8612) });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("33f41895-b601-4aa1-8dc4-8229a9d07008"),
                columns: new[] { "PasswordHash", "RefreshTokenExpiryTime" },
                values: new object[] { "AQAAAAIAAYagAAAAEJ22rQAnspQRSqYOeXlY3ZtWDD6B110+RJkyRSgfudTFT8GR3VpjSyR0EtQGvpcY8A==", new DateTime(2025, 11, 1, 15, 4, 17, 593, DateTimeKind.Utc).AddTicks(7934) });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f"),
                columns: new[] { "PasswordHash", "RefreshTokenExpiryTime" },
                values: new object[] { "AQAAAAIAAYagAAAAED1L5GZZHnjObcvdk5YlIOHUV6yglEYwiuLeQ4TOezenIHCcZqS3YBJS/HpgvR/2sA==", new DateTime(2025, 11, 1, 15, 4, 17, 689, DateTimeKind.Utc).AddTicks(5241) });

            migrationBuilder.UpdateData(
                table: "Transactions",
                keyColumn: "Id",
                keyValue: new Guid("66666666-6666-6666-6666-666666666666"),
                columns: new[] { "IsAddedToReports", "IsNotificationEnabled", "NotificationSentAt" },
                values: new object[] { true, false, null });

            migrationBuilder.UpdateData(
                table: "Transactions",
                keyColumn: "Id",
                keyValue: new Guid("77777777-7777-7777-7777-777777777777"),
                columns: new[] { "IsAddedToReports", "IsNotificationEnabled", "NotificationSentAt" },
                values: new object[] { true, false, null });

            migrationBuilder.UpdateData(
                table: "Transactions",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                columns: new[] { "IsAddedToReports", "IsNotificationEnabled", "NotificationSentAt" },
                values: new object[] { true, false, null });

            migrationBuilder.UpdateData(
                table: "Transactions",
                keyColumn: "Id",
                keyValue: new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                columns: new[] { "IsAddedToReports", "IsNotificationEnabled", "NotificationSentAt" },
                values: new object[] { true, false, null });

            migrationBuilder.UpdateData(
                table: "Transactions",
                keyColumn: "Id",
                keyValue: new Guid("cccccccc-cccc-cccc-cccc-cccccccccccc"),
                columns: new[] { "IsAddedToReports", "IsNotificationEnabled", "NotificationSentAt" },
                values: new object[] { true, false, null });

            migrationBuilder.UpdateData(
                table: "Transactions",
                keyColumn: "Id",
                keyValue: new Guid("dddddddd-dddd-dddd-dddd-dddddddddddd"),
                columns: new[] { "IsAddedToReports", "IsNotificationEnabled", "NotificationSentAt" },
                values: new object[] { true, false, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsAddedToReports",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "IsNotificationEnabled",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "NotificationSentAt",
                table: "Transactions");

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6"),
                columns: new[] { "PasswordHash", "RefreshTokenExpiryTime" },
                values: new object[] { "AQAAAAIAAYagAAAAEBve9MRsF2uikkLmlT0Tg0WrukL1TyQFoe8fHXAHSLMxhouCiQNBg3uQuZabpr3zoA==", new DateTime(2025, 10, 30, 6, 21, 14, 653, DateTimeKind.Utc).AddTicks(5959) });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("33f41895-b601-4aa1-8dc4-8229a9d07008"),
                columns: new[] { "PasswordHash", "RefreshTokenExpiryTime" },
                values: new object[] { "AQAAAAIAAYagAAAAEA5lrucpCFekdIdS6oeHHSDjoHEKKn1nqxy/g3Pei7iJKyJLqB2ewbsucsG3q9ma7g==", new DateTime(2025, 10, 30, 6, 21, 14, 605, DateTimeKind.Utc).AddTicks(3911) });

            migrationBuilder.UpdateData(
                table: "AspNetUsers",
                keyColumn: "Id",
                keyValue: new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f"),
                columns: new[] { "PasswordHash", "RefreshTokenExpiryTime" },
                values: new object[] { "AQAAAAIAAYagAAAAEMYIqEy13AD/7Oy1Mw5/P6rX1RE4Gr0BS+sg6g8c9Ip5akbMj+CT8UGAeppaMS+Gzw==", new DateTime(2025, 10, 30, 6, 21, 14, 701, DateTimeKind.Utc).AddTicks(6970) });
        }
    }
}
