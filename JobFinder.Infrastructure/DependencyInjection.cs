using JobFinder.Application.Interfaces;
using JobFinder.Domain.Entities;
using JobFinder.Infrastructure.Persistence;
using JobFinder.Infrastructure.Services;
using JobFinder.Infrastructure.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Identity.Core;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobFinder.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // ─── 1. Bind settings from configuration ───────────────────
            services.Configure<JwtSettings>(
                options => configuration.GetSection(JwtSettings.SectionName).Bind(options));
            services.Configure<EmailSettings>(
                options => configuration.GetSection(EmailSettings.SectionName).Bind(options));
            services.Configure<AppSettings>(
                options => configuration.GetSection(AppSettings.SectionName).Bind(options));
            services.Configure<RapidApiSettings>(
                options => configuration.GetSection(RapidApiSettings.SectionName).Bind(options));
            services.Configure<RedisSettings>(
                options => configuration.GetSection(RedisSettings.SectionName).Bind(options));

            // ─── 2. Register the DbContext ─────────────────────────────
            services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("DefaultConnection"),
                    sql => sql.MigrationsAssembly(
                        typeof(ApplicationDbContext).Assembly.FullName)));

            // ─── 3. Configure ASP.NET Core Identity ────────────────────
            services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // Password policy (industry standard)
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Password.RequiredLength = 8;
                options.Password.RequiredUniqueChars = 1;

                // Account lockout (brute-force protection)
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.AllowedForNewUsers = true;

                // User settings
                options.User.RequireUniqueEmail = true;

                // Email confirmation. Note: this option only auto-enforces when
                // signing in via SignInManager; AuthService uses UserManager
                // directly, so it also explicitly checks user.EmailConfirmed
                // in LoginAsync.
                options.SignIn.RequireConfirmedEmail = true;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // ─── 4. Register auth + notification services ──────────────
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IEmailSender, SmtpEmailSender>();
            services.AddScoped<INotificationService, EmailNotificationService>();

            // ─── 5. Distributed cache (Redis, or in-memory fallback) ───
            var redisConnectionString = configuration.GetSection(RedisSettings.SectionName)["ConnectionString"];
            if (!string.IsNullOrWhiteSpace(redisConnectionString))
            {
                services.AddStackExchangeRedisCache(options =>
                {
                    options.Configuration = redisConnectionString;
                    options.InstanceName = configuration.GetSection(RedisSettings.SectionName)["InstanceName"];
                });
            }
            else
            {
                // No Redis configured — fine for local dev / a single instance,
                // but won't share the cache across multiple app instances.
                services.AddDistributedMemoryCache();
            }

            // ─── 6. Register job search (RapidAPI / JSearch) services ──
            // JSearchJobSearchProvider is the real HTTP call; CachedJobSearchProvider
            // wraps it with Redis/memory caching and is what callers resolve via
            // IJobSearchProvider.
            services.AddHttpClient<JSearchJobSearchProvider>((sp, client) =>
            {
                var rapidApiSettings = sp.GetRequiredService<IOptions<RapidApiSettings>>().Value;
                client.BaseAddress = new Uri(rapidApiSettings.BaseUrl);
                client.DefaultRequestHeaders.Add("X-RapidAPI-Key", rapidApiSettings.ApiKey);
                client.DefaultRequestHeaders.Add("X-RapidAPI-Host", rapidApiSettings.Host);
            });
            services.AddScoped<IJobSearchProvider, CachedJobSearchProvider>();
            services.AddScoped<IJobSearchService, JobSearchService>();

            return services;
        }
    }
}
