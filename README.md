# DBChatApp - Real-Time Chat Application

A Windows Presentation Foundation (WPF) desktop chat application with role-based admin panel, user messaging, contact management, and group chat features. Built with .NET 10, SQL Server, and MVVM architecture.

---

## Table of Contents

1. [Project Overview](#project-overview)
2. [Architecture](#architecture)
3. [Technology Stack](#technology-stack)
4. [Database Design](#database-design)
5. [User Roles & Workflows](#user-roles--workflows)
6. [Key Features](#key-features)
7. [Real-Time Communication](#real-time-communication)
8. [Security](#security)
9. [Installation & Setup](#installation--setup)
10. [Usage Guide](#usage-guide)
11. [File Structure](#file-structure)
12. [Future Enhancements](#future-enhancements)

---

## Project Overview

**DBChatApp** is a full-featured desktop chat application designed for:

- **Regular Users**: Send direct messages, manage contacts, create and chat in groups.
- **Admins**: Manage users (create, edit, delete, block/unblock), view system statistics.

The application enforces role-based access control at login and provides real-time message delivery between users through database polling with a 2-second refresh interval.

### Key Objectives

- ✅ Persistent data storage (SQL Server database)
- ✅ Role-based authentication (User vs Admin)
- ✅ Direct messaging with bidirectional message delivery
- ✅ Contact validation against existing registered users
- ✅ Active users discovery and quick-add to contacts
- ✅ User presence tracking (Online/Offline status)
- ✅ Admin user management dashboard
- ✅ Password hashing with secure storage

---

## Architecture

### Layered Architecture (MVVM)

The application follows a **Model-View-ViewModel** pattern with clear separation of concerns:

```
┌─────────────────────────────────────────────────────────┐
│                  PRESENTATION LAYER (WPF)               │
│  ┌──────────────────────────────────────────────────┐  │
│  │  Views (XAML)                                    │  │
│  │  - LoginWindow.xaml                              │  │
│  │  - MainWindow.xaml (User Chat)                   │  │
│  │  - AdminWindow.xaml (Admin Dashboard)            │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                          ↓
┌─────────────────────────────────────────────────────────┐
│                  VIEW-MODEL LAYER                       │
│  ┌──────────────────────────────────────────────────┐  │
│  │  ViewModels                                      │  │
│  │  - LoginViewModel (Authentication)               │  │
│  │  - MainWindowViewModel (User Chat Logic)         │  │
│  │  - AdminWindowViewModel (Admin Logic)            │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                          ↓
┌─────────────────────────────────────────────────────────┐
│                  SERVICE LAYER                          │
│  ┌──────────────────────────────────────────────────┐  │
│  │  Services                                        │  │
│  │  - AuthService (Login, Presence)                 │  │
│  │  - ChatService (Messages, Contacts, Chats)       │  │
│  │  - AdminService (User Management)                │  │
│  │  - DatabaseInitializer (Schema & Seeds)          │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
                          ↓
┌─────────────────────────────────────────────────────────┐
│                   DATA LAYER                            │
│  ┌──────────────────────────────────────────────────┐  │
│  │  SQL Server Database                             │  │
│  │  - Users, ChatThreads, Contacts                  │  │
│  │  - ChatMessages, Groups, GroupMessages           │  │
│  └──────────────────────────────────────────────────┘  │
└─────────────────────────────────────────────────────────┘
```

### Component Interaction Flow

```
LOGIN FLOW:
User Input (Email/Password)
    ↓
LoginViewModel.Login()
    ↓
AuthService.Login() → Verify Credentials → Set Presence (Online)
    ↓
Role Check → Route to MainWindow (User) OR AdminWindow (Admin)

MESSAGE FLOW:
Sender sends message to Recipient
    ↓
ChatService.SendChatMessage()
    ↓
1. Save message in sender's thread (IsOutgoing = true)
2. Find recipient by thread email
3. Create/Find recipient's chat thread
4. Save message in recipient's thread (IsOutgoing = false)
    ↓
MainWindowViewModel.RefreshRealtimeState() [every 2 seconds]
    ↓
Load new messages & update UI
```

---

## Technology Stack

| Layer | Technology | Purpose |
|-------|-----------|---------|
| **UI Framework** | WPF (XAML/C#) | Desktop UI rendering with data binding |
| **.NET Runtime** | .NET 10 | Modern C# language features, async/await |
| **Database** | SQL Server (Microsoft SQL Server) | Persistent data storage |
| **Architecture Pattern** | MVVM | Separation of concerns, testability |
| **Data Access** | ADO.NET (SqlCommand) | Direct SQL execution, parameterized queries |
| **Authentication** | PBKDF2 Hashing | Secure password storage |
| **Async Model** | DispatcherTimer + Polling | Real-time UI updates every 2 seconds |

---

## Database Design

### Schema Overview

```sql
-- Users Table
CREATE TABLE dbo.Users (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    FullName NVARCHAR(120) NOT NULL,
    Email NVARCHAR(256) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(128) NOT NULL,
    Role NVARCHAR(20) NOT NULL,           -- "User" or "Admin"
    Status NVARCHAR(50) NOT NULL,         -- "Online" or "Offline"
    IsBlocked BIT NOT NULL DEFAULT(0)
);

-- Chat Threads (1-to-1 conversations)
CREATE TABLE dbo.ChatThreads (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    DisplayName NVARCHAR(120) NOT NULL,   -- Name shown in chat list
    Email NVARCHAR(256) NOT NULL,         -- Recipient email
    Status NVARCHAR(50) NOT NULL,
    LastMessage NVARCHAR(300) NOT NULL,
    FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
);

-- Messages within chat threads
CREATE TABLE dbo.ChatMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    ThreadId UNIQUEIDENTIFIER NOT NULL,
    SenderName NVARCHAR(120) NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    IsOutgoing BIT NOT NULL,              -- Sent by thread owner
    SentAt DATETIME2 NOT NULL,
    FOREIGN KEY (ThreadId) REFERENCES dbo.ChatThreads(Id) ON DELETE CASCADE
);

-- User Contacts
CREATE TABLE dbo.Contacts (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    ContactUserId UNIQUEIDENTIFIER NULL,  -- Link to registered user
    Name NVARCHAR(120) NOT NULL,
    Email NVARCHAR(256) NOT NULL,
    FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (ContactUserId) REFERENCES dbo.Users(Id)
);

-- Group Chats
CREATE TABLE dbo.Groups (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    UserId UNIQUEIDENTIFIER NOT NULL,
    Name NVARCHAR(120) NOT NULL,
    MemberCount INT NOT NULL,
    LastMessage NVARCHAR(300) NOT NULL,
    FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE CASCADE
);

-- Group Messages
CREATE TABLE dbo.GroupMessages (
    Id UNIQUEIDENTIFIER PRIMARY KEY,
    GroupId UNIQUEIDENTIFIER NOT NULL,
    SenderName NVARCHAR(120) NOT NULL,
    Content NVARCHAR(MAX) NOT NULL,
    IsOutgoing BIT NOT NULL,
    SentAt DATETIME2 NOT NULL,
    FOREIGN KEY (GroupId) REFERENCES dbo.Groups(Id) ON DELETE CASCADE
);
```

### Key Design Decisions

1. **GUID Primary Keys**: Universally unique identifiers for all entities.
2. **ChatThreads (Duplicated Thread Pattern)**: Each user has their own thread entry for the same conversation to enable independent message storage and ordering.
3. **IsOutgoing Flag**: Boolean to distinguish sent (true) vs received (false) messages in UI rendering.
4. **ContactUserId Link**: Optional foreign key to validate contacts are real registered users.
5. **Cascade Deletes**: Deleting a user cascades to their threads, contacts, and messages (data cleanup).

---

## User Roles & Workflows

### 1. Regular User Workflow

#### Authentication
```
1. Launch Application → LoginWindow appears
2. Enter email (student@chatapp.local) & password (1234)
3. Click Login → AuthService validates credentials
4. If valid:
   - Password hash verified (PBKDF2)
   - Check if account is blocked by admin
   - Set user Status = "Online" in database
   - Route to MainWindow (User Chat Interface)
5. If invalid:
   - Display error message
   - Stay on login screen
```

#### Contact Management
```
Add Contact by Email:
1. Go to Contacts tab
2. Enter target user email in "Email" field
3. Click "+ Add" button
4. System validates:
   - Email exists in Users table
   - User is not blocked
   - Not already in contacts
   - Not self-add
5. If valid → Contact added to Contacts list
   If invalid → Error message displayed

View Active Users:
1. Go to Contacts tab
2. "Active Users" panel shows all online users (Status = "Online")
3. Click "Add" button on any active user
4. User automatically added to contacts
```

#### Direct Messaging
```
Start a Chat:
1. Click contact name in Contacts list
2. Click "Chat" button or double-click contact
3. MainWindow opens Chat tab with conversation history
4. Type message → Click "Send" OR Press Enter
5. Message saves in:
   - Sender's ChatThread (IsOutgoing = true)
   - Recipient's ChatThread (IsOutgoing = false) [if recipient exists]

Receive Messages:
1. Every 2 seconds, MainWindowViewModel.RefreshRealtimeState() runs
2. Fetches latest ChatMessages from database
3. UI updates with new incoming messages
4. Message displayed on left (incoming) or right (outgoing)

Delete Chat:
1. Select chat in Chats tab
2. Click "Delete Chat" button
3. Deletes ChatThread & all ChatMessages for that conversation
4. Chat removed from list
```

#### Group Chat
```
Create Group:
1. Go to Groups tab
2. Enter group name
3. Click "Create Group" → Group created with MemberCount = 1

Send Group Message:
1. Select group → Type message → Click "Send"
2. Message saved in GroupMessages table
3. All members can view (basic implementation)

Delete Group:
1. Select group → Click "Remove" button
2. Deletes Group & all GroupMessages
```

---

### 2. Admin Workflow

#### Authentication
```
Same as User, but:
- Email: admin@chatapp.local
- Password: admin123
- Role = "Admin" → Routes to AdminWindow instead
```

#### Dashboard
```
Admin Panel shows:
- Total Users (all registered users)
- Active Users (Status = "Online" AND IsBlocked = 0)
- Blocked Users (IsBlocked = 1)
- Real-time stats updated on load
```

#### User Management
```
Create User:
1. Fill form: Username, Email, Password, Role
2. Labels clearly indicate each field
3. Click "+ Add User"
4. System validates:
   - All fields required
   - Email unique
5. Password hashed with PBKDF2 → stored in database
6. User added to Users table, appears in list

Edit User:
1. Click "Edit" button on user row
2. Form populates with user details
3. Password field is empty (security: not displayed)
4. Modify Name, Email, Role as needed
5. To change password: enter new password
   To keep existing: leave password empty
6. Click "Update User"

Block/Unblock User:
1. Click "Block/Unblock" button
2. Toggles IsBlocked flag in database
3. Sets Status = "Blocked" or "Active"
4. Blocked users cannot login (checked in AuthService.Login)

Delete User:
1. Click "Delete" button
2. User removed from database
3. Cascades: All their threads, contacts, messages deleted

Search Users:
1. Type in search box at top
2. List filters by Name or Email (case-insensitive)
```

---

## Key Features

### ✅ Authentication & Authorization

**Login System**
- Email + Password authentication
- PBKDF2 password hashing (secure storage)
- Role-based routing: User → MainWindow, Admin → AdminWindow
- Block detection: Blocked users cannot login
- Presence tracking: Set Online at login, Offline at logout

**Code Reference:**
```csharp
// AuthService.cs
public User? Login(string email, string password)
{
    // Verify email exists
    // Verify password hash matches
    // Check IsBlocked flag
    // Return User with Role
}

public void SetPresence(string userId, bool isOnline)
{
    // Update Status = "Online" or "Offline"
}
```

---

### ✅ Contact Management

**Features:**
- Add contacts by email with validation
- Cannot add non-existent users (checked against Users table)
- Cannot add duplicate contacts
- Cannot add yourself
- View active users and quick-add to contacts
- Edit existing contacts
- Delete contacts (cascades to remove related chat thread)

**Code Reference:**
```csharp
// ChatService.cs
public Contact AddContactFromUser(string targetUserId)
{
    // Validate target user exists & is not blocked
    // Check for duplicates
    // Create Contact with ContactUserId link
}

public Contact SaveContact(Contact contact)
{
    // Create: Validates via CreateValidatedContact
    // Update: Just changes Name (email immutable)
}
```

---

### ✅ Direct Messaging (Core Feature)

**Bidirectional Message Delivery:**

When User A sends message to User B:

1. **Database Operation** (Transactional):
   - Insert message in A's ChatThread (IsOutgoing = true)
   - Find B's email from A's thread
   - Locate B's user record
   - Create or find B's reciprocal ChatThread
   - Insert same message in B's thread (IsOutgoing = false)
   - Update both threads' LastMessage

2. **UI Refresh** (Polling):
   - Every 2 seconds, MainWindowViewModel runs RefreshRealtimeState()
   - Fetches ChatMessages from database
   - Updates UI with new messages instantly
   - No app restart needed

**Code Reference:**
```csharp
// ChatService.cs
public Message SendChatMessage(string threadId, string text, string senderName)
{
    // 1. Save in sender's thread (IsOutgoing = true)
    // 2. Find recipient email from thread
    // 3. Get recipient's user record
    // 4. Ensure recipient has reciprocal thread
    // 5. Save message in recipient's thread (IsOutgoing = false)
    // Both in same transaction
}
```

---

### ✅ Active Users Discovery

Users can see all currently online users and add them as contacts directly:

```
Contacts Tab → "Active Users" Panel
Shows:
- All users with Status = "Online"
- All users with IsBlocked = 0
- Excludes self
- Sorted by Name

Action: Click "Add" → User added to contacts instantly
```

---

### ✅ Admin User Management

**Dashboard Stats:**
- Total Users: COUNT(*)
- Active Users: COUNT(*) WHERE IsBlocked = 0
- Blocked Users: COUNT(*) WHERE IsBlocked = 1

**User CRUD:**
- **Create**: Username, Email, Password, Role
- **Read**: List all users with search/filter
- **Update**: Edit Name, Email, Role; optionally change password
- **Delete**: Remove user and cascade deletions

**Block/Unblock:**
- Toggle user access without deletion
- Blocked users see login error message
- Status updates in real-time

---

## Real-Time Communication

### Polling-Based Architecture

The application uses **database polling** instead of WebSockets/SignalR for simplicity:

```
User A                              Database                    User B
   │                                   │                           │
   │─── Send Message ──────────────────>                          │
   │                              Store in A's thread             │
   │                              Store in B's thread             │
   │                                   │                           │
   │                          (every 2 seconds)                   │
   │                                   |                           │
   │<───── Refresh ─────────────────────|───────── Refresh ───────<
   │    (Load messages)           Fetch from DB      (Load messages)
   │         │                         │                    │
   │    Display in UI             Query ChatMessages   Display in UI
```

**Implementation:**
```csharp
// MainWindowViewModel.cs
_refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
_refreshTimer.Tick += (_, _) => RefreshRealtimeState();
_refreshTimer.Start();

private void RefreshRealtimeState()
{
    ReloadActiveUsers();     // Fetch all online users
    ReloadChats();           // Fetch chat threads with latest messages
    ReloadContacts();        // Fetch contacts
    
    if (SelectedChat is not null)
    {
        LoadChatConversation(SelectedChat);  // Fetch messages for active chat
    }
}
```

**Advantages:**
- ✅ Simple implementation (no WebSocket server)
- ✅ Works over standard database connections
- ✅ Stateless (server doesn't manage connections)

**Limitations:**
- ⚠️ 2-second latency (not real-time)
- ⚠️ Higher database load with many users
- ⚠️ Not suitable for production at scale

---

## Security

### 1. Password Hashing

**Implementation:** PBKDF2 (Password-Based Key Derivation Function 2)

```csharp
// PasswordHasher.cs
public static string Hash(string password)
{
    using var rfc2898 = new Rfc2898DeriveBytes(
        password,
        salt: Encoding.UTF8.GetBytes("fixed-salt"),
        iterations: 10000,
        hashAlgorithm: HashAlgorithmName.SHA256
    );
    return Convert.ToBase64String(rfc2898.GetBytes(32));
}

public static bool Verify(string password, string hash)
{
    var hashOfInput = Hash(password);
    return hashOfInput == hash;
}
```

**Security Note:** Production should use salted hashing with random per-user salt.

---

### 2. Contact Validation

Users cannot add arbitrary contacts. System validates:

```csharp
// ChatService.cs - CreateValidatedContact()
- Target user EXISTS in Users table
- Target user is NOT blocked (IsBlocked = 0)
- Self-add REJECTED
- Duplicate add REJECTED
```

---

### 3. Blocked User Protection

- Blocked users cannot login (checked at authentication)
- Blocked users cannot receive messages
- Blocked users appear offline to other users

```csharp
// AuthService.cs - Login()
if (reader.GetBoolean(6))  // IsBlocked = true
{
    throw new InvalidOperationException("This account is blocked by admin.");
}
```

---

### 4. SQL Injection Prevention

All database queries use parameterized SQL:

```csharp
using var command = connection.CreateCommand();
command.CommandText = @"
SELECT * FROM dbo.Users WHERE Email = @Email AND IsBlocked = 0;
";
command.Parameters.AddWithValue("@Email", email);  // Safe from SQL injection
```

---

## Installation & Setup

### Prerequisites

- **Operating System**: Windows 10 or later
- **.NET 10 SDK**: Download from [dotnet.microsoft.com](https://dotnet.microsoft.com/download)
- **SQL Server 2019+**: Express edition or higher
- **Visual Studio 2022+** (or any C# IDE)

### Step 1: Clone & Open Project

```powershell
# Navigate to project directory
cd "C:\Users\hasnain\Desktop\Chat Application\DBChatApp\"

# Open in Visual Studio
start DBChatApp.sln
```

### Step 2: Configure Database Connection

Edit `DatabaseSettings.cs`:

```csharp
public static class DatabaseSettings
{
    public const string ServerName = "localhost";      // Change to your SQL Server
    public const string DatabaseName = "ChatAppDb";
    public const string UserId = "sa";                 // SA or Windows Auth
    public const string Password = "YourPassword";     // If SA, provide password
}
```

### Step 3: Initialize Database

On first run, `App.xaml.cs` calls:

```csharp
// App.xaml.cs
var initializer = new DatabaseInitializer();
initializer.EnsureCreated();
```

This automatically:
- ✅ Creates database if missing
- ✅ Creates all tables
- ✅ Seeds admin and student users
- ✅ Cleans legacy demo data

### Step 4: Build & Run

```powershell
# Build
dotnet build

# Run
dotnet run

# Or in Visual Studio: Press F5
```

### Default Login Credentials

```
Admin Account:
  Email: admin@chatapp.local
  Password: admin123

Student User:
  Email: student@chatapp.local
  Password: 1234
```

---

## Usage Guide

### For Regular Users

#### Scenario 1: Add a Contact and Chat

```
1. Login as student@chatapp.local / 1234
2. Go to Contacts tab
3. Enter another user's email in "Email" field
   (e.g., jawad@email.com)
4. Click "+ Add" button
5. Contact appears in Contacts list
6. Click "Chat" button next to contact
7. Chat window opens with message history
8. Type message → Click "Send"
9. Message appears immediately for sender,
   appears on recipient side within 2 seconds
```

#### Scenario 2: Discover Active Users

```
1. Go to Contacts tab
2. Scroll down to "Active Users" section
3. View all currently online users
4. Click "Add" button on any user
5. User automatically added to contacts
6. Start chatting immediately
```

#### Scenario 3: Delete Chat or Contact

```
Delete Chat:
1. Go to Chats tab
2. Select a chat
3. Click "Delete Chat" button
4. Chat thread removed

Delete Contact:
1. Go to Contacts tab
2. Find contact in list
3. Click "Delete" button
4. Contact removed (linked chat also deleted)
```

---

### For Admin Users

#### Scenario 1: Create New User

```
1. Login as admin@chatapp.local / admin123
2. In "Create User" form, enter:
   - Username: "Jawad"
   - Email: "jawad@chatapp.com"
   - Password: "secure123"
   - Role: "User"
3. Click "+ Add User"
4. New user appears in Users List
5. User can now login with those credentials
```

#### Scenario 2: Edit User & Reset Password

```
1. In Users List, find user
2. Click "Edit" button
3. Form populates with user details
4. Change Name or Email if needed
5. To change password: Enter new password
   To keep existing: Leave password empty
6. Modify Role if needed
7. Click "Update User"
```

#### Scenario 3: Block a User

```
1. Find user in Users List
2. Click "Block/Unblock" button
3. User's status changes to "Blocked"
   Status color turns red
4. Blocked user:
   - Cannot login
   - Cannot receive messages
   - Appears offline
```

#### Scenario 4: Delete User

```
1. Find user in Users List
2. Click "Delete" button
3. User removed from system
4. Cascades: All chats, contacts, messages deleted
```

#### Scenario 5: Search Users

```
1. Type user name or email in search box
2. List filters in real-time
3. Shows matching users only
4. Clear search to see all users
```

---

## File Structure

```
DBChatApp/
├── Models/                          # Data models
│   ├── User.cs                      # User entity
│   ├── Contact.cs                   # Contact entity
│   ├── Message.cs                   # Message entity
│   ├── Group.cs                     # Group entity
│   ├── AdminUserItem.cs             # Admin UI user model
│   └── ChatSection.cs               # Enum: Chats/Groups/Contacts
│
├── Services/                        # Business logic & database access
│   ├── AuthService.cs               # Login & presence management
│   ├── ChatService.cs               # Messaging, contacts, groups
│   ├── AdminService.cs              # User CRUD operations
│   ├── DatabaseInitializer.cs       # Schema creation & seeding
│   ├── DatabaseSettings.cs          # Connection strings
│   ├── SqlConnectionFactory.cs      # Database connection pooling
│   └── PasswordHasher.cs            # PBKDF2 hashing
│
├── ViewModels/                      # MVVM view models
│   ├── BaseViewModel.cs             # INotifyPropertyChanged base
│   ├── LoginViewModel.cs            # Login logic & validation
│   ├── MainWindowViewModel.cs       # User chat logic & real-time refresh
│   ├── AdminWindowViewModel.cs      # Admin user management logic
│   └── ViewModelLocator.cs          # ViewModel dependency injection
│
├── Views/                           # WPF windows & UI
│   ├── LoginWindow.xaml/.cs         # Login screen
│   ├── AdminWindow.xaml/.cs         # Admin dashboard
│   └── MainWindow.xaml/.cs          # User chat interface
│
├── Helpers/                         # Utility classes
│   ├── RelayCommand.cs              # ICommand implementation
│   ├── BaseViewModel.cs             # MVVM base class
│   └── PasswordBoxHelper.cs         # WPF password box binding
│
├── App.xaml/.cs                     # Application entry point
└── README.md                        # This file
```

---

## Key Classes & Responsibilities

### Models

| Class | Responsibility |
|-------|-----------------|
| `User` | User entity (Id, Name, Email, Role, Status) |
| `Contact` | Contact entity with link to registered user |
| `Message` | Chat/Group message (Id, Content, IsOutgoing, SentAt) |
| `Group` | Group chat entity |
| `AdminUserItem` | ViewModel-specific user model for admin panel |

### Services

| Service | Key Methods |
|---------|-------------|
| `AuthService` | `Login()`, `SetPresence()` |
| `ChatService` | `SendChatMessage()`, `GetChats()`, `GetContacts()`, `AddContactFromUser()`, `GetActiveUsers()` |
| `AdminService` | `CreateUser()`, `UpdateUser()`, `DeleteUser()`, `SetBlocked()` |
| `DatabaseInitializer` | `EnsureCreated()`, `EnsureSchemaExists()`, `SeedCoreUsers()` |

### ViewModels

| ViewModel | Bindings & Commands |
|-----------|---------------------|
| `LoginViewModel` | `Email`, `Password`, `LoginCommand` |
| `MainWindowViewModel` | `Chats`, `Contacts`, `ActiveUsers`, `SendMessageCommand`, `AddActiveUserToContactsCommand` |
| `AdminWindowViewModel` | `Users`, `TotalUsers`, `ActiveUsers`, `BlockedUsers`, `SaveUserCommand`, `DeleteUserCommand` |

---

## Data Flow Examples

### Example 1: User A Sends Message to User B

```
1. User A enters message in chat window
2. Clicks "Send" → SendMessageCommand executes
3. MainWindowViewModel.SendMessage()
   │
   └─> ChatService.SendChatMessage(threadId, text, senderName)
       │
       ├─> Insert in ChatMessages (Sender's thread, IsOutgoing=true)
       ├─> Get recipient email from ChatThread
       ├─> Find recipient User record
       ├─> Create/find recipient's reciprocal ChatThread
       └─> Insert in ChatMessages (Recipient's thread, IsOutgoing=false)
           [Both in single transaction]
4. MessageInput cleared, UI updates
5. Every 2 seconds, User B's RefreshRealtimeState() runs
   │
   └─> MainWindowViewModel.RefreshRealtimeState()
       │
       ├─> ReloadChats() → Fetches updated ChatThreads
       ├─> LoadChatConversation() → Fetches new ChatMessages
       └─> UI updates → Message appears on User B's screen
```

---

### Example 2: Admin Blocks a User

```
1. Admin clicks "Block/Unblock" button on user row
2. AdminWindowViewModel.ToggleBlockUser()
   │
   └─> AdminService.SetBlocked(userId, true)
       │
       └─> UPDATE dbo.Users
           SET IsBlocked = 1,
               Status = 'Blocked'
           WHERE Id = @Id
3. User's status in list changes to "Blocked" (red)
4. Next time blocked user tries to login:
   │
   └─> AuthService.Login()
       │
       └─> if (IsBlocked) throw InvalidOperationException
           "This account is blocked by admin."
5. Blocked user sees error, cannot proceed
```

---

## Error Handling & Validation

### Input Validation

**Contact Addition:**
```csharp
// Cannot add if:
- Email doesn't exist in Users table
- User is blocked (IsBlocked = 1)
- Already in contacts
- Self-add attempt
// Error shown in UI: ErrorMessage property
```

**User Creation:**
```csharp
// Cannot create if:
- Fields empty (Name, Email, Password)
- Email already exists (UNIQUE constraint)
// Admin sees error in ErrorMessage textblock
```

### Exception Handling

Services throw `InvalidOperationException` with descriptive messages:

```csharp
throw new InvalidOperationException("Target user does not exist.");
throw new InvalidOperationException("This user is already in contacts.");
throw new InvalidOperationException("You cannot add yourself as contact.");
```

ViewModels catch and display errors:

```csharp
try { ... }
catch (InvalidOperationException exception)
{
    ErrorMessage = exception.Message;  // Shows in UI
}
```

---

## Performance Considerations

### Polling Refresh Strategy

- **Interval**: 2 seconds (configurable)
- **Operations per refresh**:
  1. Fetch active users list (~50-100 users)
  2. Fetch user's chat threads (~5-20 threads)
  3. Fetch chat messages for selected thread (~100+ messages)
  4. Fetch contacts list (~10-50 contacts)

**Database Load:**
- ~60 queries per minute per user
- Suitable for < 100 concurrent users
- For 1000+ users, implement SignalR/WebSockets

### Query Optimization Tips

1. **Index on status-based queries:**
   ```sql
   CREATE INDEX idx_users_status_blocked 
   ON dbo.Users(Status, IsBlocked);
   ```

2. **Index on foreign keys:**
   ```sql
   CREATE INDEX idx_chatthreads_userid 
   ON dbo.ChatThreads(UserId);
   ```

3. **Pagination for large datasets** (future enhancement)

---

## Future Enhancements

### Phase 2: Real-Time Messaging with SignalR

Replace polling with push-based updates:

```csharp
// Pseudo-code
services.AddSignalR();

public class ChatHub : Hub
{
    public async Task SendMessage(string recipientId, string message)
    {
        // Save to database
        // Push to recipient in real-time
        await Clients.User(recipientId).SendAsync("ReceiveMessage", message);
    }
}
```

**Benefits:**
- ✅ Sub-second message delivery
- ✅ Reduced database load
- ✅ Scalable to 1000s of users
- ✅ Presence tracking via Hub connections

---

### Phase 3: Group Chat Enhancements

Current implementation is basic. Enhancements:

1. **Member Management**: Add/remove specific users from groups
2. **Role-Based Permissions**: Admin, Moderator, Member roles
3. **Read Receipts**: Track who read which messages
4. **Typing Indicators**: "User is typing..." notifications

---

### Phase 4: Mobile App

Build a cross-platform mobile client (MAUI):

```csharp
// Same backend services
// Different UI layer (XAML for mobile)
// Data sync across devices
```

---

### Phase 5: Advanced Features

- 🎯 File sharing in chats
- 🎯 Message search/filtering
- 🎯 Voice/video calls (via WebRTC)
- 🎯 Message encryption (E2E)
- 🎯 User profiles & avatars
- 🎯 Notification system (desktop, mobile)
- 🎯 User activity logs (admin audit trail)
- 🎯 Dark mode theme

---

## Troubleshooting

### Issue: Cannot Connect to Database

**Solution:**
1. Verify SQL Server is running: `services.msc` → look for SQL Server
2. Check `DatabaseSettings.cs` for correct server name & port
3. Test connection string in SSMS (SQL Server Management Studio)
4. Check Windows firewall allows SQL Server port (1433)

### Issue: Login Fails with Valid Credentials

**Solution:**
1. Verify user exists: Query `SELECT * FROM dbo.Users WHERE Email = @Email`
2. Check if user is blocked: `IsBlocked = 1`
3. Verify database is initialized (check DatabaseInitializer logs)

### Issue: Messages Not Appearing on Other User's Side

**Solution:**
1. Check both users have active login sessions
2. Verify refresh timer is running (every 2 seconds)
3. Check database for ChatMessages entries (query ChatMessages table)
4. Verify recipient's ChatThread exists with sender's email

### Issue: Admin Cannot Create User

**Solution:**
1. Check all form fields are filled
2. Verify email is unique (not already in Users)
3. Check ErrorMessage textblock for specific error
4. Review AdminService.CreateUser() exception handling

---

## Contributing & Development

### Code Standards

- **Naming**: PascalCase for public members, camelCase for private
- **MVVM Pattern**: Keep business logic in ViewModels/Services, not UI
- **Database**: All queries parameterized, no SQL injection risks
- **Comments**: Document complex business logic, not obvious code

### Testing

Currently no unit tests. Recommended for future:

```csharp
// Test: ChatService message delivery
[TestMethod]
public void SendChatMessage_CreatesThreadForRecipient()
{
    // Arrange: Create sender & recipient
    // Act: Send message
    // Assert: Message exists in both threads
}
```

---

## Support & Contact

For issues, feature requests, or contributions:

- 📧 Email: [your-email@example.com]
- 🐛 Bug Reports: Document with steps to reproduce
- 💡 Features: Include use case & business value

---

## License

This project is provided as-is for educational and demonstration purposes.

---

## Summary

**DBChatApp** demonstrates a complete Windows desktop application with:

✅ **Layered Architecture**: Clean separation of presentation, logic, and data  
✅ **Role-Based Access**: Admin & User roles with distinct workflows  
✅ **Persistent Storage**: SQL Server with relational schema  
✅ **Real-Time Messaging**: Database polling with 2-second refresh  
✅ **Security**: Password hashing, contact validation, user blocking  
✅ **User Experience**: Intuitive MVVM UI with clear error handling  

The codebase serves as a template for building desktop applications in .NET 10 with WPF and SQL Server, suitable for learning MVVM patterns, database design, and real-time application development.

---

**Version**: 1.0  
**Last Updated**: 2024  
**Platform**: .NET 10 on Windows
