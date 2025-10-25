using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace vinho_backend.Persistence.Migrations
{
	/// <inheritdoc />
	public partial class SeedingData : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.CreateTable(
				name: "AspNetRoles",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
					NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
					ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetRoles", x => x.Id);
				});

			migrationBuilder.CreateTable(
				name: "AspNetUsers",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					FullName = table.Column<string>(type: "nvarchar(max)", nullable: false),
					IsActive = table.Column<bool>(type: "bit", nullable: false),
					RefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: false),
					RefreshTokenExpiryTime = table.Column<DateTime>(type: "datetime2", nullable: false),
					DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
					CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
					UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
					UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
					NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
					Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
					NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
					EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
					PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
					SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
					ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
					PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
					PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
					TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
					LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
					LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
					AccessFailedCount = table.Column<int>(type: "int", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetUsers", x => x.Id);
				});

			migrationBuilder.CreateTable(
				name: "AspNetRoleClaims",
				columns: table => new
				{
					Id = table.Column<int>(type: "int", nullable: false)
						.Annotation("SqlServer:Identity", "1, 1"),
					RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
					ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
					table.ForeignKey(
						name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
						column: x => x.RoleId,
						principalTable: "AspNetRoles",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "AspNetUserClaims",
				columns: table => new
				{
					Id = table.Column<int>(type: "int", nullable: false)
						.Annotation("SqlServer:Identity", "1, 1"),
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
					ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
					table.ForeignKey(
						name: "FK_AspNetUserClaims_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "AspNetUserLogins",
				columns: table => new
				{
					LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
					ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
					ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
					table.ForeignKey(
						name: "FK_AspNetUserLogins_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "AspNetUserRoles",
				columns: table => new
				{
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
					table.ForeignKey(
						name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
						column: x => x.RoleId,
						principalTable: "AspNetRoles",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_AspNetUserRoles_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "AspNetUserTokens",
				columns: table => new
				{
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
					Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
					Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
					table.ForeignKey(
						name: "FK_AspNetUserTokens_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "Categories",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
					Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
					Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
					Type = table.Column<string>(type: "nvarchar(max)", nullable: false),
					DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
					CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
					UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_Categories", x => x.Id);
					table.ForeignKey(
						name: "FK_Categories_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "Reports",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					Month = table.Column<DateTime>(type: "datetime2", nullable: false),
					AISuggestion = table.Column<string>(type: "nvarchar(max)", nullable: false),
					TotalIncome = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
					TotalExpense = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
					DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
					CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
					UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_Reports", x => x.Id);
					table.ForeignKey(
						name: "FK_Reports_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateTable(
				name: "Budgets",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					LimitAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
					Month = table.Column<DateTime>(type: "datetime2", nullable: false),
					DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
					CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
					UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_Budgets", x => x.Id);
					table.ForeignKey(
						name: "FK_Budgets_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_Budgets_Categories_CategoryId",
						column: x => x.CategoryId,
						principalTable: "Categories",
						principalColumn: "Id",
						onDelete: ReferentialAction.Restrict);
				});

			migrationBuilder.CreateTable(
				name: "Transactions",
				columns: table => new
				{
					Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
					Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
					Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
					TransactionDate = table.Column<DateTime>(type: "datetime2", nullable: false),
					DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
					CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
					UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_Transactions", x => x.Id);
					table.ForeignKey(
						name: "FK_Transactions_AspNetUsers_UserId",
						column: x => x.UserId,
						principalTable: "AspNetUsers",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
					table.ForeignKey(
						name: "FK_Transactions_Categories_CategoryId",
						column: x => x.CategoryId,
						principalTable: "Categories",
						principalColumn: "Id",
						onDelete: ReferentialAction.Restrict);
				});

			migrationBuilder.InsertData(
				table: "AspNetRoles",
				columns: new[] { "Id", "ConcurrencyStamp", "Name", "NormalizedName" },
				values: new object[,]
				{
					{ new Guid("3631e38b-60dd-4d1a-af7f-a26f21c2ef82"), "seed-1", "admin", "ADMIN" },
					{ new Guid("51ef7e08-ff07-459b-8c55-c7ebac505103"), "seed-2", "user", "USER" }
				});

			migrationBuilder.InsertData(
				table: "AspNetUsers",
				columns: new[] { "Id", "AccessFailedCount", "ConcurrencyStamp", "CreatedAt", "DeletedAt", "Email", "EmailConfirmed", "FullName", "IsActive", "LockoutEnabled", "LockoutEnd", "NormalizedEmail", "NormalizedUserName", "PasswordHash", "PhoneNumber", "PhoneNumberConfirmed", "RefreshToken", "RefreshTokenExpiryTime", "SecurityStamp", "TwoFactorEnabled", "UpdatedAt", "UserName" },
				values: new object[,]
				{
					{ new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6"), 0, "seed-7", new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "user@example.com", true, "", true, false, null, "USER@EXAMPLE.COM", "USER", "AQAAAAIAAYagAAAAEBve9MRsF2uikkLmlT0Tg0WrukL1TyQFoe8fHXAHSLMxhouCiQNBg3uQuZabpr3zoA==", null, false, "", new DateTime(2025, 10, 30, 6, 21, 14, 653, DateTimeKind.Utc).AddTicks(5959), "seed-6", false, new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), "user" },
					{ new Guid("33f41895-b601-4aa1-8dc4-8229a9d07008"), 0, "seed-5", new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "admin@example.com", true, "", true, false, null, "ADMIN@EXAMPLE.COM", "ADMIN", "AQAAAAIAAYagAAAAEA5lrucpCFekdIdS6oeHHSDjoHEKKn1nqxy/g3Pei7iJKyJLqB2ewbsucsG3q9ma7g==", null, false, "", new DateTime(2025, 10, 30, 6, 21, 14, 605, DateTimeKind.Utc).AddTicks(3911), "seed-4", false, new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), "admin" },
					{ new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f"), 0, "seed-9", new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, "anotheruser@example.com", true, "", true, false, null, "ANOTHERUSER@EXAMPLE.COM", "ANOTHERUSER", "AQAAAAIAAYagAAAAEMYIqEy13AD/7Oy1Mw5/P6rX1RE4Gr0BS+sg6g8c9Ip5akbMj+CT8UGAeppaMS+Gzw==", null, false, "", new DateTime(2025, 10, 30, 6, 21, 14, 701, DateTimeKind.Utc).AddTicks(6970), "seed-8", false, new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), "anotheruser" }
				});

			migrationBuilder.InsertData(
				table: "Categories",
				columns: new[] { "Id", "CreatedAt", "DeletedAt", "Description", "Name", "Type", "UpdatedAt", "UserId" },
				values: new object[,]
				{
					{ new Guid("11111111-1111-1111-1111-111111111111"), new DateTime(2025, 2, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Taxi, xe buýt, xăng, giao thông", "Di chuyển", "Expense", new DateTime(2025, 2, 1, 0, 0, 0, 0, DateTimeKind.Utc), null },
					{ new Guid("12121212-1212-1212-1212-121212121212"), new DateTime(2025, 4, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Thu nhập từ hợp đồng/việc tự do", "Thu nhập tự do", "Income", new DateTime(2025, 4, 1, 0, 0, 0, 0, DateTimeKind.Utc), null },
					{ new Guid("22222222-2222-2222-2222-222222222222"), new DateTime(2025, 3, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Chi phí khám chữa bệnh, thuốc men", "Sức khỏe", "Expense", new DateTime(2025, 3, 1, 0, 0, 0, 0, DateTimeKind.Utc), null },
					{ new Guid("33333333-3333-3333-3333-333333333333"), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Thực phẩm & tạp hóa", "Ăn uống", "Expense", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null },
					{ new Guid("44444444-4444-4444-4444-444444444444"), new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, "Lương chính / thu nhập", "Lương", "Income", new DateTime(2025, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null }
				});

			migrationBuilder.InsertData(
				table: "AspNetUserRoles",
				columns: new[] { "RoleId", "UserId" },
				values: new object[,]
				{
					{ new Guid("51ef7e08-ff07-459b-8c55-c7ebac505103"), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") },
					{ new Guid("3631e38b-60dd-4d1a-af7f-a26f21c2ef82"), new Guid("33f41895-b601-4aa1-8dc4-8229a9d07008") },
					{ new Guid("51ef7e08-ff07-459b-8c55-c7ebac505103"), new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f") }
				});

			migrationBuilder.InsertData(
				table: "Budgets",
				columns: new[] { "Id", "CategoryId", "CreatedAt", "DeletedAt", "LimitAmount", "Month", "UpdatedAt", "UserId" },
				values: new object[] { new Guid("aaaaaaaa-0000-0000-0000-000000000001"), new Guid("11111111-1111-1111-1111-111111111111"), new DateTime(2025, 9, 5, 0, 0, 0, 0, DateTimeKind.Utc), null, 150.00m, new DateTime(2025, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 9, 5, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") });

			migrationBuilder.InsertData(
				table: "Categories",
				columns: new[] { "Id", "CreatedAt", "DeletedAt", "Description", "Name", "Type", "UpdatedAt", "UserId" },
				values: new object[] { new Guid("55555555-5555-5555-5555-555555555555"), new DateTime(2025, 1, 2, 0, 0, 0, 0, DateTimeKind.Utc), null, "Phim, trò chơi, dịch vụ đăng ký", "Giải trí", "Expense", new DateTime(2025, 1, 2, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") });

			migrationBuilder.InsertData(
				table: "Reports",
				columns: new[] { "Id", "AISuggestion", "CreatedAt", "DeletedAt", "Month", "TotalExpense", "TotalIncome", "UpdatedAt", "UserId" },
				values: new object[,]
				{
					{ new Guid("99999999-9999-9999-9999-000000000000"), "Chi tiêu cao cho sức khỏe — xem xét quỹ khẩn cấp", new DateTime(2025, 10, 12, 0, 0, 0, 0, DateTimeKind.Utc), null, new DateTime(2025, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 85.00m, 500.00m, new DateTime(2025, 10, 12, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f") },
					{ new Guid("99999999-9999-9999-9999-999999999999"), "Tháng tốt — cân nhắc tăng tiết kiệm 10%", new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), null, new DateTime(2025, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 120.00m, 3000.00m, new DateTime(2025, 10, 10, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") }
				});

			migrationBuilder.InsertData(
				table: "Transactions",
				columns: new[] { "Id", "Amount", "CategoryId", "CreatedAt", "DeletedAt", "Description", "TransactionDate", "UpdatedAt", "UserId" },
				values: new object[,]
				{
					{ new Guid("66666666-6666-6666-6666-666666666666"), 45.75m, new Guid("33333333-3333-3333-3333-333333333333"), new DateTime(2025, 10, 1, 12, 0, 0, 0, DateTimeKind.Utc), null, "Cửa hàng tạp hóa", new DateTime(2025, 10, 1, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 1, 12, 0, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") },
					{ new Guid("77777777-7777-7777-7777-777777777777"), 3000.00m, new Guid("44444444-4444-4444-4444-444444444444"), new DateTime(2025, 10, 1, 8, 30, 0, 0, DateTimeKind.Utc), null, "Lương tháng 10", new DateTime(2025, 10, 1, 8, 30, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 1, 8, 30, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") },
					{ new Guid("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"), 12.50m, new Guid("11111111-1111-1111-1111-111111111111"), new DateTime(2025, 10, 3, 14, 15, 0, 0, DateTimeKind.Utc), null, "Taxi đến sân bay", new DateTime(2025, 10, 3, 14, 15, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 3, 14, 15, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") },
					{ new Guid("cccccccc-cccc-cccc-cccc-cccccccccccc"), 85.00m, new Guid("22222222-2222-2222-2222-222222222222"), new DateTime(2025, 9, 15, 10, 0, 0, 0, DateTimeKind.Utc), null, "Khám bệnh tại phòng khám", new DateTime(2025, 9, 15, 10, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 9, 15, 10, 0, 0, 0, DateTimeKind.Utc), new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f") },
					{ new Guid("dddddddd-dddd-dddd-dddd-dddddddddddd"), 500.00m, new Guid("12121212-1212-1212-1212-121212121212"), new DateTime(2025, 10, 2, 16, 0, 0, 0, DateTimeKind.Utc), null, "Thanh toán dự án tự do", new DateTime(2025, 10, 2, 16, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 2, 16, 0, 0, 0, DateTimeKind.Utc), new Guid("e1a6789d-0bf1-4e3c-9b8e-dd3a296f7c7f") }
				});

			migrationBuilder.InsertData(
				table: "Budgets",
				columns: new[] { "Id", "CategoryId", "CreatedAt", "DeletedAt", "LimitAmount", "Month", "UpdatedAt", "UserId" },
				values: new object[] { new Guid("88888888-8888-8888-8888-888888888888"), new Guid("55555555-5555-5555-5555-555555555555"), new DateTime(2025, 9, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, 200.00m, new DateTime(2025, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2025, 9, 1, 0, 0, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") });

			migrationBuilder.InsertData(
				table: "Transactions",
				columns: new[] { "Id", "Amount", "CategoryId", "CreatedAt", "DeletedAt", "Description", "TransactionDate", "UpdatedAt", "UserId" },
				values: new object[] { new Guid("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), 19.99m, new Guid("55555555-5555-5555-5555-555555555555"), new DateTime(2025, 10, 5, 9, 0, 0, 0, DateTimeKind.Utc), null, "Đăng ký dịch vụ streaming", new DateTime(2025, 10, 5, 9, 0, 0, 0, DateTimeKind.Utc), new DateTime(2025, 10, 5, 9, 0, 0, 0, DateTimeKind.Utc), new Guid("09097277-2705-40c2-bce5-51dbd1f4c1e6") });

			migrationBuilder.CreateIndex(
				name: "IX_AspNetRoleClaims_RoleId",
				table: "AspNetRoleClaims",
				column: "RoleId");

			migrationBuilder.CreateIndex(
				name: "RoleNameIndex",
				table: "AspNetRoles",
				column: "NormalizedName",
				unique: true,
				filter: "[NormalizedName] IS NOT NULL");

			migrationBuilder.CreateIndex(
				name: "IX_AspNetUserClaims_UserId",
				table: "AspNetUserClaims",
				column: "UserId");

			migrationBuilder.CreateIndex(
				name: "IX_AspNetUserLogins_UserId",
				table: "AspNetUserLogins",
				column: "UserId");

			migrationBuilder.CreateIndex(
				name: "IX_AspNetUserRoles_RoleId",
				table: "AspNetUserRoles",
				column: "RoleId");

			migrationBuilder.CreateIndex(
				name: "EmailIndex",
				table: "AspNetUsers",
				column: "NormalizedEmail");

			migrationBuilder.CreateIndex(
				name: "UserNameIndex",
				table: "AspNetUsers",
				column: "NormalizedUserName",
				unique: true,
				filter: "[NormalizedUserName] IS NOT NULL");

			migrationBuilder.CreateIndex(
				name: "IX_Budgets_CategoryId",
				table: "Budgets",
				column: "CategoryId");

			migrationBuilder.CreateIndex(
				name: "IX_Budgets_UserId",
				table: "Budgets",
				column: "UserId");

			migrationBuilder.CreateIndex(
				name: "IX_Categories_UserId",
				table: "Categories",
				column: "UserId");

			migrationBuilder.CreateIndex(
				name: "IX_Reports_UserId",
				table: "Reports",
				column: "UserId");

			migrationBuilder.CreateIndex(
				name: "IX_Transactions_CategoryId",
				table: "Transactions",
				column: "CategoryId");

			migrationBuilder.CreateIndex(
				name: "IX_Transactions_UserId",
				table: "Transactions",
				column: "UserId");
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "AspNetRoleClaims");

			migrationBuilder.DropTable(
				name: "AspNetUserClaims");

			migrationBuilder.DropTable(
				name: "AspNetUserLogins");

			migrationBuilder.DropTable(
				name: "AspNetUserRoles");

			migrationBuilder.DropTable(
				name: "AspNetUserTokens");

			migrationBuilder.DropTable(
				name: "Budgets");

			migrationBuilder.DropTable(
				name: "Reports");

			migrationBuilder.DropTable(
				name: "Transactions");

			migrationBuilder.DropTable(
				name: "AspNetRoles");

			migrationBuilder.DropTable(
				name: "Categories");

			migrationBuilder.DropTable(
				name: "AspNetUsers");
		}
	}
}
