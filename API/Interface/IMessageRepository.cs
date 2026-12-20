using System.Text.RegularExpressions;
using API.Entities;
using API.Helpers;
using Group = API.Entities.Group;

namespace API.Interface;

public interface IMessageRepository
{
    void AddMessage(Message message);

    void DeleteMessage(Message message);

    Task<Message?> GetMessage(string MessageId);

    Task<PaginatedResult<MessageDto>> GetMessagesForMember(MessageParams messageParams);

    Task<IReadOnlyList<MessageDto>> GetMessageThread(string currentMemberId, string recipientId);

    Task<bool> SaveAllAsync();

    void AddGroup(Group group);

    Task RemoveConnection(string connectionId);

    Task<Connection?> GetConnection(string connectionId);

    Task<Group?> GetMessageGroup (string groupName);

    Task<Group?> GetGroupForConnection (string connectionId);

}


