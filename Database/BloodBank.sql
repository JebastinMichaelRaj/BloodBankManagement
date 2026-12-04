/* ============================================================
   BloodBankDb : schema, stored procedures, seed data
   Target: SQL Server 2016+ (tested design for 2019/2022)
   ============================================================ */
IF DB_ID(N'BloodBankDb') IS NULL
    CREATE DATABASE BloodBankDb;
GO
USE BloodBankDb;
GO

/* ---------- Clean slate (safe to re-run) ---------- */
DROP PROCEDURE IF EXISTS dbo.usp_IssueUnits;
DROP PROCEDURE IF EXISTS dbo.usp_RecordDonation;
DROP PROCEDURE IF EXISTS dbo.usp_ExpireUnits;
DROP TABLE IF EXISTS dbo.StockIssues;
DROP TABLE IF EXISTS dbo.BloodRequests;
DROP TABLE IF EXISTS dbo.BloodUnits;
DROP TABLE IF EXISTS dbo.Donations;
DROP TABLE IF EXISTS dbo.Recipients;
DROP TABLE IF EXISTS dbo.Donors;
DROP TABLE IF EXISTS dbo.BloodCompatibility;
DROP TABLE IF EXISTS dbo.BloodComponents;
DROP TABLE IF EXISTS dbo.BloodGroups;
GO

/* ---------- Lookup tables ---------- */
CREATE TABLE dbo.BloodGroups (
    BloodGroupId INT         NOT NULL CONSTRAINT PK_BloodGroups PRIMARY KEY,
    Name         VARCHAR(3)  NOT NULL CONSTRAINT UQ_BloodGroups_Name UNIQUE
);

CREATE TABLE dbo.BloodComponents (
    ComponentId   INT         NOT NULL CONSTRAINT PK_BloodComponents PRIMARY KEY,
    Name          VARCHAR(30) NOT NULL CONSTRAINT UQ_BloodComponents_Name UNIQUE,
    ShelfLifeDays INT         NOT NULL CONSTRAINT CK_BloodComponents_Shelf CHECK (ShelfLifeDays > 0)
);

/* Red-cell compatibility: DonorGroupId can give red cells to RecipientGroupId.
   Plasma/platelets use the reverse direction (handled in usp_IssueUnits). */
CREATE TABLE dbo.BloodCompatibility (
    DonorGroupId     INT NOT NULL CONSTRAINT FK_Compat_Donor     FOREIGN KEY REFERENCES dbo.BloodGroups(BloodGroupId),
    RecipientGroupId INT NOT NULL CONSTRAINT FK_Compat_Recipient FOREIGN KEY REFERENCES dbo.BloodGroups(BloodGroupId),
    CONSTRAINT PK_BloodCompatibility PRIMARY KEY (DonorGroupId, RecipientGroupId)
);

/* ---------- Core tables ---------- */
CREATE TABLE dbo.Donors (
    DonorId          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Donors PRIMARY KEY,
    FullName         NVARCHAR(100)  NOT NULL,
    DateOfBirth      DATE           NOT NULL,
    Gender           CHAR(1)        NOT NULL CONSTRAINT CK_Donors_Gender CHECK (Gender IN ('M','F','O')),
    BloodGroupId     INT            NOT NULL CONSTRAINT FK_Donors_BloodGroup FOREIGN KEY REFERENCES dbo.BloodGroups(BloodGroupId),
    Phone            VARCHAR(20)    NOT NULL,
    Email            NVARCHAR(150)  NULL,
    Address          NVARCHAR(250)  NULL,
    WeightKg         DECIMAL(5,1)   NOT NULL CONSTRAINT CK_Donors_Weight CHECK (WeightKg BETWEEN 30 AND 250),
    LastDonationDate DATE           NULL,
    DeferralUntil    DATE           NULL,
    DeferralReason   NVARCHAR(200)  NULL,
    IsActive         BIT            NOT NULL CONSTRAINT DF_Donors_IsActive DEFAULT 1,
    RegisteredOn     DATETIME2(0)   NOT NULL CONSTRAINT DF_Donors_RegisteredOn DEFAULT SYSDATETIME(),
    CONSTRAINT UQ_Donors_Phone UNIQUE (Phone)
);
CREATE INDEX IX_Donors_FullName   ON dbo.Donors (FullName);
CREATE INDEX IX_Donors_Group_Last ON dbo.Donors (BloodGroupId, LastDonationDate) INCLUDE (IsActive, DeferralUntil);

CREATE TABLE dbo.Recipients (
    RecipientId  INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Recipients PRIMARY KEY,
    FullName     NVARCHAR(100)  NOT NULL,
    DateOfBirth  DATE           NOT NULL,
    Gender       CHAR(1)        NOT NULL CONSTRAINT CK_Recipients_Gender CHECK (Gender IN ('M','F','O')),
    BloodGroupId INT            NOT NULL CONSTRAINT FK_Recipients_BloodGroup FOREIGN KEY REFERENCES dbo.BloodGroups(BloodGroupId),
    Phone        VARCHAR(20)    NOT NULL,
    Hospital     NVARCHAR(150)  NULL,
    Address      NVARCHAR(250)  NULL,
    IsActive     BIT            NOT NULL CONSTRAINT DF_Recipients_IsActive DEFAULT 1,
    RegisteredOn DATETIME2(0)   NOT NULL CONSTRAINT DF_Recipients_RegisteredOn DEFAULT SYSDATETIME()
);
CREATE INDEX IX_Recipients_FullName ON dbo.Recipients (FullName);
CREATE INDEX IX_Recipients_Group    ON dbo.Recipients (BloodGroupId);

CREATE TABLE dbo.Donations (
    DonationId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Donations PRIMARY KEY,
    DonorId      INT           NOT NULL CONSTRAINT FK_Donations_Donor     FOREIGN KEY REFERENCES dbo.Donors(DonorId),
    ComponentId  INT           NOT NULL CONSTRAINT FK_Donations_Component FOREIGN KEY REFERENCES dbo.BloodComponents(ComponentId),
    DonationDate DATE          NOT NULL,
    VolumeMl     INT           NOT NULL CONSTRAINT CK_Donations_Volume CHECK (VolumeMl BETWEEN 50 AND 600),
    Notes        NVARCHAR(250) NULL,
    RecordedOn   DATETIME2(0)  NOT NULL CONSTRAINT DF_Donations_RecordedOn DEFAULT SYSDATETIME()
);
CREATE INDEX IX_Donations_Donor_Date ON dbo.Donations (DonorId, DonationDate DESC);

/* One row per physical unit of blood/component */
CREATE TABLE dbo.BloodUnits (
    UnitId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BloodUnits PRIMARY KEY,
    UnitNumber   VARCHAR(30)  NOT NULL CONSTRAINT UQ_BloodUnits_Number UNIQUE,
    DonationId   INT          NOT NULL CONSTRAINT FK_Units_Donation  FOREIGN KEY REFERENCES dbo.Donations(DonationId)
                              CONSTRAINT UQ_BloodUnits_Donation UNIQUE,
    ComponentId  INT          NOT NULL CONSTRAINT FK_Units_Component FOREIGN KEY REFERENCES dbo.BloodComponents(ComponentId),
    BloodGroupId INT          NOT NULL CONSTRAINT FK_Units_Group     FOREIGN KEY REFERENCES dbo.BloodGroups(BloodGroupId),
    CollectedOn  DATE         NOT NULL,
    ExpiryDate   DATE         NOT NULL,
    Status       VARCHAR(12)  NOT NULL CONSTRAINT DF_Units_Status DEFAULT 'Available'
                              CONSTRAINT CK_Units_Status CHECK (Status IN ('Available','Issued','Expired','Discarded')),
    CONSTRAINT CK_Units_Dates CHECK (ExpiryDate > CollectedOn)
);
CREATE INDEX IX_BloodUnits_Stock ON dbo.BloodUnits (Status, ComponentId, BloodGroupId, ExpiryDate) INCLUDE (UnitNumber);

CREATE TABLE dbo.BloodRequests (
    RequestId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_BloodRequests PRIMARY KEY,
    RecipientId    INT          NOT NULL CONSTRAINT FK_Requests_Recipient FOREIGN KEY REFERENCES dbo.Recipients(RecipientId),
    BloodGroupId   INT          NOT NULL CONSTRAINT FK_Requests_Group     FOREIGN KEY REFERENCES dbo.BloodGroups(BloodGroupId),
    ComponentId    INT          NOT NULL CONSTRAINT FK_Requests_Component FOREIGN KEY REFERENCES dbo.BloodComponents(ComponentId),
    UnitsRequested INT          NOT NULL CONSTRAINT CK_Requests_Units CHECK (UnitsRequested BETWEEN 1 AND 20),
    UnitsIssued    INT          NOT NULL CONSTRAINT DF_Requests_Issued DEFAULT 0,
    Urgency        VARCHAR(10)  NOT NULL CONSTRAINT CK_Requests_Urgency CHECK (Urgency IN ('Routine','Urgent','Emergency')),
    Status         VARCHAR(20)  NOT NULL CONSTRAINT DF_Requests_Status DEFAULT 'Pending'
                                CONSTRAINT CK_Requests_Status CHECK (Status IN ('Pending','PartiallyIssued','Fulfilled','Cancelled')),
    RequiredBy     DATE         NOT NULL,
    Notes          NVARCHAR(250) NULL,
    RequestedOn    DATETIME2(0) NOT NULL CONSTRAINT DF_Requests_RequestedOn DEFAULT SYSDATETIME(),
    CONSTRAINT CK_Requests_IssuedRange CHECK (UnitsIssued BETWEEN 0 AND UnitsRequested)
);
CREATE INDEX IX_BloodRequests_Open      ON dbo.BloodRequests (Status, Urgency, RequiredBy);
CREATE INDEX IX_BloodRequests_Recipient ON dbo.BloodRequests (RecipientId);

CREATE TABLE dbo.StockIssues (
    IssueId   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_StockIssues PRIMARY KEY,
    RequestId INT           NOT NULL CONSTRAINT FK_Issues_Request FOREIGN KEY REFERENCES dbo.BloodRequests(RequestId),
    UnitId    INT           NOT NULL CONSTRAINT FK_Issues_Unit    FOREIGN KEY REFERENCES dbo.BloodUnits(UnitId)
                            CONSTRAINT UQ_StockIssues_Unit UNIQUE,
    IssuedBy  NVARCHAR(100) NOT NULL,
    IssuedOn  DATETIME2(0)  NOT NULL CONSTRAINT DF_Issues_IssuedOn DEFAULT SYSDATETIME()
);
CREATE INDEX IX_StockIssues_Request ON dbo.StockIssues (RequestId);
GO

/* ---------- Reference data ---------- */
INSERT dbo.BloodGroups (BloodGroupId, Name) VALUES
 (1,'O-'),(2,'O+'),(3,'A-'),(4,'A+'),(5,'B-'),(6,'B+'),(7,'AB-'),(8,'AB+');

INSERT dbo.BloodComponents (ComponentId, Name, ShelfLifeDays) VALUES
 (1,'Whole Blood',35),(2,'Packed RBC',42),(3,'Platelets',5),(4,'Plasma',365);

INSERT dbo.BloodCompatibility (DonorGroupId, RecipientGroupId) VALUES
 (1,1),(1,2),(1,3),(1,4),(1,5),(1,6),(1,7),(1,8),   -- O-  -> everyone
 (2,2),(2,4),(2,6),(2,8),                           -- O+  -> O+ A+ B+ AB+
 (3,3),(3,4),(3,7),(3,8),                           -- A-  -> A- A+ AB- AB+
 (4,4),(4,8),                                       -- A+  -> A+ AB+
 (5,5),(5,6),(5,7),(5,8),                           -- B-  -> B- B+ AB- AB+
 (6,6),(6,8),                                       -- B+  -> B+ AB+
 (7,7),(7,8),                                       -- AB- -> AB- AB+
 (8,8);                                             -- AB+ -> AB+
GO

/* ---------- Stored procedures ---------- */

/* Records a donation and creates the matching blood unit atomically.
   Business errors use THROW 50001-50009 so the app can show the message. */
CREATE OR ALTER PROCEDURE dbo.usp_RecordDonation
    @DonorId      INT,
    @ComponentId  INT,
    @VolumeMl     INT,
    @DonationDate DATE,
    @Notes        NVARCHAR(250) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Group INT, @Dob DATE, @Weight DECIMAL(5,1), @Last DATE, @DeferUntil DATE,
            @Active BIT, @Shelf INT, @Age INT, @DonationId INT, @Msg NVARCHAR(300);

    BEGIN TRY
        BEGIN TRAN;

        SELECT @Group = BloodGroupId, @Dob = DateOfBirth, @Weight = WeightKg,
               @Last = LastDonationDate, @DeferUntil = DeferralUntil, @Active = IsActive
        FROM dbo.Donors WITH (UPDLOCK, ROWLOCK)
        WHERE DonorId = @DonorId;

        IF @Group IS NULL THROW 50001, N'Donor not found.', 1;
        IF @Active = 0    THROW 50002, N'Donor record is inactive.', 1;

        SELECT @Shelf = ShelfLifeDays FROM dbo.BloodComponents WHERE ComponentId = @ComponentId;
        IF @Shelf IS NULL THROW 50003, N'Unknown blood component.', 1;

        IF @DonationDate > CAST(SYSDATETIME() AS DATE)
            THROW 50004, N'Donation date cannot be in the future.', 1;

        SET @Age = DATEDIFF(YEAR, @Dob, @DonationDate)
                 - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, @Dob, @DonationDate), @Dob) > @DonationDate THEN 1 ELSE 0 END;
        IF @Age < 18 OR @Age > 65
            THROW 50005, N'Donor must be aged between 18 and 65 to donate.', 1;

        IF @Weight < 50
            THROW 50006, N'Donor must weigh at least 50 kg to donate.', 1;

        IF @DeferUntil IS NOT NULL AND @DeferUntil > @DonationDate
        BEGIN
            SET @Msg = CONCAT(N'Donor is deferred until ', CONVERT(NVARCHAR(10), @DeferUntil, 23), N'.');
            THROW 50007, @Msg, 1;
        END;

        IF @Last IS NOT NULL AND DATEDIFF(DAY, @Last, @DonationDate) < 90
        BEGIN
            SET @Msg = CONCAT(N'Donor is not eligible until ', CONVERT(NVARCHAR(10), DATEADD(DAY, 90, @Last), 23),
                              N' (minimum 90 days between donations).');
            THROW 50008, @Msg, 1;
        END;

        INSERT dbo.Donations (DonorId, ComponentId, DonationDate, VolumeMl, Notes)
        VALUES (@DonorId, @ComponentId, @DonationDate, @VolumeMl, @Notes);
        SET @DonationId = SCOPE_IDENTITY();

        UPDATE dbo.Donors SET LastDonationDate = @DonationDate WHERE DonorId = @DonorId;

        INSERT dbo.BloodUnits (UnitNumber, DonationId, ComponentId, BloodGroupId, CollectedOn, ExpiryDate)
        VALUES (CONCAT('BU-', CONVERT(CHAR(8), @DonationDate, 112), '-', RIGHT(CONCAT('00000', @DonationId), 5)),
                @DonationId, @ComponentId, @Group, @DonationDate, DATEADD(DAY, @Shelf, @DonationDate));

        COMMIT;
        SELECT @DonationId AS DonationId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

/* Issues units against a request: validates compatibility, expiry and quantity;
   picks first-expiring units (exact group first); all-or-nothing. */
CREATE OR ALTER PROCEDURE dbo.usp_IssueUnits
    @RequestId     INT,
    @Units         INT,
    @IssuedBy      NVARCHAR(100),
    @SourceGroupId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Today DATE = CAST(SYSDATETIME() AS DATE);
    DECLARE @Msg NVARCHAR(300), @Status VARCHAR(20), @ReqGroup INT, @Comp INT,
            @Requested INT, @Issued INT, @IsRed BIT, @Found INT;
    DECLARE @Compat TABLE (GroupId INT PRIMARY KEY);
    DECLARE @Picked TABLE (UnitId INT PRIMARY KEY);

    BEGIN TRY
        IF @Units IS NULL OR @Units < 1
            THROW 50020, N'Units to issue must be at least 1.', 1;
        IF LTRIM(RTRIM(ISNULL(@IssuedBy, N''))) = N''
            THROW 50026, N'Issuing staff name is required.', 1;

        BEGIN TRAN;

        SELECT @Status = Status, @ReqGroup = BloodGroupId, @Comp = ComponentId,
               @Requested = UnitsRequested, @Issued = UnitsIssued
        FROM dbo.BloodRequests WITH (UPDLOCK, ROWLOCK)
        WHERE RequestId = @RequestId;

        IF @Status IS NULL THROW 50021, N'Blood request not found.', 1;

        IF @Status IN ('Fulfilled', 'Cancelled')
        BEGIN
            SET @Msg = CONCAT(N'This request is already ', @Status, N'.');
            THROW 50022, @Msg, 1;
        END;

        IF @Units > @Requested - @Issued
        BEGIN
            SET @Msg = CONCAT(N'Only ', @Requested - @Issued, N' unit(s) are still outstanding for this request.');
            THROW 50023, @Msg, 1;
        END;

        /* Whole blood (1) and packed RBC (2): red-cell rule. Platelets/plasma: reverse rule. */
        SET @IsRed = CASE WHEN @Comp IN (1, 2) THEN 1 ELSE 0 END;

        INSERT @Compat (GroupId)
        SELECT CASE WHEN @IsRed = 1 THEN DonorGroupId ELSE RecipientGroupId END
        FROM dbo.BloodCompatibility
        WHERE (@IsRed = 1 AND RecipientGroupId = @ReqGroup)
           OR (@IsRed = 0 AND DonorGroupId     = @ReqGroup);

        IF @SourceGroupId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM @Compat WHERE GroupId = @SourceGroupId)
            THROW 50024, N'The selected source blood group is not compatible with the recipient for this component.', 1;

        INSERT @Picked (UnitId)
        SELECT TOP (@Units) u.UnitId
        FROM dbo.BloodUnits u WITH (UPDLOCK, ROWLOCK, READPAST)
        JOIN @Compat c ON c.GroupId = u.BloodGroupId
        WHERE u.Status = 'Available'
          AND u.ComponentId = @Comp
          AND u.ExpiryDate >= @Today
          AND (@SourceGroupId IS NULL OR u.BloodGroupId = @SourceGroupId)
        ORDER BY CASE WHEN u.BloodGroupId = @ReqGroup THEN 0 ELSE 1 END, u.ExpiryDate, u.UnitId;

        SELECT @Found = COUNT(*) FROM @Picked;
        IF @Found < @Units
        BEGIN
            SET @Msg = CONCAT(N'Insufficient stock: only ', @Found, N' compatible, unexpired unit(s) available; ',
                              @Units, N' requested.');
            THROW 50025, @Msg, 1;
        END;

        UPDATE u SET Status = 'Issued'
        FROM dbo.BloodUnits u JOIN @Picked p ON p.UnitId = u.UnitId;

        INSERT dbo.StockIssues (RequestId, UnitId, IssuedBy)
        SELECT @RequestId, UnitId, @IssuedBy FROM @Picked;

        UPDATE dbo.BloodRequests
        SET UnitsIssued = UnitsIssued + @Units,
            Status = CASE WHEN UnitsIssued + @Units = UnitsRequested THEN 'Fulfilled' ELSE 'PartiallyIssued' END
        WHERE RequestId = @RequestId;

        COMMIT;

        SELECT u.UnitId, u.UnitNumber, g.Name AS BloodGroup, c.Name AS Component, u.ExpiryDate
        FROM dbo.BloodUnits u
        JOIN @Picked p ON p.UnitId = u.UnitId
        JOIN dbo.BloodGroups g ON g.BloodGroupId = u.BloodGroupId
        JOIN dbo.BloodComponents c ON c.ComponentId = u.ComponentId
        ORDER BY u.ExpiryDate, u.UnitId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
GO

/* Marks overdue available units as Expired; returns how many were changed. */
CREATE OR ALTER PROCEDURE dbo.usp_ExpireUnits
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.BloodUnits
    SET Status = 'Expired'
    WHERE Status = 'Available' AND ExpiryDate < CAST(SYSDATETIME() AS DATE);
    SELECT @@ROWCOUNT AS ExpiredCount;
END;
GO

/* ---------- Seed data (dates relative to the day the script runs) ---------- */
DECLARE @Today DATE = CAST(SYSDATETIME() AS DATE);

INSERT dbo.Donors (FullName, DateOfBirth, Gender, BloodGroupId, Phone, Email, Address, WeightKg, DeferralUntil, DeferralReason) VALUES
 (N'Arun Kumar',          '1985-04-12','M',2,'9840011001','arun.kumar@example.com',   N'12 Lake View Road',   72.0, NULL, NULL),
 (N'Priya Lakshmi',       '1992-09-03','F',4,'9840011002','priya.l@example.com',      N'45 Gandhi Street',    58.0, NULL, NULL),
 (N'Mohammed Rafi',       '1988-01-25','M',6,'9840011003','rafi.m@example.com',       N'7 Market Lane',       80.0, NULL, NULL),
 (N'Divya Ramesh',        '1995-06-18','F',1,'9840011004','divya.r@example.com',      N'88 Temple Road',      61.0, NULL, NULL),
 (N'Karthik Subramanian', '1979-11-30','M',8,'9840011005','karthik.s@example.com',    N'3 Park Avenue',       76.0, NULL, NULL),
 (N'Sneha Iyer',          '1998-02-14','F',3,'9840011006','sneha.i@example.com',      N'21 Garden Street',    54.0, NULL, NULL),
 (N'Vignesh Raj',         '1990-07-07','M',5,'9840011007','vignesh.raj@example.com',  N'60 Station Road',     68.0, NULL, NULL),
 (N'Fatima Begum',        '1986-12-21','F',7,'9840011008','fatima.b@example.com',     N'14 River Side',       63.0, NULL, NULL),
 (N'Suresh Babu',         '1983-03-09','M',2,'9840011009','suresh.b@example.com',     N'9 Mill Road',         85.0, DATEADD(DAY, 30, @Today), N'Temporary deferral (medical review)'),
 (N'Anitha Selvam',       '2001-08-27','F',4,'9840011010','anitha.s@example.com',     N'33 College Road',     49.0, NULL, NULL);

INSERT dbo.Recipients (FullName, DateOfBirth, Gender, BloodGroupId, Phone, Hospital, Address) VALUES
 (N'Ramya Devi',      '1975-03-02','F',6,'9841022001',N'City General Hospital',        N'5 Anna Nagar'),
 (N'Gopal Krishnan',  '1960-10-19','M',2,'9841022002',N'Government District Hospital', N'18 North Street'),
 (N'Meena Kumari',    '1982-05-23','F',8,'9841022003',N'St. Mary''s Medical Centre',   N'27 East Colony'),
 (N'Aravind Prasad',  '1971-12-08','M',1,'9841022004',N'City General Hospital',        N'41 South Avenue'),
 (N'Latha Shankar',   '1990-01-15','F',4,'9841022005',N'Government District Hospital', N'2 West Road'),
 (N'Imran Khan',      '1968-07-30','M',3,'9841022006',N'St. Mary''s Medical Centre',   N'66 Hill View');

/* Historical donations -> units (expired / available / expiring soon) */
DECLARE @Seed TABLE (SeedId INT IDENTITY(1,1), DonorId INT, ComponentId INT, DaysAgo INT, VolumeMl INT);
INSERT @Seed (DonorId, ComponentId, DaysAgo, VolumeMl) VALUES
 (1,1, 10,450),(1,2,220,350),(2,2,  5,350),(2,1,130,450),(3,1, 95,450),(4,3,  2,250),
 (4,4,150,250),(6,2,100,350),(7,1,  8,450),(8,2, 20,350),(9,1, 15,450),(10,1,30,450);

INSERT dbo.Donations (DonorId, ComponentId, DonationDate, VolumeMl)
SELECT DonorId, ComponentId, DATEADD(DAY, -DaysAgo, @Today), VolumeMl FROM @Seed ORDER BY SeedId;

INSERT dbo.BloodUnits (UnitNumber, DonationId, ComponentId, BloodGroupId, CollectedOn, ExpiryDate, Status)
SELECT CONCAT('BU-', CONVERT(CHAR(8), d.DonationDate, 112), '-', RIGHT(CONCAT('00000', d.DonationId), 5)),
       d.DonationId, d.ComponentId, dn.BloodGroupId, d.DonationDate,
       DATEADD(DAY, c.ShelfLifeDays, d.DonationDate),
       CASE WHEN DATEADD(DAY, c.ShelfLifeDays, d.DonationDate) < @Today THEN 'Expired' ELSE 'Available' END
FROM dbo.Donations d
JOIN dbo.Donors dn ON dn.DonorId = d.DonorId
JOIN dbo.BloodComponents c ON c.ComponentId = d.ComponentId;

UPDATE dn SET LastDonationDate = x.LastDate
FROM dbo.Donors dn
JOIN (SELECT DonorId, MAX(DonationDate) AS LastDate FROM dbo.Donations GROUP BY DonorId) x ON x.DonorId = dn.DonorId;

INSERT dbo.BloodRequests (RecipientId, BloodGroupId, ComponentId, UnitsRequested, Urgency, RequiredBy, Notes, Status) VALUES
 (2, 2, 1, 2, 'Urgent',    DATEADD(DAY, 1, @Today), N'Scheduled surgery',                    'Pending'),
 (3, 8, 2, 2, 'Emergency', @Today,                  N'Trauma admission',                    'Pending'),
 (1, 6, 1, 1, 'Routine',   DATEADD(DAY, 5, @Today), NULL,                                   'Pending'),
 (4, 1, 4, 1, 'Routine',   DATEADD(DAY, 3, @Today), NULL,                                   'Pending'),
 (5, 4, 1, 4, 'Urgent',    DATEADD(DAY, 2, @Today), N'Needs multiple units',                'Pending'),
 (6, 3, 2, 1, 'Routine',   DATEADD(DAY,-2, @Today), N'Transfusion no longer required',      'Cancelled');
GO
