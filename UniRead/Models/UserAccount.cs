using System;

namespace UniRead.Models
{
    public class UserAccount
    {
        public int UserId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string SchoolEmail { get; set; }
        public string PasswordHash { get; set; }
        public string PasswordSalt { get; set; }
        public bool IsVerified { get; set; }
        public string VerificationToken { get; set; }
        public bool IsAdmin { get; set; }
        public bool IsActive { get; set; }
        public string ProfilePhotoPath { get; set; }

        public string Initials
        {
            get
            {
                string first = string.IsNullOrEmpty(FirstName) ? "" : FirstName.Substring(0, 1);
                string last = string.IsNullOrEmpty(LastName) ? "" : LastName.Substring(0, 1);
                return first + last;
            }
        }
    }

    public class StudentRow
    {
        public int UserId { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string SchoolEmail { get; set; }
        public bool IsVerified { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ListingCount { get; set; }
    }
}
