using System.ComponentModel.DataAnnotations;

namespace UniRead.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        public string SchoolEmail { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        public string Password { get; set; }

        public bool RememberMe { get; set; }
        public string ReturnUrl { get; set; }

        public string ErrorTitle { get; set; }
        public string ErrorDetail { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Required.")]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Required.")]
        [StringLength(50)]
        public string LastName { get; set; }

        [StringLength(1)]
        public string MiddleInitial { get; set; }

        [Required(ErrorMessage = "Email is required.")]
        [RegularExpression(@"^[^@\s]+@[gG][mM][aA][iI][lL]\.[cC][oO][mM]$", ErrorMessage = "Use an @gmail.com address.")]
        [StringLength(150)]
        public string SchoolEmail { get; set; }

        [Required(ErrorMessage = "Required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "At least 8 characters.")]
        public string Password { get; set; }

        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; }

        public bool AgreeToTerms { get; set; }

        public string ErrorTitle { get; set; }
        public string ErrorDetail { get; set; }
    }

    public class VerifyEmailViewModel
    {
        public string Email { get; set; }
        public bool IsVerified { get; set; }
        public string MessageTitle { get; set; }
        public string Message { get; set; }
        public bool MessageIsError { get; set; }
    }

    public class ProfileForm
    {
        [Required(ErrorMessage = "Required.")]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required(ErrorMessage = "Required.")]
        [StringLength(50)]
        public string LastName { get; set; }
    }

    public class ChangePasswordForm
    {
        [Required(ErrorMessage = "Required.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "At least 8 characters.")]
        public string NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Passwords do not match.")]
        public string ConfirmNewPassword { get; set; }
    }

    public class ManageViewModel
    {
        public ManageViewModel()
        {
            Profile = new ProfileForm();
            Password = new ChangePasswordForm();
        }

        public ProfileForm Profile { get; set; }
        public ChangePasswordForm Password { get; set; }
        public string SchoolEmail { get; set; }
        public string ProfilePhotoPath { get; set; }
        public string Initials { get; set; }
    }
}
