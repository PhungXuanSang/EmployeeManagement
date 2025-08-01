using Microsoft.EntityFrameworkCore;
using MyWeb.Models; // Assuming the models are in the MyWeb.Models namespace

namespace MyWeb.Data
{


    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Salary> Salaries { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<Department> Departments { get; set; }
        public DbSet<Employee> Employees { get; set; } // Assuming Employee model exists
        public DbSet<UserAccount> UserAccounts { get; set; }
        public DbSet<LeaveRequest> LeaveRequests { get; set; }

       protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);

    // Enum conversion
    modelBuilder.Entity<Employee>()
        .Property(e => e.Position)
        .HasConversion<string>();

    modelBuilder.Entity<UserAccount>()
        .Property(e => e.Role)
        .HasConversion<string>();

    // UserAccount → Employee: 1:1 hoặc 1:N tùy bạn
    modelBuilder.Entity<UserAccount>()
        .HasOne(u => u.Employee)
        .WithOne(e => e.UserAccount)
        .HasForeignKey<UserAccount>(u => u.EmployeeId)
        .IsRequired(true);
     
        // .OnDelete(DeleteBehavior.Cascade);

    // Seed Departments
    modelBuilder.Entity<Department>().HasData(
        new Department { Id = 1, Name = "Phòng Nhân sự", Description = "Quản lý nhân sự và tuyển dụng" },
        new Department { Id = 2, Name = "Phòng Kỹ thuật", Description = "Phát triển và bảo trì hệ thống" },
        new Department { Id = 3, Name = "Phòng Kinh doanh", Description = "Quản lý kinh doanh và bán hàng" }
    );

    // Seed Admin Employee
    modelBuilder.Entity<Employee>().HasData(
        new Employee
        {
            Id = 1, // bắt buộc chỉ định Id khi seed
            FullName = "Admin User",
            Code = "ADMIN001",
            Email = "admin@example.com",
            PhoneNumber = "0123456789",
            Position = Position.Manager,
            BaseSalary = 20000000,
            DepartmentId = 1
        }
    );
    string passHash = BCrypt.Net.BCrypt.HashPassword("admin123");
    // Seed Admin Account
    modelBuilder.Entity<UserAccount>().HasData(
        new UserAccount
        {
            Id = 1, // chỉ định Id
            Username = "admin",
            PasswordHash =passHash, // nên mã hóa sau
            EmployeeId = 1,
            IsAdmin = true,
            Role = UserRole.Admin // nếu bạn có enum UserRole
        }
    );
}

}
}