IF DB_ID(N'UniReadDb') IS NULL
    CREATE DATABASE UniReadDb;
GO

USE UniReadDb;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users
(
    UserId            INT IDENTITY(1,1) PRIMARY KEY,
    FirstName         NVARCHAR(50)  NOT NULL,
    LastName          NVARCHAR(50)  NOT NULL,
    MiddleInitial     NVARCHAR(5)   NULL,
    SchoolEmail       NVARCHAR(150) NOT NULL UNIQUE,
    PasswordHash      NVARCHAR(200) NOT NULL,
    PasswordSalt      NVARCHAR(200) NOT NULL,
    IsVerified        BIT           NOT NULL DEFAULT 0,
    VerificationToken NVARCHAR(100) NULL,
    IsAdmin           BIT           NOT NULL DEFAULT 0,
    IsActive          BIT           NOT NULL DEFAULT 1,
    ProfilePhotoPath  NVARCHAR(250) NULL,
    CreatedAt         DATETIME      NOT NULL DEFAULT GETDATE()
);
GO

IF OBJECT_ID(N'dbo.Listings', N'U') IS NULL
CREATE TABLE dbo.Listings
(
    ListingId   INT IDENTITY(1,1) PRIMARY KEY,
    SellerId    INT            NOT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
    Title       NVARCHAR(200)  NOT NULL,
    Author      NVARCHAR(150)  NULL,
    Subject     NVARCHAR(50)   NOT NULL,
    Condition   NVARCHAR(20)   NOT NULL,                -- New / Like new / Good / Fair
    Price       DECIMAL(10,2)  NOT NULL,
    ISBN        NVARCHAR(20)   NULL,
    Description NVARCHAR(1000) NULL,
    PhotoPath   NVARCHAR(250)  NULL,
    Status      NVARCHAR(20)   NOT NULL DEFAULT 'Active', -- Active / Sold
    ViewCount   INT            NOT NULL DEFAULT 0,
    CreatedAt   DATETIME       NOT NULL DEFAULT GETDATE(),
    SoldAt      DATETIME       NULL
);
GO

IF OBJECT_ID(N'dbo.Messages', N'U') IS NULL
CREATE TABLE dbo.Messages
(
    MessageId   INT IDENTITY(1,1) PRIMARY KEY,
    ListingId   INT            NOT NULL FOREIGN KEY REFERENCES dbo.Listings(ListingId),
    SenderId    INT            NOT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
    RecipientId INT            NOT NULL FOREIGN KEY REFERENCES dbo.Users(UserId),
    Body        NVARCHAR(1000) NOT NULL,
    SentAt      DATETIME       NOT NULL DEFAULT GETDATE(),
    IsRead      BIT            NOT NULL DEFAULT 0
);
GO

IF COL_LENGTH('dbo.Users', 'ProfilePhotoPath') IS NULL
    ALTER TABLE dbo.Users ADD ProfilePhotoPath NVARCHAR(250) NULL;
GO

IF COL_LENGTH('dbo.Users', 'IsActive') IS NULL
    ALTER TABLE dbo.Users ADD IsActive BIT NOT NULL DEFAULT 1;
GO

IF COL_LENGTH('dbo.Listings', 'ISBN') IS NULL
    ALTER TABLE dbo.Listings ADD ISBN NVARCHAR(20) NULL;
GO

IF COL_LENGTH('dbo.Messages', 'IsMeetupSuggestion') IS NOT NULL
BEGIN
    DECLARE @dc NVARCHAR(200);
    SELECT @dc = dc.name
    FROM sys.default_constraints dc
    JOIN sys.columns c ON c.default_object_id = dc.object_id
    WHERE dc.parent_object_id = OBJECT_ID(N'dbo.Messages') AND c.name = N'IsMeetupSuggestion';
    IF @dc IS NOT NULL EXEC (N'ALTER TABLE dbo.Messages DROP CONSTRAINT ' + @dc);
    ALTER TABLE dbo.Messages DROP COLUMN IsMeetupSuggestion;
END
GO

IF COL_LENGTH('dbo.Messages', 'MeetupLocation') IS NOT NULL
    ALTER TABLE dbo.Messages DROP COLUMN MeetupLocation;
GO

DROP PROCEDURE IF EXISTS dbo.usp_Analytics_ActiveListingCount;
DROP PROCEDURE IF EXISTS dbo.usp_Analytics_AvgDaysToSell;
DROP PROCEDURE IF EXISTS dbo.usp_Analytics_AvgDaysBySubject;
DROP PROCEDURE IF EXISTS dbo.usp_Analytics_QuickSellingBooks;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Listings_Subject' AND object_id = OBJECT_ID(N'dbo.Listings'))
    EXEC (N'CREATE INDEX IX_Listings_Subject ON dbo.Listings(Subject)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Listings_Status' AND object_id = OBJECT_ID(N'dbo.Listings'))
    EXEC (N'CREATE INDEX IX_Listings_Status ON dbo.Listings(Status)');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Messages_Listing' AND object_id = OBJECT_ID(N'dbo.Messages'))
    EXEC (N'CREATE INDEX IX_Messages_Listing ON dbo.Messages(ListingId)');
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_CreateUnverified
    @FirstName     NVARCHAR(50),
    @LastName      NVARCHAR(50),
    @MiddleInitial NVARCHAR(5) = NULL,
    @SchoolEmail   NVARCHAR(150),
    @PasswordHash  NVARCHAR(200),
    @PasswordSalt  NVARCHAR(200),
    @Token         NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Users (FirstName, LastName, MiddleInitial, SchoolEmail, PasswordHash, PasswordSalt, IsVerified, VerificationToken)
    VALUES (@FirstName, @LastName, @MiddleInitial, @SchoolEmail, @PasswordHash, @PasswordSalt, 0, @Token);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_EmailExists
    @SchoolEmail NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(1) AS Cnt FROM dbo.Users WHERE SchoolEmail = @SchoolEmail;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetByEmail
    @SchoolEmail NVARCHAR(150)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, FirstName, LastName, MiddleInitial, SchoolEmail, PasswordHash, PasswordSalt,
           IsVerified, VerificationToken, IsAdmin, IsActive, ProfilePhotoPath, CreatedAt
    FROM dbo.Users
    WHERE SchoolEmail = @SchoolEmail;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetById
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, FirstName, LastName, MiddleInitial, SchoolEmail, PasswordHash, PasswordSalt,
           IsVerified, VerificationToken, IsAdmin, IsActive, ProfilePhotoPath, CreatedAt
    FROM dbo.Users
    WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_VerifyEmail
    @SchoolEmail NVARCHAR(150),
    @Token       NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users
    SET IsVerified = 1, VerificationToken = NULL
    WHERE SchoolEmail = @SchoolEmail AND VerificationToken = @Token;

    SELECT @@ROWCOUNT AS Affected;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_RegenerateToken
    @SchoolEmail NVARCHAR(150),
    @Token       NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET VerificationToken = @Token WHERE SchoolEmail = @SchoolEmail;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_UpdateProfile
    @UserId    INT,
    @FirstName NVARCHAR(50),
    @LastName  NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET FirstName = @FirstName, LastName = @LastName WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_UpdateProfilePhoto
    @UserId    INT,
    @PhotoPath NVARCHAR(250)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET ProfilePhotoPath = @PhotoPath WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_UpdatePassword
    @UserId       INT,
    @PasswordHash NVARCHAR(200),
    @PasswordSalt NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET PasswordHash = @PasswordHash, PasswordSalt = @PasswordSalt WHERE UserId = @UserId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_GetAllStudents
AS
BEGIN
    SET NOCOUNT ON;
    SELECT u.UserId, u.FirstName, u.LastName, u.SchoolEmail, u.IsVerified, u.IsActive, u.CreatedAt,
           (SELECT COUNT(*) FROM dbo.Listings l WHERE l.SellerId = u.UserId) AS ListingCount
    FROM dbo.Users u
    WHERE u.IsAdmin = 0
    ORDER BY u.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_SetActive
    @UserId   INT,
    @IsActive BIT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Users SET IsActive = @IsActive WHERE UserId = @UserId AND IsAdmin = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_User_Delete
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
        DELETE FROM dbo.Messages WHERE SenderId = @UserId OR RecipientId = @UserId;
        DELETE FROM dbo.Listings WHERE SellerId = @UserId;
        DELETE FROM dbo.Users WHERE UserId = @UserId AND IsAdmin = 0;
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_GetFeatured
    @Count INT = 4
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Count)
           l.ListingId, l.SellerId, u.FirstName + ' ' + u.LastName AS SellerName,
           l.Title, l.Author, l.Subject, l.Condition, l.Price, l.ISBN, l.Description,
           l.PhotoPath, l.Status, l.ViewCount, l.CreatedAt, l.SoldAt
    FROM dbo.Listings l
    JOIN dbo.Users u ON u.UserId = l.SellerId
    WHERE l.Status = 'Active' AND u.IsActive = 1
    ORDER BY l.ViewCount DESC, l.CreatedAt DESC;
END
GO

-- @Subjects and @Conditions are '|'-delimited lists; NULL or empty means no filter.
CREATE OR ALTER PROCEDURE dbo.usp_Listing_Search
    @Subjects   NVARCHAR(MAX) = NULL,
    @Conditions NVARCHAR(MAX) = NULL,
    @MinPrice   DECIMAL(10,2) = NULL,
    @MaxPrice   DECIMAL(10,2) = NULL,
    @Keyword    NVARCHAR(200) = NULL,
    @SortBy     NVARCHAR(20)  = 'newest'
AS
BEGIN
    SET NOCOUNT ON;

    SELECT l.ListingId, l.SellerId, u.FirstName + ' ' + u.LastName AS SellerName,
           l.Title, l.Author, l.Subject, l.Condition, l.Price, l.ISBN, l.Description,
           l.PhotoPath, l.Status, l.ViewCount, l.CreatedAt, l.SoldAt
    FROM dbo.Listings l
    JOIN dbo.Users u ON u.UserId = l.SellerId
    WHERE l.Status = 'Active' AND u.IsActive = 1
      AND (ISNULL(@Subjects, '')   = '' OR l.Subject   IN (SELECT LTRIM(RTRIM(value)) FROM STRING_SPLIT(@Subjects,   '|')))
      AND (ISNULL(@Conditions, '') = '' OR l.Condition IN (SELECT LTRIM(RTRIM(value)) FROM STRING_SPLIT(@Conditions, '|')))
      AND (@MinPrice IS NULL OR l.Price >= @MinPrice)
      AND (@MaxPrice IS NULL OR l.Price <= @MaxPrice)
      AND (ISNULL(@Keyword, '') = ''
           OR l.Title   LIKE '%' + @Keyword + '%'
           OR l.Author  LIKE '%' + @Keyword + '%'
           OR l.ISBN    LIKE '%' + @Keyword + '%'
           OR l.Subject LIKE '%' + @Keyword + '%')
    ORDER BY
        CASE WHEN @SortBy = 'price_asc'  THEN l.Price END ASC,
        CASE WHEN @SortBy = 'price_desc' THEN l.Price END DESC,
        l.CreatedAt DESC, l.ListingId DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_GetSubjectCounts
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Subject, COUNT(*) AS Cnt
    FROM dbo.Listings
    WHERE Status = 'Active'
    GROUP BY Subject
    ORDER BY Subject;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_GetById
    @ListingId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.ListingId, l.SellerId, u.FirstName + ' ' + u.LastName AS SellerName,
           l.Title, l.Author, l.Subject, l.Condition, l.Price, l.ISBN, l.Description,
           l.PhotoPath, l.Status, l.ViewCount, l.CreatedAt, l.SoldAt
    FROM dbo.Listings l
    JOIN dbo.Users u ON u.UserId = l.SellerId
    WHERE l.ListingId = @ListingId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_IncrementView
    @ListingId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Listings SET ViewCount = ViewCount + 1 WHERE ListingId = @ListingId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_GetBySeller
    @SellerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.ListingId, l.SellerId, u.FirstName + ' ' + u.LastName AS SellerName,
           l.Title, l.Author, l.Subject, l.Condition, l.Price, l.ISBN, l.Description,
           l.PhotoPath, l.Status, l.ViewCount, l.CreatedAt, l.SoldAt
    FROM dbo.Listings l
    JOIN dbo.Users u ON u.UserId = l.SellerId
    WHERE l.SellerId = @SellerId
    ORDER BY l.CreatedAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_Create
    @SellerId    INT,
    @Title       NVARCHAR(200),
    @Author      NVARCHAR(150) = NULL,
    @Subject     NVARCHAR(50),
    @Condition   NVARCHAR(20),
    @Price       DECIMAL(10,2),
    @ISBN        NVARCHAR(20) = NULL,
    @Description NVARCHAR(1000) = NULL,
    @PhotoPath   NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Listings (SellerId, Title, Author, Subject, Condition, Price, ISBN, Description, PhotoPath, Status)
    VALUES (@SellerId, @Title, @Author, @Subject, @Condition, @Price, @ISBN, @Description, @PhotoPath, 'Active');

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS ListingId;
END
GO

-- A NULL @PhotoPath keeps the existing photo. Sold listings can't be edited.
CREATE OR ALTER PROCEDURE dbo.usp_Listing_Update
    @ListingId   INT,
    @SellerId    INT,
    @Title       NVARCHAR(200),
    @Author      NVARCHAR(150) = NULL,
    @Subject     NVARCHAR(50),
    @Condition   NVARCHAR(20),
    @Price       DECIMAL(10,2),
    @ISBN        NVARCHAR(20) = NULL,
    @Description NVARCHAR(1000) = NULL,
    @PhotoPath   NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Listings SET
        Title = @Title, Author = @Author, Subject = @Subject, Condition = @Condition,
        Price = @Price, ISBN = @ISBN, Description = @Description,
        PhotoPath = COALESCE(@PhotoPath, PhotoPath)
    WHERE ListingId = @ListingId AND SellerId = @SellerId AND Status = 'Active';
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Listing_MarkSold
    @ListingId INT,
    @SellerId  INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Listings SET Status = 'Sold', SoldAt = GETDATE()
    WHERE ListingId = @ListingId AND SellerId = @SellerId AND Status = 'Active';
END
GO

-- Messages go first so the foreign key doesn't block the delete.
CREATE OR ALTER PROCEDURE dbo.usp_Listing_Delete
    @ListingId INT,
    @SellerId  INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRANSACTION;
        DELETE m
        FROM dbo.Messages m
        WHERE m.ListingId = @ListingId
          AND EXISTS (SELECT 1 FROM dbo.Listings l WHERE l.ListingId = @ListingId AND l.SellerId = @SellerId);

        DELETE FROM dbo.Listings WHERE ListingId = @ListingId AND SellerId = @SellerId;
    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Message_GetConversations
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Threads AS (
        SELECT
            m.ListingId,
            CASE WHEN m.SenderId = @UserId THEN m.RecipientId ELSE m.SenderId END AS OtherUserId,
            m.Body, m.SentAt,
            ROW_NUMBER() OVER (
                PARTITION BY m.ListingId, CASE WHEN m.SenderId = @UserId THEN m.RecipientId ELSE m.SenderId END
                ORDER BY m.SentAt DESC
            ) AS rn
        FROM dbo.Messages m
        WHERE m.SenderId = @UserId OR m.RecipientId = @UserId
    )
    SELECT t.ListingId, l.Title AS ListingTitle, t.OtherUserId,
           u.FirstName + ' ' + u.LastName AS OtherUserName,
           t.Body AS LastMessage, t.SentAt AS LastMessageAt,
           (SELECT COUNT(*) FROM dbo.Messages m2
            WHERE m2.ListingId = t.ListingId AND m2.SenderId = t.OtherUserId
              AND m2.RecipientId = @UserId AND m2.IsRead = 0) AS UnreadCount
    FROM Threads t
    JOIN dbo.Listings l ON l.ListingId = t.ListingId
    JOIN dbo.Users u ON u.UserId = t.OtherUserId
    WHERE t.rn = 1
    ORDER BY t.SentAt DESC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Message_GetThread
    @ListingId   INT,
    @UserId      INT,
    @OtherUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT m.MessageId, m.ListingId, m.SenderId, u.FirstName + ' ' + u.LastName AS SenderName,
           m.RecipientId, m.Body, m.SentAt, m.IsRead
    FROM dbo.Messages m
    JOIN dbo.Users u ON u.UserId = m.SenderId
    WHERE m.ListingId = @ListingId
      AND ((m.SenderId = @UserId AND m.RecipientId = @OtherUserId)
        OR (m.SenderId = @OtherUserId AND m.RecipientId = @UserId))
    ORDER BY m.SentAt ASC;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Message_Send
    @ListingId   INT,
    @SenderId    INT,
    @RecipientId INT,
    @Body        NVARCHAR(1000)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.Messages (ListingId, SenderId, RecipientId, Body)
    VALUES (@ListingId, @SenderId, @RecipientId, @Body);
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Message_MarkThreadRead
    @ListingId   INT,
    @UserId      INT,
    @OtherUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Messages SET IsRead = 1
    WHERE ListingId = @ListingId AND SenderId = @OtherUserId AND RecipientId = @UserId AND IsRead = 0;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_Message_GetUnreadCount
    @UserId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT COUNT(*) AS Cnt FROM dbo.Messages WHERE RecipientId = @UserId AND IsRead = 0;
END
GO

-- "Days to sell" is the time from CreatedAt to SoldAt, in days.

-- Date range (@From / @To, both optional and inclusive):
--   * sales figures (sold count, days to sell, prices) use the day the book SOLD (SoldAt)
--   * active-listing figures use the day the book was LISTED (CreatedAt)
-- Leave both NULL for all-time figures.

CREATE OR ALTER PROCEDURE dbo.usp_Analytics_Subjects
AS
BEGIN
    SET NOCOUNT ON;
    SELECT DISTINCT Subject FROM dbo.Listings ORDER BY Subject;
END
GO

-- One result set feeds the charts, details and both report formats.
CREATE OR ALTER PROCEDURE dbo.usp_Analytics_Listings
    @From DATE = NULL, @To DATE = NULL,
    @Subject NVARCHAR(50) = NULL,
    @MinPrice DECIMAL(10,2) = NULL, @MaxPrice DECIMAL(10,2) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT ListingId, Title, Subject, Condition, Price, PhotoPath, Status, ViewCount, CreatedAt, SoldAt
    FROM dbo.Listings
    WHERE (@Subject IS NULL OR Subject = @Subject)
      AND (@MinPrice IS NULL OR Price >= @MinPrice)
      AND (@MaxPrice IS NULL OR Price <= @MaxPrice)
      AND ((Status = 'Active' AND (@From IS NULL OR CreatedAt >= @From)
                              AND (@To IS NULL OR CAST(CreatedAt AS DATE) <= @To))
        OR (Status = 'Sold' AND SoldAt IS NOT NULL AND (@From IS NULL OR SoldAt >= @From)
                              AND (@To IS NULL OR CAST(SoldAt AS DATE) <= @To)))
    ORDER BY ListingId DESC;
END
GO

-- Price ranges are in pesos. @Subject is an optional filter.
CREATE OR ALTER PROCEDURE dbo.usp_Analytics_DaysToSellByPriceBand
    @Subject NVARCHAR(50) = NULL,
    @From    DATE = NULL,
    @To      DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @ToEnd DATETIME = CASE WHEN @To IS NULL THEN NULL ELSE DATEADD(DAY, 1, CAST(@To AS DATETIME)) END;
    SELECT b.BandOrder,
           CASE b.BandOrder WHEN 1 THEN N'Under 1,000'
                            WHEN 2 THEN N'1,000 - 1,999'
                            WHEN 3 THEN N'2,000 - 2,999'
                            WHEN 4 THEN N'3,000 - 3,999'
                            ELSE N'4,000 and up' END AS Label,
           COUNT(*) AS SoldCount,
           AVG(b.Days) AS AvgDays,
           AVG(b.Price) AS AvgPrice
    FROM (
        SELECT CASE WHEN Price < 1000 THEN 1 WHEN Price < 2000 THEN 2 WHEN Price < 3000 THEN 3
                    WHEN Price < 4000 THEN 4 ELSE 5 END AS BandOrder,
               Price,
               CAST(DATEDIFF(MINUTE, CreatedAt, SoldAt) AS FLOAT) / 1440.0 AS Days
        FROM dbo.Listings
        WHERE Status = 'Sold' AND (@Subject IS NULL OR Subject = @Subject)
          AND (@From IS NULL OR SoldAt >= @From) AND (@ToEnd IS NULL OR SoldAt < @ToEnd)
    ) b
    GROUP BY b.BandOrder
    ORDER BY b.BandOrder;
END
GO

-- Compares each active listing with sold books of the same subject and condition, and of the subject overall.
CREATE OR ALTER PROCEDURE dbo.usp_Analytics_SellerPricingInsights
    @SellerId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT l.ListingId, l.Title, l.Subject, l.Condition, l.Price,
           ISNULL(sc.SoldCount, 0) AS SimilarSoldCount, sc.AvgPrice AS SimilarAvgPrice, sc.AvgDays AS SimilarAvgDays,
           ISNULL(ss.SoldCount, 0) AS SubjectSoldCount, ss.AvgPrice AS SubjectAvgPrice, ss.AvgDays AS SubjectAvgDays
    FROM dbo.Listings l
    OUTER APPLY (
        SELECT COUNT(*) AS SoldCount, AVG(s.Price) AS AvgPrice,
               AVG(CAST(DATEDIFF(MINUTE, s.CreatedAt, s.SoldAt) AS FLOAT) / 1440.0) AS AvgDays
        FROM dbo.Listings s
        WHERE s.Status = 'Sold' AND s.Subject = l.Subject AND s.Condition = l.Condition
    ) sc
    OUTER APPLY (
        SELECT COUNT(*) AS SoldCount, AVG(s.Price) AS AvgPrice,
               AVG(CAST(DATEDIFF(MINUTE, s.CreatedAt, s.SoldAt) AS FLOAT) / 1440.0) AS AvgDays
        FROM dbo.Listings s
        WHERE s.Status = 'Sold' AND s.Subject = l.Subject
    ) ss
    WHERE l.SellerId = @SellerId AND l.Status = 'Active'
    ORDER BY l.CreatedAt DESC;
END
GO
