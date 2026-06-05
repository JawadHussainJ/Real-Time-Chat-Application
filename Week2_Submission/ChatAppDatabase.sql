
-- 1. CREATE DATABASE
CREATE DATABASE DBChatApp2;

-- Users
CREATE TABLE Users
(
    UserId        INT           IDENTITY(1,1) PRIMARY KEY,
    FullName      NVARCHAR(100) NOT NULL,
    Email         NVARCHAR(150) NOT NULL UNIQUE,
    Password      NVARCHAR(100) NOT NULL,
    Role          NVARCHAR(10)  NOT NULL DEFAULT 'User'
                  CHECK (Role IN ('Admin','User')),
    Status        NVARCHAR(10)  NOT NULL DEFAULT 'Offline'
                  CHECK (Status IN ('Online','Offline','Blocked')),
    IsBlocked     BIT           NOT NULL DEFAULT 0,
    CreatedAt     DATETIME      NOT NULL DEFAULT GETDATE()
);


-- Contacts  (each user keeps their own address book)
CREATE TABLE Contacts
(
    ContactId      INT           IDENTITY(1,1) PRIMARY KEY,
    UserId         INT           NOT NULL,   -- owner
    ContactUserId  INT           NOT NULL,   -- the friend
    ContactName    NVARCHAR(100) NOT NULL,
    AddedAt        DATETIME      NOT NULL DEFAULT GETDATE(),

    FOREIGN KEY (UserId)        REFERENCES Users(UserId),
    FOREIGN KEY (ContactUserId) REFERENCES Users(UserId),

    UNIQUE (UserId, ContactUserId),
    CHECK  (UserId <> ContactUserId)        -- cannot add yourself
);


-- ChatThreads  (one row per conversation tile in a user's chats list)
CREATE TABLE ChatThreads
(
    ThreadId    INT           IDENTITY(1,1) PRIMARY KEY,
    UserId      INT           NOT NULL,   -- the viewer
    OtherEmail  NVARCHAR(150) NOT NULL,
    LastMessage NVARCHAR(300) NOT NULL DEFAULT '',
    CreatedAt   DATETIME      NOT NULL DEFAULT GETDATE(),

    FOREIGN KEY (UserId) REFERENCES Users(UserId),
    UNIQUE (UserId, OtherEmail)
);


-- ChatMessages  (text messages inside a 1-1 thread)
CREATE TABLE ChatMessages
(
    MessageId   INT            IDENTITY(1,1) PRIMARY KEY,
    ThreadId    INT            NOT NULL,
    SenderName  NVARCHAR(100)  NOT NULL,
    Content     NVARCHAR(1000) NOT NULL,
    SentAt      DATETIME       NOT NULL DEFAULT GETDATE(),

    FOREIGN KEY (ThreadId) REFERENCES ChatThreads(ThreadId),
    CHECK (LEN(Content) > 0)
);


-- Groups  (multi-user chat group)
CREATE TABLE Groups
(
    GroupId     INT           IDENTITY(1,1) PRIMARY KEY,
    GroupName   NVARCHAR(100) NOT NULL,
    OwnerId     INT           NOT NULL,
    MemberCount INT           NOT NULL DEFAULT 0,
    LastMessage NVARCHAR(300) NOT NULL DEFAULT '',
    CreatedAt   DATETIME      NOT NULL DEFAULT GETDATE(),

    FOREIGN KEY (OwnerId) REFERENCES Users(UserId),
    CHECK (MemberCount >= 0)
);


-- GroupMembers  (who is in which group)
CREATE TABLE GroupMembers
(
    MemberId  INT      IDENTITY(1,1) PRIMARY KEY,
    GroupId   INT      NOT NULL,
    UserId    INT      NOT NULL,
    JoinedAt  DATETIME NOT NULL DEFAULT GETDATE(),

    FOREIGN KEY (GroupId) REFERENCES Groups(GroupId),
    FOREIGN KEY (UserId)  REFERENCES Users(UserId),
    UNIQUE (GroupId, UserId)
);


-- GroupMessages  (broadcast messages inside a group)
CREATE TABLE GroupMessages
(
    GroupMessageId INT            IDENTITY(1,1) PRIMARY KEY,
    GroupId        INT            NOT NULL,
    SenderId       INT            NOT NULL,
    Content        NVARCHAR(1000) NOT NULL,
    SentAt         DATETIME       NOT NULL DEFAULT GETDATE(),

    FOREIGN KEY (GroupId)  REFERENCES Groups(GroupId),
    FOREIGN KEY (SenderId) REFERENCES Users(UserId),
    CHECK (LEN(Content) > 0)
);



/* ===========================================================
   3. STORED PROCEDURES   (Insert / Update / Delete)
   =========================================================== */

-- ----- Users -----
CREATE PROCEDURE InsertUser
    @FullName NVARCHAR(100),
    @Email    NVARCHAR(150),
    @Password NVARCHAR(100),
    @Role     NVARCHAR(10) = 'User'
AS
BEGIN
    INSERT INTO Users (FullName, Email, Password, Role)
    VALUES (@FullName, @Email, @Password, @Role);
END;



CREATE PROCEDURE UpdateUser
    @UserId   INT,
    @FullName NVARCHAR(100),
    @Role     NVARCHAR(10)
AS
BEGIN
    UPDATE Users
    SET FullName = @FullName,
        Role     = @Role
    WHERE UserId = @UserId;
END;



CREATE PROCEDURE DeleteUser
    @UserId INT
AS
BEGIN
    DELETE FROM Users WHERE UserId = @UserId;
END;


CREATE PROCEDURE BlockUser
    @UserId    INT,
    @IsBlocked BIT
AS
BEGIN
    UPDATE Users
    SET IsBlocked = @IsBlocked
    WHERE UserId = @UserId;
END;



-- ----- Contacts -----
CREATE PROCEDURE InsertContact
    @UserId        INT,
    @ContactUserId INT,
    @ContactName   NVARCHAR(100)
AS
BEGIN
    INSERT INTO Contacts (UserId, ContactUserId, ContactName)
    VALUES (@UserId, @ContactUserId, @ContactName);
END;



CREATE PROCEDURE DeleteContact
    @ContactId INT
AS
BEGIN
    DELETE FROM Contacts WHERE ContactId = @ContactId;
END;



-- ----- Chat threads -----
CREATE PROCEDURE InsertChatThread
    @UserId     INT,
    @OtherEmail NVARCHAR(150)
AS
BEGIN
    INSERT INTO ChatThreads (UserId, OtherEmail)
    VALUES (@UserId, @OtherEmail);
END;


CREATE PROCEDURE DeleteChatThread
    @ThreadId INT
AS
BEGIN
    DELETE FROM ChatMessages WHERE ThreadId = @ThreadId;
    DELETE FROM ChatThreads  WHERE ThreadId = @ThreadId;
END;



-- ----- Chat messages -----
CREATE PROCEDURE InsertChatMessage
    @ThreadId   INT,
    @SenderName NVARCHAR(100),
    @Content    NVARCHAR(1000)
AS
BEGIN
    INSERT INTO ChatMessages (ThreadId, SenderName, Content)
    VALUES (@ThreadId, @SenderName, @Content);
END;


CREATE PROCEDURE DeleteChatMessage
    @MessageId INT
AS
BEGIN
    DELETE FROM ChatMessages WHERE MessageId = @MessageId;
END;



-- ----- Groups -----
CREATE PROCEDURE InsertGroup
    @GroupName NVARCHAR(100),
    @OwnerId   INT
AS
BEGIN
    INSERT INTO Groups (GroupName, OwnerId)
    VALUES (@GroupName, @OwnerId);

    -- The creator is automatically the first member.
    DECLARE @NewGroupId INT = SCOPE_IDENTITY();
    INSERT INTO GroupMembers (GroupId, UserId)
    VALUES (@NewGroupId, @OwnerId);
END;



CREATE PROCEDURE UpdateGroup
    @GroupId   INT,
    @GroupName NVARCHAR(100)
AS
BEGIN
    UPDATE Groups
    SET GroupName = @GroupName
    WHERE GroupId = @GroupId;
END;


CREATE PROCEDURE DeleteGroup
    @GroupId INT
AS
BEGIN
    DELETE FROM GroupMessages WHERE GroupId = @GroupId;
    DELETE FROM GroupMembers  WHERE GroupId = @GroupId;
    DELETE FROM Groups        WHERE GroupId = @GroupId;
END;


-- ----- Group members -----
CREATE PROCEDURE InsertGroupMember
    @GroupId INT,
    @UserId  INT
AS
BEGIN
    INSERT INTO GroupMembers (GroupId, UserId)
    VALUES (@GroupId, @UserId);
END;

CREATE PROCEDURE DeleteGroupMember
    @MemberId INT
AS
BEGIN
    DELETE FROM GroupMembers WHERE MemberId = @MemberId;
END;


-- ----- Group messages -----
CREATE PROCEDURE InsertGroupMessage
    @GroupId  INT,
    @SenderId INT,
    @Content  NVARCHAR(1000)
AS
BEGIN
    INSERT INTO GroupMessages (GroupId, SenderId, Content)
    VALUES (@GroupId, @SenderId, @Content);
END;



CREATE PROCEDURE DeleteGroupMessage
    @GroupMessageId INT
AS
BEGIN
    DELETE FROM GroupMessages WHERE GroupMessageId = @GroupMessageId;
END;


/* ===========================================================
   4. FUNCTIONS
   =========================================================== */

-- Returns the number of members in a group.
CREATE FUNCTION GetGroupMemberCount (@GroupId INT)
RETURNS INT
AS
BEGIN
    DECLARE @Count INT;
    SELECT @Count = COUNT(*)
    FROM GroupMembers
    WHERE GroupId = @GroupId;
    RETURN @Count;
END;


-- Returns 1 if the user is in the group, otherwise 0.
CREATE FUNCTION IsUserInGroup (@GroupId INT, @UserId INT)
RETURNS BIT
AS
BEGIN
    DECLARE @Found BIT = 0;
    IF EXISTS (SELECT 1 FROM GroupMembers
               WHERE GroupId = @GroupId AND UserId = @UserId)
        SET @Found = 1;
    RETURN @Found;
END;


-- Returns the full name of a user given their Id.
CREATE FUNCTION GetUserName (@UserId INT)
RETURNS NVARCHAR(100)
AS
BEGIN
    DECLARE @Name NVARCHAR(100);
    SELECT @Name = FullName FROM Users WHERE UserId = @UserId;
    RETURN @Name;
END;



/* ===========================================================
   5. TRIGGERS
   =========================================================== */

-- When a new member is added, increase MemberCount on the group.
CREATE TRIGGER trg_GroupMember_AfterInsert
ON GroupMembers
AFTER INSERT
AS
BEGIN
    UPDATE g
    SET MemberCount = MemberCount + 1
    FROM Groups g
    INNER JOIN inserted i ON i.GroupId = g.GroupId;
END;


-- When a member is removed, decrease MemberCount on the group.
CREATE TRIGGER trg_GroupMember_AfterDelete
ON GroupMembers
AFTER DELETE
AS
BEGIN
    UPDATE g
    SET MemberCount = MemberCount - 1
    FROM Groups g
    INNER JOIN deleted d ON d.GroupId = g.GroupId;
END;


-- After a chat message is inserted, update the thread's LastMessage.
CREATE TRIGGER trg_ChatMessage_AfterInsert
ON ChatMessages
AFTER INSERT
AS
BEGIN
    UPDATE t
    SET LastMessage = i.Content
    FROM ChatThreads t
    INNER JOIN inserted i ON i.ThreadId = t.ThreadId;
END;



-- After a group message is inserted, update the group's LastMessage.
CREATE TRIGGER trg_GroupMessage_AfterInsert
ON GroupMessages
AFTER INSERT
AS
BEGIN
    UPDATE g
    SET LastMessage = i.Content
    FROM Groups g
    INNER JOIN inserted i ON i.GroupId = g.GroupId;
END;


-- When IsBlocked is changed on a user, keep Status in sync.
CREATE TRIGGER trg_User_AfterUpdate
ON Users
AFTER UPDATE
AS
BEGIN
    UPDATE u
    SET Status = CASE WHEN i.IsBlocked = 1 THEN 'Blocked' ELSE 'Offline' END
    FROM Users u
    INNER JOIN inserted i ON i.UserId = u.UserId
    INNER JOIN deleted  d ON d.UserId = u.UserId
    WHERE i.IsBlocked <> d.IsBlocked;
END;




/* ===========================================================
   6. SAMPLE DATA
   =========================================================== */

INSERT INTO Users (FullName, Email, Password, Role)
VALUES ('Admin User',   'admin@chatapp.local',   'admin123', 'Admin'),
       ('Student User', 'student@chatapp.local', '1234',     'User'),
       ('Ali Khan',     'ali@chatapp.local',     'pass123',  'User'),
       ('Sara Ahmed',   'sara@chatapp.local',    'pass123',  'User');


-- Two contacts for the student
INSERT INTO Contacts (UserId, ContactUserId, ContactName)
VALUES (2, 3, 'Ali'),
       (2, 4, 'Sara');


-- One demo group with the student as owner
EXEC InsertGroup @GroupName = 'Study Group', @OwnerId = 2;

-- Add Ali and Sara to the group  (group id is 1)
EXEC InsertGroupMember @GroupId = 1, @UserId = 3;
EXEC InsertGroupMember @GroupId = 1, @UserId = 4;

-- A few group messages
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 2, @Content = 'Welcome everyone!';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 3, @Content = 'Hi!';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 4, @Content = 'Hello :)';




SELECT * FROM Users;
SELECT * FROM Contacts;
SELECT * FROM Groups;
SELECT * FROM GroupMembers;
SELECT * FROM GroupMessages
SELECT * FROM ChatMessages

SELECT dbo.GetGroupMemberCount(1) AS MembersInStudyGroup;
SELECT dbo.IsUserInGroup(1, 2)    AS IsStudentInGroup;
SELECT dbo.GetUserName(2)         AS StudentName;

CREATE TABLE GroupMessages_Backup
(
    GroupMessageId INT,
    GroupId        INT,
    SenderId       INT,
    Content        NVARCHAR(1000),
    SentAt         DATETIME
);

CREATE TRIGGER trg_Simple_GroupLimit
ON GroupMessages
AFTER INSERT
AS
BEGIN
    DECLARE @GroupId INT;
    SELECT @GroupId = GroupId FROM inserted;
    IF (SELECT COUNT(*) FROM GroupMessages WHERE GroupId = @GroupId) > 10
    BEGIN
        
        INSERT INTO GroupMessages_Backup
        SELECT *
        FROM GroupMessages
        WHERE GroupId = @GroupId
        AND GroupMessageId NOT IN
        (
            SELECT TOP 10 GroupMessageId
            FROM GroupMessages
            WHERE GroupId = @GroupId
            ORDER BY SentAt DESC
        );

        DELETE FROM GroupMessages
        WHERE GroupId = @GroupId
        AND GroupMessageId NOT IN
        (
            SELECT TOP 10 GroupMessageId
            FROM GroupMessages
            WHERE GroupId = @GroupId
            ORDER BY SentAt DESC
        );
    END
END;

EXEC InsertGroupMessage @GroupId = 1, @SenderId = 2, @Content = 'Msg 4';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 3, @Content = 'Msg 5';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 4, @Content = 'Msg 6';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 2, @Content = 'Msg 7';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 3, @Content = 'Msg 8';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 4, @Content = 'Msg 9';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 2, @Content = 'Msg 10';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 3, @Content = 'Msg 11';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 4, @Content = 'Msg 12';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 2, @Content = 'Msg 13';
EXEC InsertGroupMessage @GroupId = 1, @SenderId = 2, @Content = 'Msg 1553';

CREATE TRIGGER trg_GroupMessages_Batch10
ON GroupMessages
AFTER INSERT
AS
BEGIN
    DECLARE @GroupId INT;

    SELECT @GroupId = GroupId FROM inserted;

    -- When messages exceed 10
    IF (SELECT COUNT(*) FROM GroupMessages WHERE GroupId = @GroupId) > 10
    BEGIN
        -- Move ALL old messages except the latest one
        INSERT INTO GroupMessages_Backup (GroupMessageId, GroupId, SenderId, Content, SentAt)
        SELECT GroupMessageId, GroupId, SenderId, Content, SentAt
        FROM GroupMessages
        WHERE GroupId = @GroupId
        AND GroupMessageId NOT IN
        (
            SELECT TOP 1 GroupMessageId
            FROM GroupMessages
            WHERE GroupId = @GroupId
            ORDER BY SentAt DESC
        );

        -- Delete all old messages (keep only latest)
        DELETE FROM GroupMessages
        WHERE GroupId = @GroupId
        AND GroupMessageId NOT IN
        (
            SELECT TOP 1 GroupMessageId
            FROM GroupMessages
            WHERE GroupId = @GroupId
            ORDER BY SentAt DESC
        );
    END
END;

SELECT * FROM GroupMessages_Backup