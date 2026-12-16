using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UniRead.Data;
using UniRead.Models;
using UniRead.Security;

namespace UniRead.Controllers
{
    public class AccountController : Controller
    {
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;

        public AccountController(IConfiguration config, IWebHostEnvironment env)
        {
            _config = config;
            _env = env;
        }

        [HttpGet]
        public IActionResult Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated) return RedirectToSignedInHome();
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            UserAccount user = UserRepository.GetByEmail(model.SchoolEmail.Trim());
            if (user == null || !PasswordHasher.Verify(model.Password, user.PasswordHash, user.PasswordSalt))
            {
                return LoginError(model, "We couldn't log you in.", "Check your email and password, then try again.");
            }
            if (!user.IsVerified)
            {
                return LoginError(model, "Your account isn't verified yet.", "Open the verification link sent to your email, then log in.");
            }
            if (!user.IsActive)
            {
                return LoginError(model, "This account has been deactivated.", "Contact an administrator if you think this is a mistake.");
            }

            await LoginTicket.SignInAsync(HttpContext, user, model.RememberMe);

            if (user.IsAdmin) return RedirectToAction("Analytics", "Admin");
            if (Url.IsLocalUrl(model.ReturnUrl)) return Redirect(model.ReturnUrl);
            return RedirectToAction("Index", "Browse");
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity.IsAuthenticated) return RedirectToSignedInHome();
            return View(new RegisterViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            if (!model.AgreeToTerms)
            {
                return RegisterError(model, "Please accept the terms.", "You must agree to the marketplace guidelines to continue.");
            }

            string email = model.SchoolEmail.Trim();
            UserAccount existing = UserRepository.GetByEmail(email);
            string token = Guid.NewGuid().ToString("N");

            if (existing != null && existing.IsVerified)
            {
                return RegisterError(model, "That email is already registered.", "Try logging in instead, or use the forgot-password link.");
            }

            if (existing != null)
            {
                UserRepository.RegenerateToken(email, token);
            }
            else
            {
                string hash, salt;
                PasswordHasher.Hash(model.Password, out hash, out salt);
                UserRepository.CreateUnverified(model.FirstName.Trim(), model.LastName.Trim(),
                    (model.MiddleInitial ?? "").Trim(), email, hash, salt, token);
            }

            LogVerificationLink(email, token);
            return RedirectToAction("VerifyEmail", new { email = email });
        }

        // The emailed link is the only thing that can verify an account, so the token
        // must never be part of the redirect above.
        [HttpGet]
        public IActionResult VerifyEmail(string email, string token, string confirm)
        {
            VerifyEmailViewModel model = new VerifyEmailViewModel { Email = email };

            if (confirm == "1" && !string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(token))
            {
                if (UserRepository.VerifyEmail(email, token) || IsVerified(email))
                {
                    model.IsVerified = true;
                }
                else
                {
                    model.MessageIsError = true;
                    model.MessageTitle = "That verification link isn't valid.";
                    model.Message = "Use \"Resend verification email\" to get a new one.";
                }
            }
            return View(model);
        }

        // No mail server yet: with DevAutoVerify on, this button verifies the account itself.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CheckVerified(string email)
        {
            UserAccount user = string.IsNullOrEmpty(email) ? null : UserRepository.GetByEmail(email);

            bool devAutoVerify = string.Equals(_config["DevAutoVerify"], "true", StringComparison.OrdinalIgnoreCase);
            if (devAutoVerify && user != null && !user.IsVerified && user.VerificationToken != null)
            {
                UserRepository.VerifyEmail(email, user.VerificationToken);
                user = UserRepository.GetByEmail(email);
            }

            VerifyEmailViewModel model = new VerifyEmailViewModel { Email = email };
            if (user != null && user.IsVerified)
            {
                model.IsVerified = true;
            }
            else
            {
                model.MessageIsError = true;
                model.MessageTitle = "Not verified yet.";
                model.Message = "We haven't seen you click the link in your email. Try again once you have.";
            }
            return View("VerifyEmail", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ResendLink(string email)
        {
            if (string.IsNullOrEmpty(email)) return RedirectToAction("Register");

            string token = Guid.NewGuid().ToString("N");
            UserRepository.RegenerateToken(email, token);
            LogVerificationLink(email, token);

            return View("VerifyEmail", new VerifyEmailViewModel
            {
                Email = email,
                Message = "A new verification link has been sent to " + email + "."
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await LoginTicket.SignOutAsync(HttpContext);
            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        [HttpGet]
        public IActionResult Manage()
        {
            return View(BuildManageModel());
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] ProfileForm form)
        {
            if (!ModelState.IsValid)
            {
                ManageViewModel invalid = BuildManageModel();
                invalid.Profile = form;
                return View("Manage", invalid);
            }

            int userId = User.UserId();
            UserRepository.UpdateProfile(userId, form.FirstName.Trim(), form.LastName.Trim());
            await LoginTicket.SignInAsync(HttpContext, UserRepository.GetById(userId), User.RememberedLogin());

            TempData["Success"] = "Profile updated.";
            return RedirectToAction("Manage");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult UpdatePhoto(IFormFile photo)
        {
            if (photo == null || photo.Length == 0)
            {
                TempData["Error"] = "Choose a JPG or PNG photo first.";
                return RedirectToAction("Manage");
            }

            string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                TempData["Error"] = "Profile photos must be a JPG or PNG file.";
                return RedirectToAction("Manage");
            }
            if (photo.Length > 2 * 1024 * 1024)
            {
                TempData["Error"] = "Profile photos must be 2MB or smaller.";
                return RedirectToAction("Manage");
            }

            string folder = Path.Combine(_env.WebRootPath, "Uploads", "profiles");
            Directory.CreateDirectory(folder);

            string fileName = User.UserId() + "_" + Guid.NewGuid().ToString("N") + extension;
            using (FileStream stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                photo.CopyTo(stream);
            }
            UserRepository.UpdateProfilePhoto(User.UserId(), "~/Uploads/profiles/" + fileName);

            TempData["Success"] = "Profile photo updated.";
            return RedirectToAction("Manage");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword([Bind(Prefix = "Password")] ChangePasswordForm form)
        {
            if (!ModelState.IsValid)
            {
                ManageViewModel invalid = BuildManageModel();
                invalid.Password = form;
                return View("Manage", invalid);
            }

            string hash, salt;
            PasswordHasher.Hash(form.NewPassword, out hash, out salt);
            UserRepository.UpdatePassword(User.UserId(), hash, salt);

            TempData["Success"] = "Password changed.";
            return RedirectToAction("Manage");
        }

        private IActionResult RedirectToSignedInHome()
        {
            return User.IsAdmin() ? RedirectToAction("Analytics", "Admin") : RedirectToAction("Index", "Browse");
        }

        private IActionResult LoginError(LoginViewModel model, string title, string detail)
        {
            model.ErrorTitle = title;
            model.ErrorDetail = detail;
            return View(model);
        }

        private IActionResult RegisterError(RegisterViewModel model, string title, string detail)
        {
            model.ErrorTitle = title;
            model.ErrorDetail = detail;
            return View(model);
        }

        private bool IsVerified(string email)
        {
            UserAccount user = UserRepository.GetByEmail(email);
            return user != null && user.IsVerified;
        }

        // TODO: send this by email once a mail server exists. For now it only goes to the Output window / console.
        private void LogVerificationLink(string email, string token)
        {
            string link = Url.Action("VerifyEmail", "Account", new { email = email, token = token, confirm = 1 }, Request.Scheme);
            string line = "[UniRead] Verification link for " + email + ": " + link;
            Debug.WriteLine(line);
            Console.WriteLine(line);
        }

        private ManageViewModel BuildManageModel()
        {
            UserAccount user = UserRepository.GetById(User.UserId());
            ManageViewModel model = new ManageViewModel
            {
                SchoolEmail = user.SchoolEmail,
                ProfilePhotoPath = user.ProfilePhotoPath,
                Initials = user.Initials
            };
            model.Profile.FirstName = user.FirstName;
            model.Profile.LastName = user.LastName;
            return model;
        }
    }
}
