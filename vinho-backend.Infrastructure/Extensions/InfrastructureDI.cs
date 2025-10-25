using Hangfire;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Domain.Entities;
using vinho_backend.Infrastructure.Services.AIs;
using vinho_backend.Infrastructure.Services.Emails;
using vinho_backend.Infrastructure.Services.RAGs;
using vinho_backend.Infrastructure.Services.Reports;
using vinho_backend.Persistence.DBContext;
using vinho_backend.Persistence.Repositories;

namespace vinho_backend.Infrastructure.Extensions
{
	public static class InfrastructureDI
	{
		public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
		{
			// 1. Đăng ký tường minh các dịch vụ mà tầng Application phụ thuộc vào.
			// Đây là cách tốt nhất để kết nối các tầng với nhau.
			services.AddScoped<IEmailService, EmailService>();
			services.AddScoped<IEmailTemplateService, EmailTemplateService>();
			services.AddScoped<IAIService, VertexAiService>();
			services.AddSingleton<IVectorSearchService, VertexAiVectorSearchService>();
			// Optionally register HttpClient if you want to inject a shared one:
			services.AddHttpClient<VertexAiVectorSearchService>();
			services.AddSingleton<IEmbeddingService, EmbeddingService>();
			// optional: shared HttpClient from factory
			services.AddHttpClient<EmbeddingService>();
			// register transaction indexing service(uses Hangfire IBackgroundJobClient)
			services.AddScoped<ITransactionIndexingService, TransactionIndexingService>();
			services.AddScoped<IRagChatService, RagChatService>();

			// Register report job service
			services.AddScoped<IReportJobService, ReportJobService>();
			services.AddScoped<IReportSuggestionFiller, ReportSuggestionFiller>();

			// 2. Sử dụng đăng ký theo quy ước cho các dịch vụ/repository chỉ dùng NỘI BỘ trong tầng này.
			var persistenceAssembly = typeof(GenericRepository<>).Assembly;
			services.RegisterServicesByConvention(persistenceAssembly);

			// 3. Đảm bảo GenericRepository vẫn được đăng ký (vì nó là generic type)
			// Nếu đã có trong RegisterServicesByConvention thì không cần, nhưng để tường minh thì nên giữ lại.
			services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

			// DBContext
			var connectionString = configuration["DATABASE_CONNECTION_STRING"];
			if (string.IsNullOrWhiteSpace(connectionString))
			{
				throw new InvalidOperationException("DATABASE_CONNECTION_STRING is not configured.");
			}
			services.AddDbContext<ViNhoDBContext>(options =>
				options.UseSqlServer(connectionString));

			// - Identity
			services.AddIdentity<User, IdentityRole<Guid>>(options =>
			{
				options.Password.RequireDigit = true;
				options.Password.RequiredLength = 8;
				options.Password.RequireNonAlphanumeric = true;
				options.Password.RequireUppercase = true;
				options.Password.RequireLowercase = true;
				options.Password.RequiredUniqueChars = 1;
				options.User.RequireUniqueEmail = true;
			})
			.AddEntityFrameworkStores<ViNhoDBContext>()
			.AddDefaultTokenProviders();

			services.Configure<DataProtectionTokenProviderOptions>(options =>
			{
				options.TokenLifespan = TimeSpan.FromHours(24);
			});

			services.Configure<IdentityOptions>(options =>
			{
				options.User.AllowedUserNameCharacters =
					"abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+đĐăĂâÂêÊôÔơƠưƯ" +
					"áàảãạấầẩẫậắằẳẵặéèẻẽẹếềểễệíìỉĩịóòỏõọốồổỗộớờởỡợúùủũụứừửữựýỳỷỹỵ" +
					"ÁÀẢÃẠẤẦẨẪẬẮẰẲẴẶÉÈẺẼẸẾỀỂỄỆÍÌỈĨỊÓÒỎÕỌỐỒỔỖỘỚỜỞỠỢÚÙỦŨỤỨỪỬỮỰÝỲỶỸỴ";
			});

			// CORS
			var webUrl = configuration["Front-end:Android-app"] ?? throw new Exception("Missing Android app url!!");
			services.AddCors(options =>
			{
				options.AddPolicy("AllowFrontend", builder =>
				{
					builder
						.WithOrigins(webUrl)
						.AllowAnyHeader()
						.AllowAnyMethod()
						.AllowCredentials();
				});
			});

			// Add hangfire client
			services.AddHangfire(config =>
			{
				config
				.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
				.UseSimpleAssemblyNameTypeSerializer()
				.UseRecommendedSerializerSettings()
				.UseSqlServerStorage(connectionString);
			});
			// Add hangfire server
			services.AddHangfireServer();

			// Register startup scheduler that will schedule recurring jobs
			services.AddHostedService<StartupJobScheduler>();

			return services;
		}
	}
}
