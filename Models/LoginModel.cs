using System.ComponentModel.DataAnnotations;

namespace MyWeb.Models
{
public class LoginModel
  {
      [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
      public string Username { get; set; }

      [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
      [MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự")]
      public string Password { get; set; }
  }
}