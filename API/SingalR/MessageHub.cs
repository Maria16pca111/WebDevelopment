using API.Entities;
using API.Extensions;
using API.Interface;
using DatingApp.API.Interface;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.SingalR;

[Authorize]
public class MessageHub(IMessageRepository messageRepository, 
                        IMemberRepository memberRepository,
                        IHubContext<PresenceHub> PresenceHub) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var httpContext = Context.GetHttpContext();
        var otherUser = httpContext?.Request.Query["UserId"].ToString()
                        ?? throw new HubException(("other user not found"));
        
        var groupName = getGroupName(GetUserId(), otherUser);
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);

        await AddToGroup(groupName);

        var message = await messageRepository.GetMessageThread(GetUserId(),otherUser);
        await Clients.Group(groupName).SendAsync("ReceiveMessageThread", message);
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await messageRepository.RemoveConnection(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    private async Task<bool> AddToGroup(string groupName)
    {
        var group = await messageRepository.GetMessageGroup(groupName);
        var connection = new Connection(Context.ConnectionId, GetUserId());
        if(group == null)
        {
            group = new Group(groupName);
            messageRepository.AddGroup(group);
        }
        group.Connections.Add(connection);
        return await messageRepository.SaveAllAsync();
    }
    public async Task sendMessage(CreateMessageDto createMessageDto)
    {
        var sender = await memberRepository.GetMemberByIdAsync(GetUserId());

        var recipient = await memberRepository.GetMemberByIdAsync(createMessageDto.RecipientId);

        if (sender == null || recipient == null || sender.Id == createMessageDto.RecipientId)
            throw new HubException("Cannot send message");

        var message = new Message
        {
            SenderId = sender.Id,
            RecipientId = recipient.Id,
            Content = createMessageDto.Content
        };

        var groupName = getGroupName(sender.Id, recipient.Id);
        var group = await messageRepository.GetMessageGroup(groupName);

        var userInGroup = group != null && group.Connections.Any(x=> x.UserId == message.RecipientId);

        if(userInGroup)
        {
            message.DateRead = DateTime.UtcNow;
        }
        messageRepository.AddMessage(message);

        if (await messageRepository.SaveAllAsync())
        {   
            await Clients.Group(groupName).SendAsync("NewMessage", message.ToDto());

            var connections = await PresenceTracker.GetConnectionsForUser(recipient.Id);
            if(connections!= null && connections.Count > 0 && !userInGroup)
            {
                await PresenceHub.Clients.Clients(connections).
                    SendAsync("NewMessageReceived", message.ToDto());
            }
        }
    }

    private static string getGroupName(string? caller, string? other)
    {
        var stringCompare = string.CompareOrdinal(caller, other) < 0;
        return stringCompare ? $"{caller}-{other}" : $"{other}-{caller}";
    }
    private string GetUserId()
    {
        return Context.User?.GetMemberId() ?? throw new HubException("Cannot get member id");
    }
}