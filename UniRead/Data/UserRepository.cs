using System;
using System.Collections.Generic;
using System.Data;
using UniRead.Models;

namespace UniRead.Data
{
    public static class UserRepository
    {
        public static UserAccount GetByEmail(string email)
        {
            DataTable table = Database.Query("dbo.usp_User_GetByEmail", Database.Param("@SchoolEmail", email));
            return table.Rows.Count == 0 ? null : MapAccount(table.Rows[0]);
        }

        public static UserAccount GetById(int userId)
        {
            DataTable table = Database.Query("dbo.usp_User_GetById", Database.Param("@UserId", userId));
            return table.Rows.Count == 0 ? null : MapAccount(table.Rows[0]);
        }

        public static void CreateUnverified(string firstName, string lastName, string middleInitial,
            string email, string passwordHash, string passwordSalt, string token)
        {
            Database.Execute("dbo.usp_User_CreateUnverified",
                Database.Param("@FirstName", firstName),
                Database.Param("@LastName", lastName),
                Database.Param("@MiddleInitial", string.IsNullOrEmpty(middleInitial) ? null : middleInitial),
                Database.Param("@SchoolEmail", email),
                Database.Param("@PasswordHash", passwordHash),
                Database.Param("@PasswordSalt", passwordSalt),
                Database.Param("@Token", token));
        }

        public static void RegenerateToken(string email, string token)
        {
            Database.Execute("dbo.usp_User_RegenerateToken",
                Database.Param("@SchoolEmail", email),
                Database.Param("@Token", token));
        }

        public static bool VerifyEmail(string email, string token)
        {
            return Database.ScalarInt("dbo.usp_User_VerifyEmail",
                Database.Param("@SchoolEmail", email),
                Database.Param("@Token", token)) > 0;
        }

        public static void UpdateProfile(int userId, string firstName, string lastName)
        {
            Database.Execute("dbo.usp_User_UpdateProfile",
                Database.Param("@UserId", userId),
                Database.Param("@FirstName", firstName),
                Database.Param("@LastName", lastName));
        }

        public static void UpdateProfilePhoto(int userId, string photoPath)
        {
            Database.Execute("dbo.usp_User_UpdateProfilePhoto",
                Database.Param("@UserId", userId),
                Database.Param("@PhotoPath", photoPath));
        }

        public static void UpdatePassword(int userId, string passwordHash, string passwordSalt)
        {
            Database.Execute("dbo.usp_User_UpdatePassword",
                Database.Param("@UserId", userId),
                Database.Param("@PasswordHash", passwordHash),
                Database.Param("@PasswordSalt", passwordSalt));
        }

        public static IList<StudentRow> GetAllStudents()
        {
            List<StudentRow> students = new List<StudentRow>();
            foreach (DataRow row in Database.Query("dbo.usp_User_GetAllStudents").Rows)
            {
                students.Add(new StudentRow
                {
                    UserId = (int)row["UserId"],
                    FirstName = (string)row["FirstName"],
                    LastName = (string)row["LastName"],
                    SchoolEmail = (string)row["SchoolEmail"],
                    IsVerified = (bool)row["IsVerified"],
                    IsActive = (bool)row["IsActive"],
                    CreatedAt = (DateTime)row["CreatedAt"],
                    ListingCount = (int)row["ListingCount"]
                });
            }
            return students;
        }

        public static void SetActive(int userId, bool isActive)
        {
            Database.Execute("dbo.usp_User_SetActive",
                Database.Param("@UserId", userId),
                Database.Param("@IsActive", isActive));
        }

        public static void Delete(int userId)
        {
            Database.Execute("dbo.usp_User_Delete", Database.Param("@UserId", userId));
        }

        private static UserAccount MapAccount(DataRow row)
        {
            return new UserAccount
            {
                UserId = (int)row["UserId"],
                FirstName = (string)row["FirstName"],
                LastName = (string)row["LastName"],
                SchoolEmail = (string)row["SchoolEmail"],
                PasswordHash = (string)row["PasswordHash"],
                PasswordSalt = (string)row["PasswordSalt"],
                IsVerified = (bool)row["IsVerified"],
                VerificationToken = Database.Text(row, "VerificationToken"),
                IsAdmin = (bool)row["IsAdmin"],
                IsActive = (bool)row["IsActive"],
                ProfilePhotoPath = Database.Text(row, "ProfilePhotoPath")
            };
        }
    }
}
