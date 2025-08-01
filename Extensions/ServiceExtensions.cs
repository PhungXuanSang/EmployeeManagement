using Microsoft.EntityFrameworkCore;
using MyWeb.Data;
using MyWeb.Services;

namespace MyWeb.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddCustomServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Cấu hình DbContext
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            services.AddDbContext<AppDbContext>(options =>
                options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

            // Đăng ký các dịch vụ
            services.AddScoped<IExcelService, ExcelService>();

            return services;
        }
    }
}