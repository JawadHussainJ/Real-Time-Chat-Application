using DBChatApp.Models;
using Microsoft.Data.SqlClient;

namespace DBChatApp.Services;

public sealed class ChatService
{
    private readonly SqlConnectionFactory _connectionFactory = new();
    private readonly string _userId;

    public ChatService(string userId)
    {
        _userId = userId;
    }

    public IReadOnlyList<User> GetChats()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, DisplayName, Email, Status, LastMessage
FROM dbo.ChatThreads
WHERE UserId = @UserId
ORDER BY DisplayName;";
        command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));

        var items = new List<User>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new User
            {
                Id = reader.GetGuid(0).ToString(),
                Name = reader.GetString(1),
                Email = reader.GetString(2),
                Status = reader.GetString(3),
                LastMessage = reader.GetString(4)
            });
        }

        return items;
    }

    public IReadOnlyList<User> GetActiveUsers()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, FullName, Email, Status
FROM dbo.Users
WHERE Id <> @CurrentUserId
  AND IsBlocked = 0
  AND Status = 'Online'
ORDER BY FullName;";
        command.Parameters.AddWithValue("@CurrentUserId", Guid.Parse(_userId));

        var users = new List<User>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(new User
            {
                Id = reader.GetGuid(0).ToString(),
                Name = reader.GetString(1),
                Email = reader.GetString(2),
                Status = reader.GetString(3)
            });
        }

        return users;
    }

    public User StartChat(Contact contact)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var findCommand = connection.CreateCommand();
        findCommand.CommandText = @"
SELECT TOP (1) Id, DisplayName, Email, Status, LastMessage
FROM dbo.ChatThreads
WHERE UserId = @UserId AND Email = @Email;";
        findCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        findCommand.Parameters.AddWithValue("@Email", contact.Email);

        using var reader = findCommand.ExecuteReader();
        if (reader.Read())
        {
            return new User
            {
                Id = reader.GetGuid(0).ToString(),
                Name = reader.GetString(1),
                Email = reader.GetString(2),
                Status = reader.GetString(3),
                LastMessage = reader.GetString(4)
            };
        }

        reader.Close();

        var threadId = Guid.NewGuid();
        using var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = @"
INSERT INTO dbo.ChatThreads (Id, UserId, DisplayName, Email, Status, LastMessage)
VALUES (@Id, @UserId, @DisplayName, @Email, @Status, @LastMessage);";
        insertCommand.Parameters.AddWithValue("@Id", threadId);
        insertCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        insertCommand.Parameters.AddWithValue("@DisplayName", contact.Name);
        insertCommand.Parameters.AddWithValue("@Email", contact.Email);
        insertCommand.Parameters.AddWithValue("@Status", "Online");
        insertCommand.Parameters.AddWithValue("@LastMessage", string.Empty);
        insertCommand.ExecuteNonQuery();

        return new User
        {
            Id = threadId.ToString(),
            Name = contact.Name,
            Email = contact.Email,
            Status = "Online",
            LastMessage = string.Empty
        };
    }

    public IReadOnlyList<Contact> GetContacts()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, ContactUserId, Name, Email
FROM dbo.Contacts
WHERE UserId = @UserId
ORDER BY Name;";
        command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));

        var items = new List<Contact>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new Contact
            {
                Id = reader.GetGuid(0).ToString(),
                ContactUserId = reader.IsDBNull(1) ? string.Empty : reader.GetGuid(1).ToString(),
                Name = reader.GetString(2),
                Email = reader.GetString(3)
            });
        }

        return items;
    }

    public IReadOnlyList<Group> GetGroups()
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        // A user sees every group they are a member of (not just groups they created).
        command.CommandText = @"
SELECT g.Id, g.Name, g.MemberCount, g.LastMessage, g.UserId
FROM dbo.Groups g
INNER JOIN dbo.GroupMembers m ON m.GroupId = g.Id
WHERE m.UserId = @UserId
ORDER BY g.Name;";
        command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));

        var items = new List<Group>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new Group
            {
                Id = reader.GetGuid(0).ToString(),
                Name = reader.GetString(1),
                MemberCount = reader.GetInt32(2),
                LastMessage = reader.GetString(3),
                OwnerUserId = reader.GetGuid(4).ToString()
            });
        }

        return items;
    }

    public IReadOnlyList<GroupMember> GetGroupMembers(string groupId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT m.Id, m.GroupId, m.UserId, m.FullName, m.Email,
       CASE WHEN g.UserId = m.UserId THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsOwner
FROM dbo.GroupMembers m
INNER JOIN dbo.Groups g ON g.Id = m.GroupId
WHERE m.GroupId = @GroupId
ORDER BY IsOwner DESC, m.FullName;";
        command.Parameters.AddWithValue("@GroupId", Guid.Parse(groupId));

        var items = new List<GroupMember>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new GroupMember
            {
                Id = reader.GetGuid(0).ToString(),
                GroupId = reader.GetGuid(1).ToString(),
                UserId = reader.GetGuid(2).ToString(),
                FullName = reader.GetString(3),
                Email = reader.GetString(4),
                IsOwner = reader.GetBoolean(5)
            });
        }

        return items;
    }

    public IReadOnlyList<Message> GetChatMessages(string threadId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT Id, SenderName, Content, IsOutgoing, SentAt
FROM dbo.ChatMessages
WHERE ThreadId = @ThreadId
ORDER BY SentAt;";
        command.Parameters.AddWithValue("@ThreadId", Guid.Parse(threadId));

        return ReadMessages(command);
    }

    public IReadOnlyList<Message> GetGroupMessages(string groupId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var command = connection.CreateCommand();
        // IsOutgoing is computed per viewer: a message is "outgoing" only if the
        // current user sent it. Legacy rows without SenderUserId fall back to the
        // stored IsOutgoing flag (from the creator's perspective).
        command.CommandText = @"
SELECT Id, SenderUserId, SenderName, Content, IsOutgoing, SentAt
FROM dbo.GroupMessages
WHERE GroupId = @GroupId
ORDER BY SentAt;";
        command.Parameters.AddWithValue("@GroupId", Guid.Parse(groupId));

        var viewerId = Guid.Parse(_userId);
        var items = new List<Message>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var isOutgoing = reader.IsDBNull(1)
                ? reader.GetBoolean(4)
                : reader.GetGuid(1) == viewerId;

            items.Add(new Message
            {
                Id = reader.GetGuid(0).ToString(),
                SenderName = reader.GetString(2),
                Content = reader.GetString(3),
                IsOutgoing = isOutgoing,
                SentAt = reader.GetDateTime(5)
            });
        }

        return items;
    }

    public Contact SaveContact(Contact contact)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var isNew = string.IsNullOrWhiteSpace(contact.Id);
        if (isNew)
        {
            return CreateValidatedContact(connection, contact.Email);
        }

        var contactId = Guid.Parse(contact.Id);

        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE dbo.Contacts
SET Name = @Name
WHERE Id = @Id AND UserId = @UserId;";
        command.Parameters.AddWithValue("@Id", contactId);
        command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        command.Parameters.AddWithValue("@Name", contact.Name);
        command.ExecuteNonQuery();

        return contact;
    }

    public Contact AddContactFromUser(string targetUserId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var targetId = Guid.Parse(targetUserId);
        if (targetId == Guid.Parse(_userId))
        {
            throw new InvalidOperationException("You cannot add yourself as contact.");
        }

        using var findUserCommand = connection.CreateCommand();
        findUserCommand.CommandText = @"
SELECT TOP (1) Id, FullName, Email
FROM dbo.Users
WHERE Id = @Id AND IsBlocked = 0;";
        findUserCommand.Parameters.AddWithValue("@Id", targetId);

        using var reader = findUserCommand.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Selected user does not exist.");
        }

        var fullName = reader.GetString(1);
        var email = reader.GetString(2);
        reader.Close();

        EnsureContactNotExists(connection, targetId, email);

        var newId = Guid.NewGuid();
        using var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = @"
INSERT INTO dbo.Contacts (Id, UserId, ContactUserId, Name, Email)
VALUES (@Id, @UserId, @ContactUserId, @Name, @Email);";
        insertCommand.Parameters.AddWithValue("@Id", newId);
        insertCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        insertCommand.Parameters.AddWithValue("@ContactUserId", targetId);
        insertCommand.Parameters.AddWithValue("@Name", fullName);
        insertCommand.Parameters.AddWithValue("@Email", email);
        insertCommand.ExecuteNonQuery();

        return new Contact
        {
            Id = newId.ToString(),
            ContactUserId = targetId.ToString(),
            Name = fullName,
            Email = email
        };
    }

    private Contact CreateValidatedContact(SqlConnection connection, string emailInput)
    {
        var email = emailInput.Trim();

        using var findUserCommand = connection.CreateCommand();
        findUserCommand.CommandText = @"
SELECT TOP (1) Id, FullName, Email
FROM dbo.Users
WHERE Email = @Email AND IsBlocked = 0;";
        findUserCommand.Parameters.AddWithValue("@Email", email);

        using var reader = findUserCommand.ExecuteReader();
        if (!reader.Read())
        {
            throw new InvalidOperationException("Target user does not exist.");
        }

        var targetUserId = reader.GetGuid(0);
        var fullName = reader.GetString(1);
        var userEmail = reader.GetString(2);
        reader.Close();

        if (targetUserId == Guid.Parse(_userId))
        {
            throw new InvalidOperationException("You cannot add yourself as contact.");
        }

        EnsureContactNotExists(connection, targetUserId, userEmail);

        var contactId = Guid.NewGuid();
        using var insertCommand = connection.CreateCommand();
        insertCommand.CommandText = @"
INSERT INTO dbo.Contacts (Id, UserId, ContactUserId, Name, Email)
VALUES (@Id, @UserId, @ContactUserId, @Name, @Email);";
        insertCommand.Parameters.AddWithValue("@Id", contactId);
        insertCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        insertCommand.Parameters.AddWithValue("@ContactUserId", targetUserId);
        insertCommand.Parameters.AddWithValue("@Name", fullName);
        insertCommand.Parameters.AddWithValue("@Email", userEmail);
        insertCommand.ExecuteNonQuery();

        return new Contact
        {
            Id = contactId.ToString(),
            ContactUserId = targetUserId.ToString(),
            Name = fullName,
            Email = userEmail
        };
    }

    private void EnsureContactNotExists(SqlConnection connection, Guid targetUserId, string email)
    {
        using var existsCommand = connection.CreateCommand();
        existsCommand.CommandText = @"
SELECT COUNT(1)
FROM dbo.Contacts
WHERE UserId = @UserId
  AND (ContactUserId = @ContactUserId OR Email = @Email);";
        existsCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        existsCommand.Parameters.AddWithValue("@ContactUserId", targetUserId);
        existsCommand.Parameters.AddWithValue("@Email", email);

        var exists = Convert.ToInt32(existsCommand.ExecuteScalar()) > 0;
        if (exists)
        {
            throw new InvalidOperationException("This user is already in contacts.");
        }
    }

    public void DeleteChat(string threadId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using (var deleteMessagesCommand = connection.CreateCommand())
        {
            deleteMessagesCommand.Transaction = transaction;
            deleteMessagesCommand.CommandText = @"DELETE FROM dbo.ChatMessages WHERE ThreadId = @Id;";
            deleteMessagesCommand.Parameters.AddWithValue("@Id", Guid.Parse(threadId));
            deleteMessagesCommand.ExecuteNonQuery();
        }

        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM dbo.ChatThreads WHERE Id = @Id AND UserId = @UserId;";
            command.Parameters.AddWithValue("@Id", Guid.Parse(threadId));
            command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public void DeleteContact(string contactId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        string? email = null;
        using (var findContactCommand = connection.CreateCommand())
        {
            findContactCommand.Transaction = transaction;
            findContactCommand.CommandText = "SELECT TOP (1) Email FROM dbo.Contacts WHERE Id = @Id AND UserId = @UserId;";
            findContactCommand.Parameters.AddWithValue("@Id", Guid.Parse(contactId));
            findContactCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
            email = findContactCommand.ExecuteScalar() as string;
        }

        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM dbo.Contacts WHERE Id = @Id AND UserId = @UserId;";
            command.Parameters.AddWithValue("@Id", Guid.Parse(contactId));
            command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
            command.ExecuteNonQuery();
        }

        if (!string.IsNullOrWhiteSpace(email))
        {
            using var deleteChatMessagesCommand = connection.CreateCommand();
            deleteChatMessagesCommand.Transaction = transaction;
            deleteChatMessagesCommand.CommandText = @"
DELETE m
FROM dbo.ChatMessages m
INNER JOIN dbo.ChatThreads t ON m.ThreadId = t.Id
WHERE t.UserId = @UserId AND t.Email = @Email;";
            deleteChatMessagesCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
            deleteChatMessagesCommand.Parameters.AddWithValue("@Email", email);
            deleteChatMessagesCommand.ExecuteNonQuery();

            using var deleteChatCommand = connection.CreateCommand();
            deleteChatCommand.Transaction = transaction;
            deleteChatCommand.CommandText = "DELETE FROM dbo.ChatThreads WHERE UserId = @UserId AND Email = @Email;";
            deleteChatCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
            deleteChatCommand.Parameters.AddWithValue("@Email", email);
            deleteChatCommand.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public Group SaveGroup(Group group)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var isNew = string.IsNullOrWhiteSpace(group.Id);
        var groupId = isNew ? Guid.NewGuid() : Guid.Parse(group.Id);
        var ownerId = Guid.Parse(_userId);

        using var transaction = connection.BeginTransaction();

        if (isNew)
        {
            // Look up the creator so we can also seed them as the first member.
            var ownerIdentity = GetUserIdentity(connection, transaction, ownerId);

            using (var insertCommand = connection.CreateCommand())
            {
                insertCommand.Transaction = transaction;
                insertCommand.CommandText = @"
INSERT INTO dbo.Groups (Id, UserId, Name, MemberCount, LastMessage)
VALUES (@Id, @UserId, @Name, @MemberCount, @LastMessage);";
                insertCommand.Parameters.AddWithValue("@Id", groupId);
                insertCommand.Parameters.AddWithValue("@UserId", ownerId);
                insertCommand.Parameters.AddWithValue("@Name", group.Name);
                insertCommand.Parameters.AddWithValue("@MemberCount", 1);
                insertCommand.Parameters.AddWithValue("@LastMessage", group.LastMessage);
                insertCommand.ExecuteNonQuery();
            }

            using (var insertMemberCommand = connection.CreateCommand())
            {
                insertMemberCommand.Transaction = transaction;
                insertMemberCommand.CommandText = @"
INSERT INTO dbo.GroupMembers (Id, GroupId, UserId, FullName, Email)
VALUES (@Id, @GroupId, @UserId, @FullName, @Email);";
                insertMemberCommand.Parameters.AddWithValue("@Id", Guid.NewGuid());
                insertMemberCommand.Parameters.AddWithValue("@GroupId", groupId);
                insertMemberCommand.Parameters.AddWithValue("@UserId", ownerId);
                insertMemberCommand.Parameters.AddWithValue("@FullName", ownerIdentity.FullName);
                insertMemberCommand.Parameters.AddWithValue("@Email", ownerIdentity.Email);
                insertMemberCommand.ExecuteNonQuery();
            }

            group.OwnerUserId = ownerId.ToString();
            group.MemberCount = 1;
        }
        else
        {
            using var updateCommand = connection.CreateCommand();
            updateCommand.Transaction = transaction;
            // Only the owner can rename their group.
            updateCommand.CommandText = @"
UPDATE dbo.Groups
SET Name = @Name, LastMessage = @LastMessage
WHERE Id = @Id AND UserId = @UserId;";
            updateCommand.Parameters.AddWithValue("@Id", groupId);
            updateCommand.Parameters.AddWithValue("@UserId", ownerId);
            updateCommand.Parameters.AddWithValue("@Name", group.Name);
            updateCommand.Parameters.AddWithValue("@LastMessage", group.LastMessage);
            updateCommand.ExecuteNonQuery();
        }

        transaction.Commit();

        group.Id = groupId.ToString();
        return group;
    }

    public void DeleteGroup(string groupId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var ownerId = Guid.Parse(_userId);
        var groupGuid = Guid.Parse(groupId);

        using var transaction = connection.BeginTransaction();

        // Confirm ownership before destroying anything.
        using (var ownerCheck = connection.CreateCommand())
        {
            ownerCheck.Transaction = transaction;
            ownerCheck.CommandText = "SELECT TOP (1) UserId FROM dbo.Groups WHERE Id = @Id;";
            ownerCheck.Parameters.AddWithValue("@Id", groupGuid);
            var owner = ownerCheck.ExecuteScalar();
            if (owner is Guid existingOwner && existingOwner != ownerId)
            {
                // Non-owners just leave the group instead of deleting it.
                transaction.Rollback();
                LeaveGroup(groupId);
                return;
            }
        }

        using (var deleteMessagesCommand = connection.CreateCommand())
        {
            deleteMessagesCommand.Transaction = transaction;
            deleteMessagesCommand.CommandText = "DELETE FROM dbo.GroupMessages WHERE GroupId = @Id;";
            deleteMessagesCommand.Parameters.AddWithValue("@Id", groupGuid);
            deleteMessagesCommand.ExecuteNonQuery();
        }

        using (var deleteMembersCommand = connection.CreateCommand())
        {
            deleteMembersCommand.Transaction = transaction;
            deleteMembersCommand.CommandText = "DELETE FROM dbo.GroupMembers WHERE GroupId = @Id;";
            deleteMembersCommand.Parameters.AddWithValue("@Id", groupGuid);
            deleteMembersCommand.ExecuteNonQuery();
        }

        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = "DELETE FROM dbo.Groups WHERE Id = @Id AND UserId = @UserId;";
            command.Parameters.AddWithValue("@Id", groupGuid);
            command.Parameters.AddWithValue("@UserId", ownerId);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public void LeaveGroup(string groupId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        using var transaction = connection.BeginTransaction();

        using (var deleteCommand = connection.CreateCommand())
        {
            deleteCommand.Transaction = transaction;
            deleteCommand.CommandText = "DELETE FROM dbo.GroupMembers WHERE GroupId = @GroupId AND UserId = @UserId;";
            deleteCommand.Parameters.AddWithValue("@GroupId", Guid.Parse(groupId));
            deleteCommand.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
            deleteCommand.ExecuteNonQuery();
        }

        RecomputeMemberCount(connection, transaction, Guid.Parse(groupId));

        transaction.Commit();
    }

    public GroupMember AddGroupMember(string groupId, Contact contact)
    {
        if (contact is null)
        {
            throw new ArgumentNullException(nameof(contact));
        }

        if (string.IsNullOrWhiteSpace(contact.ContactUserId))
        {
            throw new InvalidOperationException("This contact is not linked to a registered user.");
        }

        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var groupGuid = Guid.Parse(groupId);
        var memberUserId = Guid.Parse(contact.ContactUserId);

        using var transaction = connection.BeginTransaction();

        // Only members of the group are allowed to add others.
        EnsureCallerIsMember(connection, transaction, groupGuid);

        // Prevent duplicates.
        using (var existsCommand = connection.CreateCommand())
        {
            existsCommand.Transaction = transaction;
            existsCommand.CommandText = "SELECT COUNT(1) FROM dbo.GroupMembers WHERE GroupId = @GroupId AND UserId = @UserId;";
            existsCommand.Parameters.AddWithValue("@GroupId", groupGuid);
            existsCommand.Parameters.AddWithValue("@UserId", memberUserId);
            var exists = Convert.ToInt32(existsCommand.ExecuteScalar()) > 0;
            if (exists)
            {
                throw new InvalidOperationException($"{contact.Name} is already in this group.");
            }
        }

        var memberId = Guid.NewGuid();
        using (var insertCommand = connection.CreateCommand())
        {
            insertCommand.Transaction = transaction;
            insertCommand.CommandText = @"
INSERT INTO dbo.GroupMembers (Id, GroupId, UserId, FullName, Email)
VALUES (@Id, @GroupId, @UserId, @FullName, @Email);";
            insertCommand.Parameters.AddWithValue("@Id", memberId);
            insertCommand.Parameters.AddWithValue("@GroupId", groupGuid);
            insertCommand.Parameters.AddWithValue("@UserId", memberUserId);
            insertCommand.Parameters.AddWithValue("@FullName", contact.Name);
            insertCommand.Parameters.AddWithValue("@Email", contact.Email);
            insertCommand.ExecuteNonQuery();
        }

        RecomputeMemberCount(connection, transaction, groupGuid);

        transaction.Commit();

        return new GroupMember
        {
            Id = memberId.ToString(),
            GroupId = groupId,
            UserId = memberUserId.ToString(),
            FullName = contact.Name,
            Email = contact.Email,
            IsOwner = false
        };
    }

    public void RemoveGroupMember(string groupId, string memberId)
    {
        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();

        var groupGuid = Guid.Parse(groupId);
        var memberGuid = Guid.Parse(memberId);

        using var transaction = connection.BeginTransaction();

        // Caller must be a member; only the owner can remove other members
        // (anyone can remove themselves, which is handled separately by LeaveGroup).
        Guid? ownerId = null;
        using (var ownerCommand = connection.CreateCommand())
        {
            ownerCommand.Transaction = transaction;
            ownerCommand.CommandText = "SELECT TOP (1) UserId FROM dbo.Groups WHERE Id = @Id;";
            ownerCommand.Parameters.AddWithValue("@Id", groupGuid);
            ownerId = ownerCommand.ExecuteScalar() as Guid?;
        }

        if (ownerId is null)
        {
            throw new InvalidOperationException("Group does not exist.");
        }

        if (ownerId.Value != Guid.Parse(_userId))
        {
            throw new InvalidOperationException("Only the group owner can remove members.");
        }

        // Don't allow removing the owner from their own group.
        Guid? targetUserId = null;
        using (var targetCommand = connection.CreateCommand())
        {
            targetCommand.Transaction = transaction;
            targetCommand.CommandText = "SELECT TOP (1) UserId FROM dbo.GroupMembers WHERE Id = @Id AND GroupId = @GroupId;";
            targetCommand.Parameters.AddWithValue("@Id", memberGuid);
            targetCommand.Parameters.AddWithValue("@GroupId", groupGuid);
            targetUserId = targetCommand.ExecuteScalar() as Guid?;
        }

        if (targetUserId == ownerId)
        {
            throw new InvalidOperationException("The group owner cannot be removed.");
        }

        using (var deleteCommand = connection.CreateCommand())
        {
            deleteCommand.Transaction = transaction;
            deleteCommand.CommandText = "DELETE FROM dbo.GroupMembers WHERE Id = @Id AND GroupId = @GroupId;";
            deleteCommand.Parameters.AddWithValue("@Id", memberGuid);
            deleteCommand.Parameters.AddWithValue("@GroupId", groupGuid);
            deleteCommand.ExecuteNonQuery();
        }

        RecomputeMemberCount(connection, transaction, groupGuid);

        transaction.Commit();
    }

    private void EnsureCallerIsMember(SqlConnection connection, SqlTransaction transaction, Guid groupId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT COUNT(1) FROM dbo.GroupMembers WHERE GroupId = @GroupId AND UserId = @UserId;";
        command.Parameters.AddWithValue("@GroupId", groupId);
        command.Parameters.AddWithValue("@UserId", Guid.Parse(_userId));
        var isMember = Convert.ToInt32(command.ExecuteScalar()) > 0;
        if (!isMember)
        {
            throw new InvalidOperationException("You must be a member of the group to do that.");
        }
    }

    private static void RecomputeMemberCount(SqlConnection connection, SqlTransaction transaction, Guid groupId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
UPDATE dbo.Groups
SET MemberCount = (SELECT COUNT(1) FROM dbo.GroupMembers WHERE GroupId = @Id)
WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", groupId);
        command.ExecuteNonQuery();
    }

    public Message SendChatMessage(string threadId, string text, string senderName = "You")
    {
        var message = new Message
        {
            Id = Guid.NewGuid().ToString("N"),
            SenderName = senderName,
            Content = text,
            IsOutgoing = true,
            SentAt = DateTime.Now
        };

        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var senderUserId = Guid.Parse(_userId);
        var recipientEmail = GetThreadRecipientEmail(connection, transaction, threadId, senderUserId);
        var senderIdentity = GetUserIdentity(connection, transaction, senderUserId);

        InsertChatMessage(connection, transaction, threadId, message);
        UpdateChatThreadLastMessage(connection, transaction, threadId, text);

        if (!string.IsNullOrWhiteSpace(recipientEmail))
        {
            var recipientIdentity = GetUserIdentityByEmail(connection, transaction, recipientEmail);
            if (recipientIdentity.HasValue && !recipientIdentity.Value.IsBlocked)
            {
                var recipientThreadId = EnsureChatThread(
                    connection,
                    transaction,
                    recipientIdentity.Value.Id,
                    senderIdentity.FullName,
                    senderIdentity.Email,
                    senderIdentity.Status);

                var incomingMessage = new Message
                {
                    Id = Guid.NewGuid().ToString("N"),
                    SenderName = senderIdentity.FullName,
                    Content = text,
                    IsOutgoing = false,
                    SentAt = message.SentAt
                };

                InsertChatMessage(connection, transaction, recipientThreadId.ToString(), incomingMessage);
                UpdateChatThreadLastMessage(connection, transaction, recipientThreadId.ToString(), text);
            }
        }

        transaction.Commit();
        return message;
    }

    public Message SendGroupMessage(string groupId, string text, string senderName = "You")
    {
        var message = new Message
        {
            Id = Guid.NewGuid().ToString("N"),
            SenderName = senderName,
            Content = text,
            IsOutgoing = true,
            SentAt = DateTime.Now
        };

        using var connection = _connectionFactory.CreateAppConnection();
        connection.Open();
        using var transaction = connection.BeginTransaction();

        var senderUserId = Guid.Parse(_userId);
        EnsureCallerIsMember(connection, transaction, Guid.Parse(groupId));

        InsertGroupMessage(connection, transaction, groupId, message, senderUserId);
        UpdateGroupLastMessage(connection, transaction, groupId, text);

        transaction.Commit();
        return message;
    }

    private static IReadOnlyList<Message> ReadMessages(SqlCommand command)
    {
        var items = new List<Message>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            items.Add(new Message
            {
                Id = reader.GetGuid(0).ToString(),
                SenderName = reader.GetString(1),
                Content = reader.GetString(2),
                IsOutgoing = reader.GetBoolean(3),
                SentAt = reader.GetDateTime(4)
            });
        }

        return items;
    }

    private static void InsertChatMessage(SqlConnection connection, SqlTransaction transaction, string threadId, Message message)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
INSERT INTO dbo.ChatMessages (Id, ThreadId, SenderName, Content, IsOutgoing, SentAt)
VALUES (@Id, @ThreadId, @SenderName, @Content, @IsOutgoing, @SentAt);";
        command.Parameters.AddWithValue("@Id", Guid.Parse(message.Id));
        command.Parameters.AddWithValue("@ThreadId", Guid.Parse(threadId));
        command.Parameters.AddWithValue("@SenderName", message.SenderName);
        command.Parameters.AddWithValue("@Content", message.Content);
        command.Parameters.AddWithValue("@IsOutgoing", message.IsOutgoing);
        command.Parameters.AddWithValue("@SentAt", message.SentAt);
        command.ExecuteNonQuery();
    }

    private static void InsertGroupMessage(SqlConnection connection, SqlTransaction transaction, string groupId, Message message, Guid senderUserId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
INSERT INTO dbo.GroupMessages (Id, GroupId, SenderUserId, SenderName, Content, IsOutgoing, SentAt)
VALUES (@Id, @GroupId, @SenderUserId, @SenderName, @Content, @IsOutgoing, @SentAt);";
        command.Parameters.AddWithValue("@Id", Guid.Parse(message.Id));
        command.Parameters.AddWithValue("@GroupId", Guid.Parse(groupId));
        command.Parameters.AddWithValue("@SenderUserId", senderUserId);
        command.Parameters.AddWithValue("@SenderName", message.SenderName);
        command.Parameters.AddWithValue("@Content", message.Content);
        command.Parameters.AddWithValue("@IsOutgoing", message.IsOutgoing);
        command.Parameters.AddWithValue("@SentAt", message.SentAt);
        command.ExecuteNonQuery();
    }

    private static void UpdateChatThreadLastMessage(SqlConnection connection, SqlTransaction transaction, string threadId, string lastMessage)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE dbo.ChatThreads SET LastMessage = @LastMessage WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(threadId));
        command.Parameters.AddWithValue("@LastMessage", lastMessage);
        command.ExecuteNonQuery();
    }

    private static void UpdateGroupLastMessage(SqlConnection connection, SqlTransaction transaction, string groupId, string lastMessage)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "UPDATE dbo.Groups SET LastMessage = @LastMessage WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(groupId));
        command.Parameters.AddWithValue("@LastMessage", lastMessage);
        command.ExecuteNonQuery();
    }

    private static string GetThreadRecipientEmail(SqlConnection connection, SqlTransaction transaction, string threadId, Guid senderUserId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
SELECT TOP (1) Email
FROM dbo.ChatThreads
WHERE Id = @Id AND UserId = @UserId;";
        command.Parameters.AddWithValue("@Id", Guid.Parse(threadId));
        command.Parameters.AddWithValue("@UserId", senderUserId);

        return command.ExecuteScalar() as string ?? string.Empty;
    }

    private static (Guid Id, string FullName, string Email, string Status, bool IsBlocked)? GetUserIdentityByEmail(SqlConnection connection, SqlTransaction transaction, string email)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
SELECT TOP (1) Id, FullName, Email, Status, IsBlocked
FROM dbo.Users
WHERE Email = @Email;";
        command.Parameters.AddWithValue("@Email", email);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return (
            reader.GetGuid(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetBoolean(4));
    }

    private static (string FullName, string Email, string Status) GetUserIdentity(SqlConnection connection, SqlTransaction transaction, Guid userId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = @"
SELECT TOP (1) FullName, Email, Status
FROM dbo.Users
WHERE Id = @Id;";
        command.Parameters.AddWithValue("@Id", userId);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return ("Unknown", string.Empty, "Offline");
        }

        return (reader.GetString(0), reader.GetString(1), reader.GetString(2));
    }

    private static Guid EnsureChatThread(SqlConnection connection, SqlTransaction transaction, Guid ownerUserId, string displayName, string email, string status)
    {
        using var findCommand = connection.CreateCommand();
        findCommand.Transaction = transaction;
        findCommand.CommandText = @"
SELECT TOP (1) Id
FROM dbo.ChatThreads
WHERE UserId = @UserId AND Email = @Email;";
        findCommand.Parameters.AddWithValue("@UserId", ownerUserId);
        findCommand.Parameters.AddWithValue("@Email", email);

        var existing = findCommand.ExecuteScalar();
        if (existing is Guid existingId)
        {
            return existingId;
        }

        var newId = Guid.NewGuid();
        using var insertCommand = connection.CreateCommand();
        insertCommand.Transaction = transaction;
        insertCommand.CommandText = @"
INSERT INTO dbo.ChatThreads (Id, UserId, DisplayName, Email, Status, LastMessage)
VALUES (@Id, @UserId, @DisplayName, @Email, @Status, @LastMessage);";
        insertCommand.Parameters.AddWithValue("@Id", newId);
        insertCommand.Parameters.AddWithValue("@UserId", ownerUserId);
        insertCommand.Parameters.AddWithValue("@DisplayName", displayName);
        insertCommand.Parameters.AddWithValue("@Email", email);
        insertCommand.Parameters.AddWithValue("@Status", status);
        insertCommand.Parameters.AddWithValue("@LastMessage", string.Empty);
        insertCommand.ExecuteNonQuery();

        return newId;
    }
}
