using ClosedXML.Excel;
using MyWeb.Models;
using System.Data;

namespace MyWeb.Services
{
    public interface IExcelService
    {
        byte[] ExportEmployeesToExcel(IEnumerable<Employee> employees);
        List<Employee> ImportEmployeesFromExcel(Stream fileStream);
    }

    public class ExcelService : IExcelService
    {
        public byte[] ExportEmployeesToExcel(IEnumerable<Employee> employees)
        {
            using (var workbook = new XLWorkbook())
            {
                var worksheet = workbook.Worksheets.Add("Employees");

                // Thêm header
                worksheet.Cell(1, 1).Value = "Mã nhân viên";
                worksheet.Cell(1, 2).Value = "Họ và tên";
                worksheet.Cell(1, 3).Value = "Email";
                worksheet.Cell(1, 4).Value = "Số điện thoại";
                worksheet.Cell(1, 5).Value = "Chức vụ";
                worksheet.Cell(1, 6).Value = "Lương cơ bản";
                worksheet.Cell(1, 7).Value = "Phụ cấp";
                worksheet.Cell(1, 8).Value = "Phòng ban";

                // Style cho header
                var headerRow = worksheet.Row(1);
                headerRow.Style.Font.Bold = true;
                headerRow.Style.Fill.BackgroundColor = XLColor.LightGray;

                // Thêm dữ liệu
                int row = 2;
                foreach (var employee in employees)
                {
                    worksheet.Cell(row, 1).Value = employee.Code;
                    worksheet.Cell(row, 2).Value = employee.FullName;
                    worksheet.Cell(row, 3).Value = employee.Email;
                    worksheet.Cell(row, 4).Value = employee.PhoneNumber;
                    worksheet.Cell(row, 5).Value = employee.Position.ToString();
                    worksheet.Cell(row, 6).Value = employee.BaseSalary;
                    // worksheet.Cell(row, 7).Value = employee.Allowance;
                    worksheet.Cell(row, 7).Value = employee.Department?.Name ?? "";

                    // Format cột tiền tệ
                    worksheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0";
                    // worksheet.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
                    
                    row++;
                }

                // Auto-fit columns
                worksheet.Columns().AdjustToContents();

                // Add border
                var dataRange = worksheet.Range(1, 1, row - 1, 8);
                dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    return stream.ToArray();
                }
            }
        }

        public List<Employee> ImportEmployeesFromExcel(Stream fileStream)
        {
            var employees = new List<Employee>();

            using (var workbook = new XLWorkbook(fileStream))
            {
                var worksheet = workbook.Worksheet(1);
                var rows = worksheet.RowsUsed().Skip(1); // Skip header row

                foreach (var row in rows)
                {
                    try
                    {
                        var employee = new Employee
                        {
                            Code = row.Cell(1).GetString(),
                            FullName = row.Cell(2).GetString(),
                            Email = row.Cell(3).GetString(),
                            PhoneNumber = row.Cell(4).GetString(),
                            Position = Enum.Parse<Position>(row.Cell(5).GetString()),
                            BaseSalary = decimal.Parse(row.Cell(6).GetString().Replace(",", "")),
                            // Allowance = decimal.Parse(row.Cell(7).GetString().Replace(",", "")),
                            CreatedAt = DateTime.UtcNow,
                            UpdatedAt = DateTime.UtcNow
                        };

                        employees.Add(employee);
                    }
                    catch (Exception)
                    {
                        // Skip invalid rows
                        continue;
                    }
                }
            }

            return employees;
        }
    }
} 