using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using vinho_backend.Domain.Bases;
using vinho_backend.Domain.Entities;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Persistence.DBContext
{
	public partial class ViNhoDBContext : IdentityDbContext<User, IdentityRole<Guid>, Guid>
	{
		public ViNhoDBContext() { }
		public ViNhoDBContext(DbContextOptions<ViNhoDBContext> options) : base(options) { }

		public DbSet<Category> Categories { get; set; } = null!;
		public DbSet<Transaction> Transactions { get; set; } = null!;
		public DbSet<Budget> Budgets { get; set; } = null!;
		public DbSet<Report> Reports { get; set; } = null!;
		public DbSet<Conversation> Conversations { get; set; } = null!;
		public DbSet<Message> Messages { get; set; } = null!;

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			base.OnModelCreating(modelBuilder);

			// Apply global query filter for soft-delete entities (DeletedAt == null)
			var softDeleteInterface = typeof(ISoftDeleteEntity);
			var entityTypes = modelBuilder.Model.GetEntityTypes()
				.Where(t => !t.IsOwned() && t.ClrType != null && softDeleteInterface.IsAssignableFrom(t.ClrType))
				.ToList();

			foreach (var et in entityTypes)
			{
				var clrType = et.ClrType!;
				// Build lambda: (e) => EF.Property<DateTime?>(e, "DeletedAt") == null
				var parameter = Expression.Parameter(clrType, "e");
				var efPropertyMethod = typeof(EF).GetMethod(nameof(EF.Property), new[] { typeof(object), typeof(string) })!
					.MakeGenericMethod(typeof(DateTime?));
				var deletedAtProperty = Expression.Call(efPropertyMethod, parameter, Expression.Constant(nameof(ISoftDeleteEntity.DeletedAt)));
				var compareNull = Expression.Equal(deletedAtProperty, Expression.Constant(null, typeof(DateTime?)));
				var lambda = Expression.Lambda(compareNull, parameter);

				modelBuilder.Entity(clrType).HasQueryFilter(lambda);
			}

			// user relations
			modelBuilder.Entity<User>()
				.HasMany(u => u.Categories)
				.WithOne(c => c.User)
				.HasForeignKey(c => c.UserId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<User>()
				.HasMany(u => u.Transactions)
				.WithOne(t => t.User)
				.HasForeignKey(t => t.UserId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<User>()
				.HasMany(u => u.Budgets)
				.WithOne(b => b.User)
				.HasForeignKey(b => b.UserId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<User>()
				.HasMany(u => u.Reports)
				.WithOne(r => r.User)
				.HasForeignKey(r => r.UserId)
				.OnDelete(DeleteBehavior.Cascade);

			// conversation relations (user -> conversations)
			modelBuilder.Entity<User>()
				.HasMany(u => u.Conversations)
				.WithOne(c => c.User)
				.HasForeignKey(c => c.UserId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<Conversation>()
				.HasOne(c => c.User)
				.WithMany(u => u.Conversations)
				.HasForeignKey(c => c.UserId)
				.OnDelete(DeleteBehavior.Cascade);

			// conversation -> messages
			modelBuilder.Entity<Conversation>()
				.HasMany(c => c.Messages)
				.WithOne(m => m.Conversation)
				.HasForeignKey(m => m.ConversationId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<Message>()
				.HasOne(m => m.Conversation)
				.WithMany(c => c.Messages)
				.HasForeignKey(m => m.ConversationId)
				.OnDelete(DeleteBehavior.Cascade);

			// category relations
			modelBuilder.Entity<Category>()
				.HasMany(c => c.Transactions)
				.WithOne(t => t.Category)
				.HasForeignKey(t => t.CategoryId)
				.OnDelete(DeleteBehavior.Restrict);
			modelBuilder.Entity<Category>()
				.HasMany(c => c.Budgets)
				.WithOne(b => b.Category)
				.HasForeignKey(b => b.CategoryId)
				.OnDelete(DeleteBehavior.Restrict);

			// transaction relations
			modelBuilder.Entity<Transaction>()
				.HasOne(t => t.User)
				.WithMany(u => u.Transactions)
				.HasForeignKey(t => t.UserId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<Transaction>()
				.HasOne(t => t.Category)
				.WithMany(c => c.Transactions)
				.HasForeignKey(t => t.CategoryId)
				.OnDelete(DeleteBehavior.Restrict);

			// budget relations
			modelBuilder.Entity<Budget>()
				.HasOne(b => b.User)
				.WithMany(u => u.Budgets)
				.HasForeignKey(b => b.UserId)
				.OnDelete(DeleteBehavior.Cascade);
			modelBuilder.Entity<Budget>()
				.HasOne(b => b.Category)
				.WithMany(c => c.Budgets)
				.HasForeignKey(b => b.CategoryId)
				.OnDelete(DeleteBehavior.Restrict);

			// report relations
			modelBuilder.Entity<Report>()
				.HasOne(r => r.User)
				.WithMany(u => u.Reports)
				.HasForeignKey(r => r.UserId)
				.OnDelete(DeleteBehavior.Cascade);

			// DateOnly conversion
			modelBuilder.Entity<Budget>()
				.Property(e => e.Month)
				.HasConversion(
					v => v.ToDateTime(TimeOnly.MinValue), // Convert DateOnly -> DateTime for DB
					v => DateOnly.FromDateTime(v)         // Convert DateTime -> DateOnly for entity
				);
			modelBuilder.Entity<Report>()
				.Property(e => e.Month)
				.HasConversion(
					v => v.ToDateTime(TimeOnly.MinValue), // Convert DateOnly -> DateTime for DB
					v => DateOnly.FromDateTime(v)         // Convert DateTime -> DateOnly for entity
				);

			// Decimal precision
			modelBuilder.Entity<Budget>()
				.Property(e => e.LimitAmount)
				.HasPrecision(18, 2);
			modelBuilder.Entity<Transaction>()
				.Property(e => e.Amount)
				.HasPrecision(18, 2);
			modelBuilder.Entity<Report>()
				.Property(e => e.TotalIncome)
				.HasPrecision(18, 2);
			modelBuilder.Entity<Report>()
				.Property(e => e.TotalExpense)
				.HasPrecision(18, 2);

			// Enumeration as string
			modelBuilder.Entity<Category>()
				.Property(e => e.Type)
				.HasConversion<string>();
			modelBuilder.Entity<Message>()
				.Property(e => e.Sender)
				.HasConversion<string>();

			// -----------------------
			// Seed data for all entities
			// -----------------------
			// Deterministic GUIDs used to wire relations
			modelBuilder.Entity<IdentityRole<Guid>>().HasData(SeedingRoles());
			modelBuilder.Entity<User>().HasData(SeedingUsers());
			modelBuilder.Entity<IdentityUserRole<Guid>>().HasData(SeedingUserRoles());

			// local ids used in non-user seeds (must match SeedingUsers GUIDs)
			var userAdminId = Guid.Parse("33f41895-b601-4aa1-8dc4-8229a9d07008");
			var userDemoId = Guid.Parse("09097277-2705-40c2-bce5-51dbd1f4c1e6");
			var userAnotherId = Guid.Parse("E1A6789D-0BF1-4E3C-9B8E-DD3A296F7C7F");

			var categoryFoodId = Guid.Parse("33333333-3333-3333-3333-333333333333");           // global expense
			var categorySalaryId = Guid.Parse("44444444-4444-4444-4444-444444444444");         // global income
			var categoryEntertainmentId = Guid.Parse("55555555-5555-5555-5555-555555555555");  // user-specific expense

			// Additional categories (translated / extra seeds)
			var categoryTransportId = Guid.Parse("11111111-1111-1111-1111-111111111111");       // "Di chuyển"
			var categoryHealthId = Guid.Parse("22222222-2222-2222-2222-222222222222");          // "Sức khỏe"
			var categoryFreelanceId = Guid.Parse("12121212-1212-1212-1212-121212121212");       // "Thu nhập tự do"

			var transaction1Id = Guid.Parse("66666666-6666-6666-6666-666666666666");
			var transaction2Id = Guid.Parse("77777777-7777-7777-7777-777777777777");
			var transaction3Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

			// Additional transactions
			var transaction4Id = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
			var transaction5Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
			var transaction6Id = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");

			var budget1Id = Guid.Parse("88888888-8888-8888-8888-888888888888");
			var budget2Id = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"); // extra budget
			var report1Id = Guid.Parse("99999999-9999-9999-9999-999999999999");
			var report2Id = Guid.Parse("99999999-9999-9999-9999-000000000000"); // extra report

			// Categories (Type enum stored as string due to conversion)
			// Existing categories translated to Vietnamese
			modelBuilder.Entity<Category>().HasData(
				new
				{
					Id = categoryFoodId,
					UserId = (Guid?)null,
					Name = "Ăn uống",
					Description = "Thực phẩm & tạp hóa",
					Type = CategoryType.Expense,
					CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = categorySalaryId,
					UserId = (Guid?)null,
					Name = "Lương",
					Description = "Lương chính / thu nhập",
					Type = CategoryType.Income,
					CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = categoryEntertainmentId,
					UserId = (Guid?)userDemoId,
					Name = "Giải trí",
					Description = "Phim, trò chơi, dịch vụ đăng ký",
					Type = CategoryType.Expense,
					CreatedAt = new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 1, 2, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				// New translated / additional categories
				new
				{
					Id = categoryTransportId,
					UserId = (Guid?)null,
					Name = "Di chuyển",
					Description = "Taxi, xe buýt, xăng, giao thông",
					Type = CategoryType.Expense,
					CreatedAt = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = categoryHealthId,
					UserId = (Guid?)null,
					Name = "Sức khỏe",
					Description = "Chi phí khám chữa bệnh, thuốc men",
					Type = CategoryType.Expense,
					CreatedAt = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 3, 1, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = categoryFreelanceId,
					UserId = (Guid?)null,
					Name = "Thu nhập tự do",
					Description = "Thu nhập từ hợp đồng/việc tự do",
					Type = CategoryType.Income,
					CreatedAt = new DateTime(2025, 4, 1, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 4, 1, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				}
			);

			// Transactions (translated descriptions + extra seeds)
			modelBuilder.Entity<Transaction>().HasData(
				new
				{
					Id = transaction1Id,
					UserId = userDemoId,
					CategoryId = categoryFoodId,
					Amount = 45.75m,
					Description = "Cửa hàng tạp hóa",
					IsAddedToReports = true,
					IsNotificationEnabled = false,
					TransactionDate = new DateTime(2025, 10, 1, 12, 0, 0, DateTimeKind.Utc),
					CreatedAt = new DateTime(2025, 10, 1, 12, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 1, 12, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = transaction2Id,
					UserId = userDemoId,
					CategoryId = categorySalaryId,
					Amount = 3000.00m,
					Description = "Lương tháng 10",
					IsAddedToReports = true,
					IsNotificationEnabled = false,
					TransactionDate = new DateTime(2025, 10, 1, 8, 30, 0, DateTimeKind.Utc),
					CreatedAt = new DateTime(2025, 10, 1, 8, 30, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 1, 8, 30, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = transaction3Id,
					UserId = userDemoId,
					CategoryId = categoryEntertainmentId,
					Amount = 19.99m,
					Description = "Đăng ký dịch vụ streaming",
					IsAddedToReports = true,
					IsNotificationEnabled = false,
					TransactionDate = new DateTime(2025, 10, 5, 9, 0, 0, DateTimeKind.Utc),
					CreatedAt = new DateTime(2025, 10, 5, 9, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 5, 9, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				// extra transactions
				new
				{
					Id = transaction4Id,
					UserId = userDemoId,
					CategoryId = categoryTransportId,
					Amount = 12.50m,
					Description = "Taxi đến sân bay",
					IsAddedToReports = true,
					IsNotificationEnabled = false,
					TransactionDate = new DateTime(2025, 10, 3, 14, 15, 0, DateTimeKind.Utc),
					CreatedAt = new DateTime(2025, 10, 3, 14, 15, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 3, 14, 15, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = transaction5Id,
					UserId = userAnotherId,
					CategoryId = categoryHealthId,
					Amount = 85.00m,
					Description = "Khám bệnh tại phòng khám",
					IsAddedToReports = true,
					IsNotificationEnabled = false,
					TransactionDate = new DateTime(2025, 9, 15, 10, 0, 0, DateTimeKind.Utc),
					CreatedAt = new DateTime(2025, 9, 15, 10, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 9, 15, 10, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = transaction6Id,
					UserId = userAnotherId,
					CategoryId = categoryFreelanceId,
					Amount = 500.00m,
					Description = "Thanh toán dự án tự do",
					IsAddedToReports = true,
					IsNotificationEnabled = false,
					TransactionDate = new DateTime(2025, 10, 2, 16, 0, 0, DateTimeKind.Utc),
					CreatedAt = new DateTime(2025, 10, 2, 16, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 2, 16, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				}
			);

			// Budgets
			// Note: Budget.Month is stored as DateTime in the DB due to the conversion configured earlier.
			modelBuilder.Entity<Budget>().HasData(
				new
				{
					Id = budget1Id,
					UserId = userDemoId,
					CategoryId = categoryEntertainmentId,
					LimitAmount = 200.00m,
					Month = DateOnly.FromDateTime(new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc)),
					CreatedAt = new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 9, 1, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = budget2Id,
					UserId = userDemoId,
					CategoryId = categoryTransportId,
					LimitAmount = 150.00m,
					Month = DateOnly.FromDateTime(new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc)),
					CreatedAt = new DateTime(2025, 9, 5, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 9, 5, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				}
			);

			// Reports
			// Note: Report.Month is stored as DateTime in the DB due to the conversion configured earlier.
			modelBuilder.Entity<Report>().HasData(
				new
				{
					Id = report1Id,
					UserId = userDemoId,
					Month = DateOnly.FromDateTime(new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc)),
					AISuggestion = "Tháng tốt — cân nhắc tăng tiết kiệm 10%",
					TotalIncome = 3000.00m,
					TotalExpense = 120.00m,
					CreatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				},
				new
				{
					Id = report2Id,
					UserId = userAnotherId,
					Month = DateOnly.FromDateTime(new DateTime(2025, 10, 1, 0, 0, 0, DateTimeKind.Utc)),
					AISuggestion = "Chi tiêu cao cho sức khỏe — xem xét quỹ khẩn cấp",
					TotalIncome = 500.00m,
					TotalExpense = 85.00m,
					CreatedAt = new DateTime(2025, 10, 12, 0, 0, 0, DateTimeKind.Utc),
					UpdatedAt = new DateTime(2025, 10, 12, 0, 0, 0, DateTimeKind.Utc),
					DeletedAt = (DateTime?)null
				}
			);

			OnModelCreatingPartial(modelBuilder);
		}

		private ICollection<IdentityUserRole<Guid>> SeedingUserRoles()
		{
			return new List<IdentityUserRole<Guid>>
			{
				new IdentityUserRole<Guid>
				{
					UserId = Guid.Parse("33f41895-b601-4aa1-8dc4-8229a9d07008"),
					RoleId = Guid.Parse("3631e38b-60dd-4d1a-af7f-a26f21c2ef82")
				},
				new IdentityUserRole<Guid>
				{
					UserId = Guid.Parse("09097277-2705-40c2-bce5-51dbd1f4c1e6"),
					RoleId = Guid.Parse("51ef7e08-ff07-459b-8c55-c7ebac505103")
				},
				new IdentityUserRole<Guid>
				{
					UserId = Guid.Parse("E1A6789D-0BF1-4E3C-9B8E-DD3A296F7C7F"),
					RoleId = Guid.Parse("51ef7e08-ff07-459b-8c55-c7ebac505103")
				}
			};
		}

		private ICollection<User> SeedingUsers()
		{
			var hasher = new PasswordHasher<User>();

			var admin = new User
			{
				Id = Guid.Parse("33f41895-b601-4aa1-8dc4-8229a9d07008"),
				UserName = "admin",
				NormalizedUserName = "ADMIN",
				Email = "admin@example.com",
				NormalizedEmail = "ADMIN@EXAMPLE.COM",
				EmailConfirmed = true,
				SecurityStamp = "seed-4",
				ConcurrencyStamp = "seed-5",
				CreatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc),
				UpdatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc)
			};
			admin.PasswordHash = hasher.HashPassword(admin, "12345aA@");

			var user = new User
			{
				Id = Guid.Parse("09097277-2705-40c2-bce5-51dbd1f4c1e6"),
				UserName = "user",
				NormalizedUserName = "USER",
				Email = "user@example.com",
				NormalizedEmail = "USER@EXAMPLE.COM",
				EmailConfirmed = true,
				SecurityStamp = "seed-6",
				ConcurrencyStamp = "seed-7",
				CreatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc),
				UpdatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc)
			};
			user.PasswordHash = hasher.HashPassword(user, "12345aA@");

			var anotherUser = new User
			{
				Id = Guid.Parse("E1A6789D-0BF1-4E3C-9B8E-DD3A296F7C7F"),
				UserName = "anotheruser",
				NormalizedUserName = "ANOTHERUSER",
				Email = "anotheruser@example.com",
				NormalizedEmail = "ANOTHERUSER@EXAMPLE.COM",
				EmailConfirmed = true,
				SecurityStamp = "seed-8",
				ConcurrencyStamp = "seed-9",
				CreatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc),
				UpdatedAt = new DateTime(2025, 10, 10, 0, 0, 0, DateTimeKind.Utc)
			};
			anotherUser.PasswordHash = hasher.HashPassword(anotherUser, "12345aA@");

			return new List<User> { admin, user, anotherUser };
		}

		private ICollection<IdentityRole<Guid>> SeedingRoles()
		{
			return new List<IdentityRole<Guid>>()
			{
				new IdentityRole<Guid>
				{
					Id = Guid.Parse("3631e38b-60dd-4d1a-af7f-a26f21c2ef82"),
					Name = "admin",
					NormalizedName = "ADMIN",
					ConcurrencyStamp = "seed-1"
				},
				new IdentityRole<Guid>
				{
					Id = Guid.Parse("51ef7e08-ff07-459b-8c55-c7ebac505103"),
					Name = "user",
					NormalizedName = "USER",
					ConcurrencyStamp = "seed-2"
				}
			};
		}

		partial void OnModelCreatingPartial(ModelBuilder modelBuilder);

		// -----------------------------
		// Audit and Soft Delete Handling
		// -----------------------------
		private void UpdateAuditAndSoftDeleteFields()
		{
			var now = DateTime.UtcNow;

			foreach (var entry in ChangeTracker.Entries())
			{
				if (entry.Entity is ISoftDeleteEntity softDeleteEntity)
				{
					if (entry.State == EntityState.Deleted)
					{
						entry.State = EntityState.Modified;
						softDeleteEntity.DeletedAt = now;
					}
					else if (entry.State == EntityState.Added)
					{
						softDeleteEntity.DeletedAt = null;
					}
				}

				if (entry.Entity is IAuditableEntity auditableEntity)
				{
					if (entry.State == EntityState.Added)
					{
						auditableEntity.CreatedAt = now;
						auditableEntity.UpdatedAt = now;
					}
					else if (entry.State == EntityState.Modified)
					{
						auditableEntity.UpdatedAt = now;
					}
				}
			}
		}

		public override int SaveChanges()
		{
			UpdateAuditAndSoftDeleteFields();
			return base.SaveChanges();
		}

		public override int SaveChanges(bool acceptAllChangesOnSuccess)
		{
			UpdateAuditAndSoftDeleteFields();
			return base.SaveChanges(acceptAllChangesOnSuccess);
		}

		public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
		{
			UpdateAuditAndSoftDeleteFields();
			return base.SaveChangesAsync(cancellationToken);
		}

		public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
		{
			UpdateAuditAndSoftDeleteFields();
			return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
		}
	}
}
