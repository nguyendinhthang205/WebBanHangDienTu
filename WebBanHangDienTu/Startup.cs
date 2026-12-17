using System;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.WebEncoders;
using WebBanHangDienTu.Services;

namespace WebBanHangDienTu
{
    public class Startup
    {
        public IConfiguration Configuration { get; }

        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            services.Configure<WebEncoderOptions>(options =>
            {
                options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All);
            });

            services.AddControllersWithViews(options =>
            {
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            });

            services.AddDistributedMemoryCache();
            services.AddSession(options =>
            {
                options.Cookie.Name = "NovaTech.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.IdleTimeout = TimeSpan.FromHours(2);
            });

            services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.Cookie.Name = "NovaTech.Auth";
                    options.Cookie.HttpOnly = true;
                    options.LoginPath = "/TaiKhoan/DangNhap";
                    options.AccessDeniedPath = "/TaiKhoan/TuChoi";
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                    options.Events = new CookieAuthenticationEvents
                    {
                        OnValidatePrincipal = async context =>
                        {
                            var username = context.Principal?.Identity?.Name;
                            var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;
                            var authService = context.HttpContext.RequestServices.GetRequiredService<AuthXmlService>();
                            if (!authService.IsPrincipalValid(username, role))
                            {
                                context.RejectPrincipal();
                                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                            }
                        }
                    };
                });

            services.AddAuthorization();

            // Đăng ký tầng Dịch vụ XML, XSD, XSLT, LINQ, RSS & SQL Server
            services.AddSingleton<XmlStore>();
            services.AddScoped<AuthXmlService>();
            services.AddScoped<DanhMucXmlService>();
            services.AddScoped<SanPhamXmlService>();
            services.AddScoped<HoaDonLinqService>();
            services.AddScoped<LiveSearchService>();
            services.AddScoped<SqlXmlService>();
            services.AddScoped<DomXPathService>();
            services.AddScoped<XsltTransformService>();
            services.AddScoped<RssFeedService>();
            services.AddScoped<StorefrontMerchandisingService>();
        }

        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            // Khởi tạo kho App_Data/xml từ Seed ngay khi ứng dụng khởi động
            var store = app.ApplicationServices.GetRequiredService<XmlStore>();
            store.EnsureInitialized();

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
            }

            app.UseStaticFiles();
            app.UseRouting();
            app.UseSession();
            app.UseAuthentication();
            app.UseAuthorization();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapControllerRoute(
                    name: "default",
                    pattern: "{controller=Home}/{action=Index}/{id?}");
            });
        }
    }
}
